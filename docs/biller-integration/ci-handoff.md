# Person 3 CI handoff

## Tests added

- `ElectroCoV2MapperTests`: EGP-to-piasters conversion, invalid amount rejection and deterministic HMAC output.
- `BillerAdapterContractTests`: ElectroCo v2 JSON/signature, AquaCo XML/refusal mapping and TopUpNet accepted response.
- `BillerCatalogValidationTests`: amount-bound and required-field validation.
- `SettlementCsvParserTests`: normalization and malformed input/status rejection.

Run from repository root:

```bash
dotnet test PayLink.sln
```

The current execution environment used to prepare this handoff did not have a usable `dotnet` executable, so no successful build/test result is claimed. Run the command in the team's .NET 10 environment before merging.

## Integration checks

1. Apply the new EF migration to the shared PostgreSQL database.
2. Confirm the three seeded billers and starter services appear from `GET /api/billers`.
3. Confirm the `mock-billers` Compose service is healthy at `http://localhost:8081/health`.
4. Call each mock adapter and verify its common `BillerPaymentResult`.
5. Simulate a TopUpNet callback and then repeat the same reference/status; the second delivery should be acknowledged as a duplicate.
6. Verify `PaymentOrchestratorTopUpNetCallbackSink` routes provider callbacks into the payment state machine; add provider signature verification before production.
7. Confirm the Payment module uses `IBillerCatalog` before creating a biller request.
8. Upload a sample settlement CSV, retrieve the persisted normalized `SettlementRecord` values by file ID, and pass them to Person 2's reconciliation matcher.

## Merge note

The shared `BillerResultStatus` enum and `IBillerAdapter` interface are a cross-member seam. Resolve ownership with Person 2 before merging to avoid duplicate type definitions.
