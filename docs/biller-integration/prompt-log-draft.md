# Person 3 prompt log contribution (draft to verify)

> These are concise summaries of the implementation prompts, not a claim that they are verbatim chat transcripts. Replace/annotate them with the exact prompts and decisions required by the team's report.

| Task | Prompt / decision | Review or rejected suggestion |
|---|---|---|
| Stable adapter contract | Implement three provider adapters behind the supplied `IBillerAdapter`; keep provider serialization inside each adapter. | Rejected a generic `Dictionary<string, object>` request because it removes compile-time validation and leaks protocol details. |
| ElectroCo v2 | Isolate renamed request fields, EGP-to-piasters conversion and HMAC request signing inside ElectroCo integration. | Rejected converting domain amounts to floating point; use `decimal` and checked integer piasters. |
| Callback deduplication | Persist callback receipt IDs and make repeated TopUpNet delivery safe. | Rejected an in-memory `HashSet`; it would lose deduplication after restart and fail across API instances. |
| Settlement import | Parse biller CSV rows into a stable record shape for the reconciliation owner. | Rejected implementing mismatch/refund decisions in the parser; matching and payment state belong to Person 2. |
| Retry behavior | Add bounded retry for transient provider failures and a configured timeout. | Rejected retrying indefinitely or treating timeout as refusal; timeout remains a timeout for Person 2's Unknown transition. |
