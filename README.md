\# PayLink



!\[PayLink CI](https://github.com/maryamahmedadel365-bit/PayLink/actions/workflows/ci.yml/badge.svg?branch=main)



\## Project Overview



PayLink is a bill-payment and digital wallet backend developed as a Software Engineering year-work project by Team 4.



Phase 1 focuses on requirements analysis, system design, and the DevOps foundation.



\## Technology Stack



\- C# and .NET 10

\- ASP.NET Core

\- PostgreSQL 16

\- xUnit

\- Docker and Docker Compose

\- GitHub Actions



\## Prerequisites



\- Git

\- Docker Desktop with Docker Compose

\- .NET 10 SDK (for local development and testing)



\## Clone the Repository



```bash

git clone https://github.com/maryamahmedadel365-bit/PayLink.git

cd PayLink

```



\## Run the Application



Start the application and database:



```bash

docker compose up

```



The API is available at:



\- Main endpoint: http://localhost:8080

\- Health endpoint: http://localhost:8080/health



\## Check Running Containers



```bash

docker compose ps

```



\## Stop the Application



```bash

docker compose down

```



\## Build the Application Locally



```bash

dotnet restore PayLink.sln

dotnet build PayLink.sln

```



\## Run Automated Tests



```bash

dotnet test PayLink.sln

```



\## Continuous Integration



The GitHub Actions workflow automatically performs the following checks on every push and pull request:



1\. Restore dependencies.

2\. Verify code formatting.

3\. Build the application.

4\. Execute automated tests.



\## Project Structure



```text

PayLink/

├── .github/workflows/

├── docs/

│   └── design/

├── src/

│   └── PayLink.Api/

├── tests/

│   └── PayLink.Tests/

├── Dockerfile

├── docker-compose.yml

├── NuGet.Config

├── global.json

├── PayLink.sln

└── README.md

```



\## Phase 1 Status



The initial application skeleton, Docker configuration, PostgreSQL container, automated test and continuous integration workflow have been established.



Business functionality will be implemented in Phase 2.

