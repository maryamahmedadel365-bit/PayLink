# Pull request — Person 3 Biller Catalog & Integrations

## Summary

- Add persistent Biller Catalog and public catalog validation contract.
- Add ElectroCo REST/JSON, AquaCo XML-over-HTTP and TopUpNet asynchronous adapters behind the supplied interface.
- Add ElectroCo v2 piaster conversion and HMAC signing inside its adapter.
- Add durable TopUpNet callback receipts with duplicate protection and a replaceable payment-workflow sink.
- Add settlement CSV normalization for Person 2.
- Add provider mock HTTP endpoints and focused tests.

## Out of scope

Payment lifecycle/idempotency/fraud/refund decisions, wallet holds/ledger operations, fee calculations, notification delivery and reconciliation matching/report generation remain with their allocated owners.

## Review checklist

- [ ] Person 2 confirms shared adapter interface and `BillerResultStatus` ownership.
- [ ] Person 2 replaces the callback logging sink with its payment-state handler.
- [ ] Migration applies cleanly on the team's PostgreSQL database.
- [ ] `dotnet test PayLink.sln` passes.
- [ ] New biller extension proof shows no changes to AccountsWallet or payment orchestration.
- [ ] ElectroCo signing secret is supplied through deployment secrets outside local demo settings.
