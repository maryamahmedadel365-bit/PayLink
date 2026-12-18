[CmdletBinding()]
param(
    [string]$ResultsPath = "TestResults",
    [double]$MinimumPercent = 70.0
)

$ErrorActionPreference = "Stop"

$report = Get-ChildItem -LiteralPath $ResultsPath -Filter "coverage.cobertura.xml" -File -Recurse |
    Sort-Object LastWriteTime |
    Select-Object -Last 1

if ($null -eq $report) {
    throw "No coverage.cobertura.xml report was found under '$ResultsPath'."
}

[xml]$coverage = Get-Content -LiteralPath $report.FullName -Raw
$uniqueLines = @{}

foreach ($class in @($coverage.coverage.packages.package.classes.class)) {
    $file = [string]$class.filename
    if ([string]::IsNullOrWhiteSpace($file)) {
        continue
    }

    $normalizedFile = $file.Replace('\', '/')
    $isExcluded = $normalizedFile.Contains('/Controllers/') -or
        $normalizedFile.Contains('/DTOs/') -or
        $normalizedFile.Contains('/Repositories/') -or
        $normalizedFile.Contains('/Contracts/') -or
        $normalizedFile.Contains('/Interfaces/')

    if (-not $normalizedFile.StartsWith('Features/') -or $isExcluded) {
        continue
    }

    foreach ($method in @($class.methods.method)) {
        foreach ($line in @($method.lines.line)) {
            $lineNumber = [string]$line.number
            if ([string]::IsNullOrWhiteSpace($lineNumber)) {
                continue
            }

            $key = "$normalizedFile|$lineNumber"
            $hits = [int]$line.hits
            if (-not $uniqueLines.ContainsKey($key) -or $hits -gt $uniqueLines[$key].Hits) {
                $uniqueLines[$key] = [pscustomobject]@{
                    File = $normalizedFile
                    Number = $lineNumber
                    Hits = $hits
                }
            }
        }
    }
}

$validLines = @($uniqueLines.Values)
$coveredLines = @($validLines | Where-Object { $_.Hits -gt 0 })
$percentage = if ($validLines.Count -eq 0) {
    0.0
} else {
    100.0 * $coveredLines.Count / $validLines.Count
}

$roundedPercentage = [math]::Round($percentage, 2)
Write-Host ("Domain coverage: {0}/{1} lines ({2}%), minimum {3}%" -f `
    $coveredLines.Count, $validLines.Count, $roundedPercentage, $MinimumPercent)
Write-Host "Scope: Features excluding Controllers, DTOs, Repositories, Contracts and Interfaces."
Write-Host "Report: $($report.FullName)"

if ($percentage -lt $MinimumPercent) {
    throw "Domain coverage is below the required minimum of $MinimumPercent%."
}
