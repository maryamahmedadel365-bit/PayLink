# ElectroCo API v2 change isolation report

## Change applied

The project brief says ElectroCo changes API field names, changes amounts from pounds to piasters and requires every request to be signed. It does not specify the exact provider field names or signing canonicalization. This implementation therefore defines a documented mock v2 wire contract:

```json
{
  "reference": "PAY-123",
  "meterNumber": "123456789",
  "amountInPiasters": 12345,
  "currency": "EGP"
}
```

The adapter sends `X-API-Version: 2`, `X-PayLink-Signature`, and a stable `Idempotency-Key` equal to the payment reference. The signature is HMAC-SHA256 over the UTF-8 canonical text:

```text
reference
meterNumber
amountInPiasters
currency
```

Status-query GET requests are also signed over `GET\n/api/v2/payments/{reference}`.

The amount is converted from EGP decimal to integer piasters with `checked((long)(amountEgp * 100m))`. Domain and payment contracts continue to use EGP `decimal`.

## Exact files directly involved

| File | Why it changes |
|---|---|
| `src/PayLink.Api/Integrations/Billers/ElectroCo/ElectroCoV2Mapper.cs` | Maps EGP to piasters and computes the HMAC signature |
| `src/PayLink.Api/Integrations/Billers/ElectroCo/ElectroCoAdapter.cs` | Sends the v2 JSON request, headers and maps the response |
| `src/PayLink.Api/Integrations/Billers/IBillerAdapterOptions.cs` | Holds the configurable ElectroCo base URL and signing secret |
| `src/PayLink.Api/Program.cs` | Registers the typed ElectroCo HTTP client and adapter |
| `src/PayLink.Api/appsettings.json` | Supplies container-local adapter configuration |
| `src/PayLink.Api/appsettings.Development.json` | Supplies local-development adapter configuration |
| `src/PayLink.MockBillers/Program.cs` | Implements the v2 mock endpoint and verifies the HMAC signature |
| `docker-compose.yml` | Supplies the same local demo signing secret to API and mock containers |
| `tests/PayLink.Tests/BillerIntegration/ElectroCoV2MapperTests.cs` | Tests piaster conversion and deterministic signing |
| `tests/PayLink.Tests/BillerIntegration/BillerAdapterContractTests.cs` | Verifies v2 request fields and headers |

## Unchanged consumer contracts and unrelated modules

The payment workflow continues to call the supplied `IBillerAdapter.PayAsync(BillerPaymentCommand, ...)` with an EGP decimal amount and receives the same `BillerPaymentResult`. The v2 mapping does not require changing:

- `src/PayLink.Api/Features/AccountsWallet/**`
- Payment lifecycle/orchestration code owned by Person 2
- Fee/commission code owned by Person 4
- Wallet ledger entities, holds, or balance rules

`Program.cs` and `appsettings*.json` are composition/configuration files; they are not changes to those business modules. The Biller Catalog and settlement persistence changes in `PayLinkDbContext` are separate Person 3 feature additions, not part of the ElectroCo v2 mapper.

## Isolation proof to capture at merge

Use a focused diff after the team commits this feature:

```bash
git diff -- src/PayLink.Api/Features/AccountsWallet src/PayLink.Api/Features/Payments
```

Expected result for the ElectroCo v2 commit: no changes to AccountsWallet or payment orchestration. The implementation environment used for this handoff did not have a usable .NET SDK, so a passing build/test or a committed Git diff is not claimed here. Capture the actual commit hash and CI evidence after running the solution in the team's .NET 10 environment.
