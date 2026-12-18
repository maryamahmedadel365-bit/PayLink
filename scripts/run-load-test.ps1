[CmdletBinding()]
param(
    [string]$BaseUrl = "http://localhost:8080",
    [ValidateRange(1, 10000)]
    [int]$TargetRps = 100,
    [ValidateRange(1, 3600)]
    [int]$DurationSeconds = 60,
    [ValidateRange(5, 10000)]
    [decimal]$Amount = 5,
    [ValidateRange(1, 1000)]
    [int]$CustomerCount = 8,
    [string]$OutputPath = ".\artifacts\load-test-results\load-test-result.json",
    [switch]$FailOnTargetMiss
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"
[void][System.Reflection.Assembly]::LoadWithPartialName("System.Net.Http")
[System.Net.ServicePointManager]::DefaultConnectionLimit = [math]::Max(
    [System.Net.ServicePointManager]::DefaultConnectionLimit,
    [math]::Max(1000, $TargetRps * 2))
$api = $BaseUrl.TrimEnd("/")

function Invoke-ApiJson {
    param(
        [ValidateSet("Get", "Post")]
        [string]$Method,
        [string]$Uri,
        [hashtable]$Headers = @{},
        [object]$Body
    )

    $json = if ($null -eq $Body) { $null } else { $Body | ConvertTo-Json -Compress }
    $parameters = @{
        Method      = $Method
        Uri         = $Uri
        Headers     = $Headers
        UseBasicParsing = $true
    }
    if ($null -ne $json) {
        $parameters.ContentType = "application/json"
        $parameters.Body = $json
    }
    for ($attempt = 0; $attempt -lt 6; $attempt++) {
        try {
            return Invoke-RestMethod @parameters
        }
        catch {
            $statusCode = 0
            if ($null -ne $_.Exception.Response) {
                try { $statusCode = [int]$_.Exception.Response.StatusCode } catch { $statusCode = 0 }
            }
            if ($statusCode -ne 429 -or $attempt -eq 5) { throw }
            Start-Sleep -Seconds ([math]::Min(10, [math]::Pow(2, $attempt)))
        }
    }
    throw "The API request did not complete after retrying rate-limit responses."
}

$runId = [Guid]::NewGuid().ToString("N")
$accounts = [System.Collections.Generic.List[object]]::new()
for ($customerNumber = 1; $customerNumber -le $CustomerCount; $customerNumber++) {
    $customerRunId = "$runId-$customerNumber"
    $email = "load-$customerRunId@example.com"
    $phone = "01" + (Get-Random -Minimum 100000000 -Maximum 999999999).ToString()
    $password = "LoadTest!$runId"
    $account = Invoke-ApiJson -Method Post -Uri "$api/api/accounts/register" -Body @{
        name = "PayLink Load Test $customerNumber"
        email = $email
        phone = $phone
        password = $password
    }
    $login = Invoke-ApiJson -Method Post -Uri "$api/api/auth/login" -Body @{
        email = $email
        password = $password
    }
    $tokenProperty = @("access_token", "accessToken") |
        Where-Object { $login.PSObject.Properties.Name -contains $_ } |
        Select-Object -First 1
    $token = if ($null -eq $tokenProperty) { "" } else { [string]$login.$tokenProperty }
    if ([string]::IsNullOrWhiteSpace($token)) { throw "Login did not return an access token." }
    $accounts.Add([pscustomobject]@{
        Id = $account.id
        WalletId = $account.walletId
        Token = $token
    })
}

$catalogResponse = Invoke-ApiJson -Method Get -Uri "$api/api/billers"
$catalog = [System.Collections.Generic.List[object]]::new()
foreach ($catalogItem in @($catalogResponse)) {
    foreach ($biller in $catalogItem) { $catalog.Add($biller) }
}
$electroCo = @($catalog | Where-Object { $_.code -eq "ELECTROCO" }) | Select-Object -First 1
if ($null -eq $electroCo) { throw "ELECTROCO is missing from the biller catalog." }
$service = @($electroCo.services) | Select-Object -First 1
if ($null -eq $service) { throw "ELECTROCO has no configured service." }

$reservePerAccount = [math]::Max(
    [decimal]1000000,
    ($Amount * $TargetRps * $DurationSeconds * 2) / $CustomerCount)
foreach ($loadAccount in $accounts) {
    Invoke-ApiJson -Method Post -Uri "$api/api/wallets/$($loadAccount.WalletId)/topup" `
        -Headers @{ Authorization = "Bearer $($loadAccount.Token)" } -Body @{
            amount = $reservePerAccount
            source = "Card"
            referenceId = [Guid]::NewGuid()
        } | Out-Null
}

foreach ($loadAccount in $accounts) {
    $accountReference = "METER-LOAD-$($loadAccount.Id.ToString('N').Substring(0, 12))"
    $inquiry = Invoke-ApiJson -Method Post -Uri "$api/api/payments/inquiries" `
        -Headers @{ Authorization = "Bearer $($loadAccount.Token)" } -Body @{
            customerId = $loadAccount.Id
            serviceId = $service.id
            billerCode = "ELECTROCO"
            billerAccountRef = $accountReference
        }
    $loadAccount | Add-Member -NotePropertyName InquiryId -NotePropertyValue $inquiry.inquiryId -Force
    $loadAccount | Add-Member -NotePropertyName InquiryAmount -NotePropertyValue ([decimal]$inquiry.amount) -Force
    $loadAccount | Add-Member -NotePropertyName InquiryAccountReference -NotePropertyValue $accountReference -Force
}

$results = [System.Collections.Generic.List[object]]::new()
$pending = [System.Collections.Generic.List[object]]::new()
$httpHandler = [System.Net.Http.HttpClientHandler]::new()
if ($httpHandler.PSObject.Properties.Name -contains "MaxConnectionsPerServer") {
    $httpHandler.MaxConnectionsPerServer = [math]::Max(100, $TargetRps * 2)
}
$httpClient = [System.Net.Http.HttpClient]::new($httpHandler)
$httpClient.Timeout = [TimeSpan]::FromSeconds(30)
$runStarted = [DateTimeOffset]::UtcNow

for ($second = 0; $second -lt $DurationSeconds; $second++) {
    $batchStarted = [DateTimeOffset]::UtcNow
    foreach ($requestNumber in 1..$TargetRps) {
        $loadAccount = $accounts[(($second * $TargetRps + $requestNumber - 1) % $accounts.Count)]
        $requestStarted = [DateTimeOffset]::UtcNow
        $payload = @{
            customerId = $loadAccount.Id
            agentId = $null
            serviceId = $service.id
            billerCode = "ELECTROCO"
            billerAccountRef = $loadAccount.InquiryAccountReference
            amount = $loadAccount.InquiryAmount
            idempotencyKey = "load-$second-$requestNumber-$([Guid]::NewGuid().ToString('N'))"
            inquiryId = $loadAccount.InquiryId
        } | ConvertTo-Json -Compress
        $content = [System.Net.Http.StringContent]::new(
            $payload,
            [System.Text.Encoding]::UTF8,
            "application/json")
        $request = [System.Net.Http.HttpRequestMessage]::new(
            [System.Net.Http.HttpMethod]::Post, "$api/api/payments")
        $request.Headers.Authorization =
            [System.Net.Http.Headers.AuthenticationHeaderValue]::new("Bearer", $loadAccount.Token)
        $request.Content = $content
        $pending.Add([pscustomobject]@{
            Task = $httpClient.SendAsync($request)
            StartedUtc = $requestStarted
            Request = $request
        })
    }

    $elapsed = ([DateTimeOffset]::UtcNow - $batchStarted).TotalMilliseconds
    if ($elapsed -lt 1000) { Start-Sleep -Milliseconds ([int](1000 - $elapsed)) }
}

$drainDeadline = [DateTimeOffset]::UtcNow.AddSeconds(30)
while ($pending.Count -gt 0 -and [DateTimeOffset]::UtcNow -lt $drainDeadline) {
    for ($index = $pending.Count - 1; $index -ge 0; $index--) {
        $item = $pending[$index]
        if (-not $item.Task.IsCompleted) { continue }
        try {
            $response = $item.Task.GetAwaiter().GetResult()
            $results.Add([pscustomobject]@{
                StatusCode = [int]$response.StatusCode
                LatencyMs = [math]::Round(([DateTimeOffset]::UtcNow - $item.StartedUtc).TotalMilliseconds, 2)
                Error = $null
            })
            $response.Dispose()
        }
        catch {
            $results.Add([pscustomobject]@{
                StatusCode = 0
                LatencyMs = [math]::Round(([DateTimeOffset]::UtcNow - $item.StartedUtc).TotalMilliseconds, 2)
                Error = $_.Exception.Message
            })
        }
        $item.Request.Dispose()
        $pending.RemoveAt($index)
    }
    if ($pending.Count -gt 0) { Start-Sleep -Milliseconds 25 }
}

if ($pending.Count -gt 0) {
    $httpClient.CancelPendingRequests()
    foreach ($item in @($pending)) {
        $results.Add([pscustomobject]@{
            StatusCode = 0
            LatencyMs = [math]::Round(([DateTimeOffset]::UtcNow - $item.StartedUtc).TotalMilliseconds, 2)
            Error = "Request did not complete within the 30-second drain timeout."
        })
        $item.Request.Dispose()
    }
    $pending.Clear()
}
$httpClient.Dispose()

$wallSeconds = ([DateTimeOffset]::UtcNow - $runStarted).TotalSeconds
$total = $results.Count
$successful = @($results | Where-Object { $_.StatusCode -ge 200 -and $_.StatusCode -lt 300 }).Count
$failed = $total - $successful
$latencies = @($results | Where-Object { $_.StatusCode -gt 0 } | ForEach-Object LatencyMs | Sort-Object)
$p95 = 0
if ($latencies.Count -gt 0) {
    $p95Index = [math]::Min($latencies.Count - 1, [math]::Ceiling($latencies.Count * 0.95) - 1)
    $p95 = $latencies[$p95Index]
}

$report = [ordered]@{
    startedUtc = $runStarted.UtcDateTime.ToString("O")
    baseUrl = $api
    targetRequestsPerSecond = $TargetRps
    durationSeconds = $DurationSeconds
    customerCount = $CustomerCount
    totalRequests = $total
    successfulRequests = $successful
    failedRequests = $failed
    observedRequestsPerSecond = [math]::Round($total / $wallSeconds, 2)
    errorRatePercent = if ($total -eq 0) { 100 } else { [math]::Round(($failed / $total) * 100, 2) }
    p95LatencyMs = $p95
    sampleErrors = @($results | Where-Object { -not [string]::IsNullOrWhiteSpace($_.Error) } |
        Select-Object -First 5 -ExpandProperty Error)
    statusCodes = @($results | Group-Object StatusCode | ForEach-Object {
        [ordered]@{ statusCode = [int]$_.Name; count = $_.Count }
    })
}

$outputDirectory = Split-Path -Parent $OutputPath
if (-not [string]::IsNullOrWhiteSpace($outputDirectory)) {
    New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
}
$report | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $OutputPath -Encoding utf8
$report | Format-List

if ($FailOnTargetMiss -and $report.observedRequestsPerSecond -lt $TargetRps) {
    exit 1
}
