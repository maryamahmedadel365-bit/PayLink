# Deployment comparison

This comparison is qualitative. Cloud prices and service limits change, so
exact estimates must be checked against the provider calculators on the date
of submission. All options assume PostgreSQL remains the authoritative store,
the API and mock billers are packaged as containers, and production secrets
come from a managed secret store rather than Compose files.

| Option | Cost profile | Scaling and operations | Main risks |
| --- | --- | --- | --- |
| Local Docker Compose | Lowest direct cost; uses the team's existing machines. | Simple one-command startup, suitable for development, demonstrations and repeatable integration tests. Scaling is vertical or manual replication on one host. | Single-host failure, local resource limits, manual backups/updates, and unsafe if development secrets or mock billers are exposed publicly. |
| AWS ECS/Fargate + Amazon RDS for PostgreSQL | Usage-based managed compute and database cost; generally more expensive than local development but avoids owning servers. | ECS services can scale API tasks behind a load balancer; RDS supplies backups, monitoring and managed PostgreSQL. Centralized IAM, secrets and logs are available. | VPC/IAM/networking complexity, cross-zone database design, egress cost, and runaway cost if autoscaling or load tests are misconfigured. |
| Azure Container Apps + Azure Database for PostgreSQL | Consumption or workload-based container cost plus managed database cost. | Revisions, ingress and autoscaling reduce platform operations; managed PostgreSQL supplies backups and monitoring. Useful when Azure identity and observability are already in use. | Platform-specific networking and identity behavior, cold-start/scale rules, service coupling, and database sizing/egress costs. |

## Recommendation

Keep Docker Compose as the reference deployment for the course project and
demo. If a cloud deployment is required, use a managed container service with
managed PostgreSQL rather than placing the database in an application
container. The API should run at least two replicas only after connection-pool,
outbox-claiming and wallet-transaction behavior are tested against the managed
database.

## Migration path

1. Build and scan the same API image used locally.
2. Store the PostgreSQL connection string, biller secrets and demo credentials
   in the cloud secret manager.
3. Run EF migrations as a deployment step before routing traffic to a new API
   revision.
4. Verify `/health`, Swagger access policy, biller isolation, outbox recovery,
   and database backup/restore before enabling autoscaling.
