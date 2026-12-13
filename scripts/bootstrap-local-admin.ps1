$ErrorActionPreference = 'Stop'
if (-not (Test-Path 'PayLink.sln')) { throw 'Run from repository root.' }
$secret = Read-Host 'Set initial local admin password (12-128 characters)' -AsSecureString
$credential = [System.Management.Automation.PSCredential]::new('local-admin', $secret)
try {
    $env:PAYLINK_BOOTSTRAP_PASSWORD = $credential.GetNetworkCredential().Password
    $env:PayLink__BootstrapLocalAdmin = 'true'
    $env:PayLink__EnableLocalDemo = 'true'
    $env:ConnectionStrings__DefaultConnection = 'Host=localhost;Port=5433;Database=paylink;Username=paylink;Password=paylink_dev'
    dotnet run --project src/PayLink.Api --launch-profile https
    if ($LASTEXITCODE -ne 0) { throw 'Admin bootstrap failed.' }
} finally {
    Remove-Item Env:PAYLINK_BOOTSTRAP_PASSWORD -ErrorAction SilentlyContinue
    Remove-Item Env:PayLink__BootstrapLocalAdmin -ErrorAction SilentlyContinue
    $credential = $null
    $secret.Dispose()
}
