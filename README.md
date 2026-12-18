# PayLink

PayLink is a bill-payment and digital-wallet backend developed as a Software Engineering year-work project by Team 4. Customers can fund a wallet and pay supported billers; the backend tracks wallet ledger entries, holds, payment state transitions, fees, agent commissions, notifications and settlement reconciliation.

## Technology stack

- C# / ASP.NET Core on .NET 10
- Entity Framework Core 10
- PostgreSQL 16
- xUnit
- Docker and Docker Compose
- GitHub Actions

## Prerequisites

- .NET 10 SDK (for local build and tests)
- Docker Engine or Docker Desktop with Compose v2

## Run with Docker

From the repository root:

```bash
docker compose up --build
```

The stack starts PostgreSQL, the API, and the mock biller service. The API applies EF Core migrations at startup. Local endpoints:

- API: http://localhost:8080
- Health: http://localhost:8080/health
- Swagger (Development): http://localhost:8080/swagger
- Mock billers: http://localhost:8081/health

PostgreSQL data is stored in the project-owned named volume
`paylink_paylink_postgres_data`. Keep the volume for normal restarts. Use
`docker compose down -v` only when intentionally deleting the local database.

The mock biller service is for local development and testing only. Do not expose it publicly. The configured ElectroCo signing secret is also a local-only value.

Stop the stack with:

```bash
docker compose down
```

To remove the local database volume as well (destructive):

```bash
docker compose down -v
```

## Build and test locally

Build the solution:

```bash
dotnet restore PayLink.sln
dotnet build PayLink.sln --configuration Release
```

The integration tests use a dedicated PostgreSQL database named `paylink_wallet_test`. Start a local database with the host port mapping, then create and migrate that test database:

```bash
docker compose -f docker-compose.yml -f docker-compose.local.yml up -d db
docker compose exec -T db psql -U paylink -d postgres -c "CREATE DATABASE paylink_wallet_test;"
export ConnectionStrings__DefaultConnection="Host=localhost;Port=5433;Database=paylink_wallet_test;Username=paylink;Password=paylink_dev"
export PAYLINK_TEST_CONNECTION="$ConnectionStrings__DefaultConnection"
dotnet tool install --global dotnet-ef --version 10.0.15
dotnet ef database update --project src/PayLink.Api --startup-project src/PayLink.Api
dotnet test PayLink.sln --configuration Release
```

PowerShell equivalent:

```powershell
docker compose -f docker-compose.yml -f docker-compose.local.yml up -d db
$exists = docker compose -f docker-compose.yml -f docker-compose.local.yml exec -T db psql -U paylink -d postgres -tAc "SELECT 1 FROM pg_database WHERE datname='paylink_wallet_test'"
if ($exists.Trim() -ne '1') { docker compose -f docker-compose.yml -f docker-compose.local.yml exec -T db psql -U paylink -d postgres -c 'CREATE DATABASE paylink_wallet_test;' }
$testConnection = 'Host=localhost;Port=5433;Database=paylink_wallet_test;Username=paylink;Password=paylink_dev'
$env:ConnectionStrings__DefaultConnection = $testConnection
$env:PAYLINK_TEST_CONNECTION = $testConnection
dotnet ef database update --project src/PayLink.Api --startup-project src/PayLink.Api
dotnet test PayLink.sln --configuration Release
```

If the test database already exists, skip the `CREATE DATABASE` command. Keep the test database separate from your local demo database. The test connection guard rejects any database other than `paylink_wallet_test`.

## Useful checks

```bash
docker compose ps
docker compose logs -f api
curl --fail http://localhost:8080/health
curl --fail http://localhost:8081/health
```

## Project structure

```text
PayLink/
├── docs/                 # Requirements, diagrams, module handoffs and review
├── src/PayLink.Api/      # ASP.NET Core API and domain modules
├── src/PayLink.MockBillers/ # Local mock provider endpoints
├── tests/PayLink.Tests/  # Automated tests
├── Dockerfile
├── docker-compose.yml
├── PayLink.sln
└── README.md
```

## Project documentation

- `docs/requirements.md` — functional and non-functional requirements, user stories and agreed ambiguities.
- `docs/design/` — ERD, domain class diagram, payment state diagram, use cases and sequence diagrams.
- `docs/contracts/phase2-shared-contracts.md` — shared module contracts.
- `docs/review-and-fixes.md` — review findings, applied fixes and outstanding gaps.
- `docs/deployment/local-deployment.md` — local deployment and rollback notes.
- `docs/deployment/deployment-comparison.md` — local, AWS and Azure deployment trade-offs.
- `docs/performance/load-test-evidence.md` — repeatable load-test command and recorded results.
- `docs/adr/` — accepted architecture decision records.
- `docs/final-report.md` — implementation, verification and submission handoff.

## Current implementation scope

The repository contains the Phase 2 implementation for accounts and wallets,
payment orchestration, biller adapters, bill inquiry, fee/commission handling,
fraud rules, durable dispatch and payment events, notifications, refunds,
reporting and reconciliation. Remaining verification and manual submission
items are tracked in `docs/phase2-gap-matrix.md`; review that matrix before
presenting the project as fully compliant.

## CI

The GitHub Actions workflow restores, formats, builds and tests the solution on pushes and pull requests. Run the same commands locally before opening a pull request.
