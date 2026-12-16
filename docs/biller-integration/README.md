# Biller Catalog & Integration — Person 3 handoff

## Scope and ownership

This feature slice owns the Biller Catalog, the ElectroCo/AquaCo/TopUpNet adapters and mock HTTP endpoints, TopUpNet callback receipt deduplication, ElectroCo API v2 mapping/signing, and settlement CSV normalization. It does not own the payment state machine, wallet operations, fee calculation, or reconciliation matching/report decisions.

The implementation stays inside the existing `.NET 10 / ASP.NET Core / EF Core / PostgreSQL / xUnit` solution and follows the feature-folder layout already used by `AccountsWallet`.

## Feature layout

```text
src/PayLink.Api/
  Features/
    BillerCatalog/
      Contracts/IBillerCatalog.cs
      Controllers/BillerCatalogController.cs
      DTOs/
      Models/
      Services/BillerCatalogService.cs
    Payments/
      Contracts/IBillerAdapter.cs       # shared Person 2 contract
      Enums/BillerResultStatus.cs       # enum required by shared contract
    Reconciliation/
      Contracts/ISettlementRecordProvider.cs
      Controllers/SettlementIngestionController.cs
      Models/SettlementRecord.cs
      Models/SettlementFile.cs
      Models/SettlementRecordRow.cs
      Services/SettlementCsvParser.cs
      Services/SettlementIngestionService.cs
  Integrations/
    Billers/
      BillerAdapterFactory.cs
      ElectroCo/ElectroCoAdapter.cs
      ElectroCo/ElectroCoV2Mapper.cs
      AquaCo/AquaCoAdapter.cs
      TopUpNet/TopUpNetAdapter.cs
      TopUpNet/TopUpNetCallbackController.cs
    MockBillers/MockBillersController.cs
```

The standalone mock service lives in `src/PayLink.MockBillers/` with its own `PayLink.MockBillers.csproj` and `Dockerfile`.

For local development, start PostgreSQL, apply the migration, then run the API and mock service in separate terminals:

```powershell
docker compose -f docker-compose.yml -f docker-compose.local.yml up -d db
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5433;Database=paylink;Username=paylink;Password=paylink_dev"
dotnet ef database update --project src/PayLink.Api/PayLink.Api.csproj --startup-project src/PayLink.Api/PayLink.Api.csproj
dotnet run --project src/PayLink.Api/PayLink.Api.csproj --launch-profile https
```

In a second terminal:

```powershell
dotnet run --project src/PayLink.MockBillers/PayLink.MockBillers.csproj --urls http://localhost:8081
```

Trust the local ASP.NET Core development certificate so the mock can deliver TopUpNet callbacks to the API's HTTPS endpoint. Docker Compose starts the API, mock service and database together; apply the EF migration against the Compose database before using the catalog or callback endpoints.

## Stable contracts for Person 2

### Biller adapter

The supplied `Contracts/IBillerAdapter.cs` was copied without changing its public method shape:

- `PayAsync(BillerPaymentCommand, CancellationToken)`
- `QueryStatusAsync(paymentReference, CancellationToken)`
- `IBillerAdapterFactory.GetAdapter(billerCode)`

`BillerPaymentCommand.Amount` remains EGP `decimal`. The adapter maps to each provider's protocol. Person 2 should resolve the adapter through `IBillerAdapterFactory`; payment workflow code must not reference provider-specific DTOs or URLs.

`BillerResultStatus` is in `Features/Payments/Enums` because the supplied shared interface references that namespace. The enum values match the Phase 1 diagram (`Confirmed`, `Refused`, `Accepted`, `Timeout`). Coordinate this file with Person 2 to avoid duplicate enum definitions when their payment feature is merged.

### Catalog

`IBillerCatalog.ValidatePaymentAsync(...)` returns a `CatalogPaymentValidation` containing:
- `IsValid`
- `Service` snapshot (service ID, biller code/name/protocol and amount bounds)
- validation errors

The contract checks that both biller and service are enabled, amount is within the service bounds, and required customer fields match their configured validation patterns.

### TopUpNet callback

`ITopUpNetCallbackSink.HandleAsync(...)` is the explicit seam to the payment state machine. The API composition now registers `PaymentOrchestratorTopUpNetCallbackSink`, which routes success/failure callbacks through `PaymentOrchestrator` and its allowed state transitions. The callback controller persists callback receipts and deduplicates provider events. The callback endpoint still needs provider authentication/signature verification before production use.
1. Finds the payment by `TransactionReference`.
2. Applies success/failure only through the allowed payment state transitions.
3. Returns `true` only when the callback matches a known payment.
4. Treats an already-final payment as an idempotent no-op.

The callback endpoint persists callback receipts before dispatch. Event ID and `(transaction reference, status)` unique indexes prevent repeated provider deliveries from being applied twice. An unprocessed receipt is retried if the sink fails.

### Settlement

`ISettlementRecordProvider.ImportAsync(...)` stores a complete import batch and its normalized rows; `GetRecordsAsync(fileId, ...)` gives Person 2 a stable read contract. `SettlementCsvParser.Parse(TextReader)` expects the headers `payment_reference,biller_code,status,amount,currency,settled_at`; `biller_reference` is optional. It returns `IReadOnlyList<SettlementRecord>`. Each normalized record contains payment reference, biller code, normalized status, decimal amount, currency, optional biller reference and UTC settlement time. Person 2 consumes these records for matching; Person 3 does not decide whether a mismatch should be refunded or how a report is reviewed.

## API routes

| Route | Purpose |
|---|---|
| `GET /api/billers` | List billers and their service definitions |
| `GET /api/billers/{id}` | Read one biller |
| `POST /api/billers` | Admin: add biller |
| `PUT /api/billers/{id}` | Admin: edit/enable/disable biller |
| `POST /api/billers/{id}/services` | Admin: add service and required fields |
| `PUT /api/billers/services/{id}` | Admin: edit service, bounds and fields |
| `POST /api/biller-callbacks/topupnet` | Receive asynchronous TopUpNet callback |
| `POST /api/reconciliation/settlements/ingest` | Admin/Support: upload, normalize and persist CSV |
| `GET /api/reconciliation/settlements/{fileId}/records` | Admin/Support: read normalized records for Person 2 |

The migration seeds the three required billers and one starter service/input field for each. Admin create/update operations write to Person 1's existing `AuditLogs` table in the same `SaveChangesAsync` call as the catalog change.

## Provider behavior

- **ElectroCo v2:** REST/JSON. The adapter maps EGP to integer piasters (`EGP × 100`), maps the request fields to the v2 DTO, and sends an HMAC-SHA256 signature in `X-PayLink-Signature`. The key is configuration-driven. The brief does not provide the exact renamed provider fields or signature canonicalization; the current names and canonical string are the project's mock v2 contract and must be aligned if the instructor/team supplies a provider-specific schema.
- **AquaCo:** SOAP-style XML over HTTP. Provider refusal/error codes are preserved in `BillerPaymentResult`.
- **TopUpNet:** REST/JSON. An initial `accepted` response is not treated as payment completion; the provider later calls the callback endpoint. Duplicate callback receipts are acknowledged without dispatching a second time.

All adapter clients use the configured 10-second timeout. Transient HTTP 5xx/429 responses are retried up to the configured bounded retry count inside one overall 10-second request budget. The payment reference is sent as the provider idempotency key/transaction ID on every attempt; retries are safe only when the provider honors that stable key. Timeouts/unavailability are represented as `BillerResultStatus.Timeout`; the payment workflow decides the state transition and must keep funds held for Unknown.

## Mock endpoints

The mock endpoints are hosted by the existing API process (so the current Dockerfile and Compose service remain the runnable service):
- `POST /mock-billers/electroco/api/v2/payments` (a reference beginning with `SLOW` waits 12 seconds to exercise the timeout case)
- `POST /mock-billers/aquaco/soap/payments`
- `POST /mock-billers/topupnet/api/payments`
- `POST /mock-billers/topupnet/simulate-callback/{reference}/{success|failed}`

For a local run, the Development settings point adapters to `https://localhost:7110` (run the HTTPS launch profile). In Docker, the base settings point to `http://localhost:8080`. These are demo mocks, not production provider endpoints. The callback route currently assumes trusted network delivery in this university mock; before production, add provider-authenticated callback signatures/replay controls in addition to the persisted deduplication keys.

## Database

Migration: `20261214190000_AddBillerCatalogAndCallbackReceipts`.

For a local PostgreSQL container, start the stack with the local override (which exposes PostgreSQL on port 5433), then apply migrations from the repository root:

```powershell
docker compose -f docker-compose.yml -f docker-compose.local.yml up -d
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5433;Database=paylink;Username=paylink;Password=paylink_dev"
dotnet ef database update --project src/PayLink.Api/PayLink.Api.csproj --startup-project src/PayLink.Api/PayLink.Api.csproj
```

The `dotnet-ef` tool matching EF Core 10 must be installed on the developer machine.

It creates `Billers`, `BillerServices`, `BillerInputFields`, `BillerCallbackReceipts`, `SettlementFiles`, and `SettlementRecords`, with unique biller code, service code per biller, callback event ID, and callback `(transaction reference, status)` constraints.

## Important integration boundary

The callback sink is intentionally not a payment orchestrator. The shared diagram's Payment state machine and wallet contract remain owned by Person 2 and Person 1 respectively. Do not capture/release wallet funds inside an adapter or callback controller. The adapter reports provider facts; the payment workflow decides what those facts mean.
