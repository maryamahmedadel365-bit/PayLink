# Yasmin Mohamed prompt-log contribution — draft

These entries are reconstructed summaries for the work record, not verbatim prompts. Replace or supplement them with the actual prompts used by the member before submission.

| Task | Prompt / AI assistance summary | Review decision |
|---|---|---|
| Payment state | Asked for legal state transitions from the existing PlantUML lifecycle and an implementation that rejects illegal transitions. | Kept enum persistence and stateless state objects; rejected polymorphic EF persistence as unnecessary. |
| Idempotency | Asked for request fingerprinting and duplicate replay that prevents double charging. | Moved the unique idempotency claim before wallet reserve and biller invocation; a duplicate key with a different request hash is rejected. |
| Fraud checks | Asked to split account, amount, daily and velocity checks into a chain. | Kept each rule independent and made the first failure return a clear reason. |
| Unknown recovery | Asked how to handle the 10-second timeout and the 1/5/15-minute retry schedule. | Kept funds held and explicitly rejected automatic refund on timeout or exhausted retries. |
| Reconciliation | Asked for matching normalized settlement rows to PayLink payments and flagging status/amount/missing-record differences. | Kept file parsing outside Person 2; this service consumes Person 3's normalized DTO. |
| Integration seams | Asked for contracts that avoid hard dependency on unfinished Person 3/4 modules. | Added explicit interfaces and fail-fast defaults; these defaults must be replaced during integration. |

Record at least five actual rejected/fixed suggestions with commit or review evidence in the final team prompt log. Do not claim this draft alone proves prompt-history requirements.
