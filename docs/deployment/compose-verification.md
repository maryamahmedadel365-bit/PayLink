# Final Compose verification

Verified from the repository workspace after rebuilding the current branch:

```text
docker compose ... up -d --build       succeeded
API health                             HTTP 200 {"status":"healthy"}
Mock-biller health                     HTTP 200 {"status":"healthy","service":"mock-billers"}
GET /api/billers                       HTTP 200; 3 billers returned
GET /swagger/v1/swagger.json           HTTP 200
PostgreSQL                             healthy
```

The Compose project reported unrelated orphan containers from another local
stack. They were not removed because `--remove-orphans` can affect services
outside this PayLink deployment.

The rollback procedure is documented in `local-deployment.md`. The final
runtime rollback command remains a deliberate operator action because it
requires selecting the known-good commit or image tag.
