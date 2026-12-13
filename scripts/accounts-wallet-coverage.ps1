param([string]$ReportPath)
$ErrorActionPreference = 'Stop'
if (-not $ReportPath) {
    $report = Get-ChildItem -Path tests -Recurse -Filter coverage.cobertura.xml |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if (-not $report) { throw 'Generate coverage using dotnet test --collect:"XPlat Code Coverage" first.' }
    $ReportPath = $report.FullName
}
[xml]$xml = Get-Content -LiteralPath $ReportPath -Raw
# Explicit Person 1 scope: business services, domain models and value objects.
# Excludes controllers, repositories, migrations and Program.
$classes = @($xml.SelectNodes('//class') | Where-Object {
    $_.GetAttribute('name') -match '^PayLink\.Api\.Features\.AccountsWallet\.(Models|ValueObjects|Services)\.' -and
    $_.GetAttribute('name') -notmatch '\.LocalAdminBootstrap([+.]|$)'
})
if ($classes.Count -eq 0) { throw 'No matching AccountsWallet domain/business classes found.' }
$lines = @($classes | ForEach-Object { $_.SelectNodes('./lines/line') })
if ($lines.Count -eq 0) { throw 'No instrumented lines found.' }
$covered = @($lines | Where-Object { [int]$_.GetAttribute('hits') -gt 0 }).Count
$rate = 100.0 * $covered / $lines.Count
Write-Host "Report: $ReportPath"
Write-Host ('Person 1 scoped line coverage: {0:F2}% ({1}/{2} lines)' -f $rate,$covered,$lines.Count)
Write-Host ('Whole report line coverage: {0:P2}' -f [double]$xml.coverage.'line-rate')
if ($rate -le 70) { throw 'Person 1 scope is not above 70%; add tests.' }
Write-Host 'Person 1 scope exceeds 70%. Team-wide domain coverage must be measured separately.'
