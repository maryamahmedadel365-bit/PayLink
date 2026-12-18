# TDD evidence register

This register records what can be proven from the current Git history. It does
not invent red-test commits that are absent from the repository.

| Feature | Test evidence | Implementation commit | Cleanup/verification | Red-test commit |
| --- | --- | --- | --- | --- |
| Bill inquiry | `BillInquiryServiceTests` and adapter inquiry tests; focused tests pass | `c94b330` `feat: add bill inquiry workflow` | `fa5caa7` formatting gate cleanup; full suite 155/155 | Not preserved as a separate commit |
| Durable notification retry | `NotificationRetryTests`; focused tests passed and full suite passed | `9ec3486` `feat: add durable notification retries` | `fa5caa7` formatting gate cleanup; full suite 155/155 | Not preserved as a separate commit |
| Completed-payment refund approval | `PaymentRefundRequestServiceTests`; focused tests and full suite pass | `e61e720` `feat: add completed payment refund approvals` | `fa5caa7` formatting gate cleanup; full suite 155/155 | Not preserved as a separate commit |

## Honest submission note

The repository proves implementation and green verification, but it cannot
prove a red-green-refactor sequence when the original failing-test commits were
not retained. If the course requires exact TDD commit hashes, the team must
provide the original branch/PR history or mark this evidence limitation in the
report. Creating synthetic red commits now would be misleading.
