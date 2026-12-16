# Pull request — Yasmin Mohamed Payment Workflow, Fraud & Reconciliation

## Summary
Adds My feature slice to the existing .NET 10 modular monolith without rewriting Person 1's Accounts & Wallet module.

## Included
- Payment entity and legal lifecycle State pattern.
- Payment transition history and unique idempotency records.
- Orchestration using (Maryam Ahmed) wallet reserve/capture/release contracts.
- Fraud Chain of Responsibility: account status, single-payment bounds, daily limit and velocity block.
- Unknown status and 1/5/15-minute re-query schedule; no automatic refund while Unknown.
- Confirmed refusal release/refund flow.
- Normalized settlement reconciliation and discrepancy records.
- Authenticated endpoints, EF migration, unit/orchestration/reconciliation tests.
- Pattern, prompt-log and integration handoff documentation.

## Review checklist
- [ ] Mariam Ahmed reviews actor identity and wallet transaction behavior.
- [ ] Angham Maher implements and registers `IBillerAdapterFactory`.
- [ ] Angham Maher confirms settlement status vocabulary and normalized DTO.
- [ ] Ahmed Yasser implements/registers `IFeeCalculator` and event-bus publisher.
- [ ] Team agrees service actor for automated reconciliation.
- [ ] Regenerate EF model snapshot after all team modules are merged.
- [ ] Run `dotnet format PayLink.sln`.
- [ ] Run `dotnet test PayLink.sln` against PostgreSQL integration configuration.
- [ ] Record actual coverage and TDD commit evidence.

## Validation limitation
The implementation and tests were not compiled or executed in the current environment because the .NET 10 SDK is unavailable. Do not merge until the checklist's build/test items pass on the team machine or CI.
