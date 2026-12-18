# Load-test evidence

The repeatable runner is `scripts/run-load-test.ps1`. The strongest local run
currently recorded used eight customer identities, a target of 100 requests per
second for 60 seconds, and the catalog-cache configuration.

| Run | Requests | Successful | Failed | Observed RPS | Error rate | p95 (ms) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Async dispatch | 6,000 | 6,000 | 0 | 97.03 | 0% | 58,089.31 |
| Concurrency 8 | 6,000 | 6,000 | 0 | 97.59 | 0% | 58,352.38 |
| Catalog cache | 6,000 | 6,000 | 0 | 97.65 | 0% | 58,294.78 |
| Multi-customer | 6,000 | 6,000 | 0 | 96.30 | 0% | 59,139.33 |

The runs met the 6,000-request and zero-error goals, with observed throughput
close to the 100-RPS target. The high p95 includes the end-to-end response time
reported by the current load runner and is a performance risk that should be
explained in the final report rather than hidden. Re-run after infrastructure
or dispatch changes using:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\run-load-test.ps1 `
  -CustomerCount 8 -TargetRps 100 -DurationSeconds 60 `
  -OutputPath .\artifacts\load-test-results\load-test-100rps-60s-final.json
```
