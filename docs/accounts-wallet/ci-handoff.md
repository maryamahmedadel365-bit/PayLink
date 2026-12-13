# CI handoff to Person 4 (merge instructions, not a workflow replacement)

Original `.github/workflows/ci.yml` uses `ubuntu-latest`, .NET 10 setup, restore, `dotnet format`, Release build and test. The wallet/account integration tests now require PostgreSQL with a migrated dedicated database. Merge the following under the existing `build-and-test` job alongside `runs-on`, before `steps`. If the job already has services or environment entries, merge the keys rather than duplicating them.

```yaml
    services:
      postgres:
        image: postgres:16
        env:
          POSTGRES_DB: paylink_wallet_test
          POSTGRES_USER: paylink
          POSTGRES_PASSWORD: paylink_dev
        ports:
          - 5432:5432
        options: >-
          --health-cmd "pg_isready -U paylink -d paylink_wallet_test"
          --health-interval 5s
          --health-timeout 5s
          --health-retries 10
    env:
      PAYLINK_TEST_CONNECTION: "Host=localhost;Port=5432;Database=paylink_wallet_test;Username=paylink;Password=paylink_dev"
      ConnectionStrings__DefaultConnection: "Host=localhost;Port=5432;Database=paylink_wallet_test;Username=paylink;Password=paylink_dev"
```

These are ephemeral CI test credentials, not production secrets. After restore/build, before Test, add the migration step; replace the existing Test step with the following. EF CLI 10.0.15 matches the previously installed EF Design package; update together if the team changes versions.

```yaml
      - name: Migrate test database
        run: |
          dotnet tool install --tool-path "$RUNNER_TEMP/ef-tools" dotnet-ef --version 10.0.15
          "$RUNNER_TEMP/ef-tools/dotnet-ef" database update --project src/PayLink.Api --startup-project src/PayLink.Api --configuration Release --no-build

      - name: Test with coverage
        run: dotnet test PayLink.sln --no-build --configuration Release --collect:"XPlat Code Coverage"

      - name: Measure AccountsWallet scoped coverage
        shell: pwsh
        run: ./scripts/accounts-wallet-coverage.ps1

      - name: Upload coverage reports
        if: always()
        uses: actions/upload-artifact@v4
        with:
          name: coverage-reports
          path: '**/TestResults/**/coverage.cobertura.xml'
          if-no-files-found: warn
```

The scoped script fails when Person 1 coverage is not above 70%. The brief requires team-wide domain coverage reported by the pipeline: agree on a domain-class inclusion filter across all modules and calculate the aggregate separately. If more than one test project generates a report, explicitly merge coverage reports rather than taking the newest. The original scaffold has one test project. The CI job also needs image build, team deployment and rollback steps under Person 4 ownership; this patch is only the DB/tests/coverage integration. Do not assume the original Docker API container can expose the local-demo-only protected routes. Coordinate HTTPS, local-only port binding, migration and identity provisioning for the team demo; do not deploy the demo auth mode publicly.
