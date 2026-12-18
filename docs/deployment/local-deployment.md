# Local deployment and rollback

## Deploy

From the repository root:

```bash
docker compose up --detach --build
curl --fail http://localhost:8080/health
```

The API is healthy when the health endpoint returns HTTP 200.

The PostgreSQL service uses the project-owned named volume
`paylink_paylink_postgres_data`. This keeps normal container recreation tied to
the PayLink Compose project instead of reusing an unrelated anonymous database
volume. Do not use `docker compose down -v` unless deleting the local database
is intentional.

## Inspect

```bash
docker compose ps
docker compose logs --follow api
```

## Roll back

Keep the previously deployed commit or image tag available. To roll back to a
known-good repository revision:

```bash
docker compose down
git switch --detach <known-good-commit>
docker compose up --detach --build
curl --fail http://localhost:8080/health
```

Use `docker compose down` without `--remove-orphans` when other applications
may be present on the machine. The `--remove-orphans` option can remove
containers created from older or different Compose files.

In a registry-backed deployment, replace `--build` with the previously known-
good image tag and redeploy the Compose stack.

## Local biller setup

On a fresh Development database, API startup seeds the three required mock billers
(ElectroCo, AquaCo and TopUpNet), their services, and their required account-reference
fields. The catalog can be inspected at:

```bash
curl http://localhost:8080/api/billers
```

Use the returned `serviceId` with `POST /api/payments`. The biller account reference
must match the seeded field's validation rule. ElectroCo mock meter references
beginning with `SLOW` simulate a response later than the API timeout; references
beginning with `REFUSE` or `FAIL` simulate a refusal. AquaCo references beginning
with `REFUSE` simulate a refusal.

TopUpNet accepts a payment asynchronously. For local callback testing, call the
mock provider's simulation endpoint after starting a TopUpNet payment:

```bash
curl -X POST http://localhost:8081/topupnet/simulate-callback/<PAYMENT_REFERENCE>/success
```

Replace `success` with `failed` to simulate a failed top-up. The callback endpoint
is intended for the local mock integration; provider signature verification is
still required before production deployment.

## Verified baseline

The following baseline has been verified in the project workspace; rerun the
database and suite checks after applying any migration added after this note:

- Standard and local-overlay Compose files parse successfully.
- The API and mock-biller health endpoints return HTTP 200.
- The generated Swagger document contains 26 paths and 28 operations; all 26
  controller routes plus `/` and `/health` are documented.
- The repository contains 18 EF Core migrations, including the durable payment
  event outbox migration. The latest clean PostgreSQL suite recorded before the
  outbox migration passed 151 tests with 0 failures; the final suite must be
  rerun after applying the current migration chain.
- Domain coverage is 75.63% (1,676/2,216 unique lines), above the enforced 70% minimum.
