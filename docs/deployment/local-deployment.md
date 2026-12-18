# Local deployment and rollback

## Deploy

From the repository root:

```bash
docker compose up --detach --build
curl --fail http://localhost:8080/health
```

The API is healthy when the health endpoint returns HTTP 200.

## Inspect

```bash
docker compose ps
docker compose logs --follow api
```

## Roll back

Keep the previously deployed commit or image tag available. To roll back to a
known-good repository revision:

```bash
docker compose down --remove-orphans
git switch --detach <known-good-commit>
docker compose up --detach --build
curl --fail http://localhost:8080/health
```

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
