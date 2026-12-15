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
