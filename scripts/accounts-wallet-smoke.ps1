param([string]$BaseUrl = 'https://localhost:7110')
$ErrorActionPreference = 'Stop'
if ($BaseUrl.TrimEnd('/') -ne 'https://localhost:7110') {
    throw 'This demo script only targets https://localhost:7110.'
}
$BaseUrl = $BaseUrl.TrimEnd('/')
$script:Passed = 0
function Check($Condition, [string]$Message) {
    if (-not $Condition) { throw "FAILED: $Message" }
    $script:Passed++
    Write-Host "PASS: $Message"
}
function Call-Api {
    param([string]$Method, [string]$Path, $Body = $null,
          [string]$Token = '', [int]$Expected = 200, [hashtable]$ExtraHeaders = @{})
    $headers = @{}
    foreach ($key in $ExtraHeaders.Keys) { $headers[$key] = $ExtraHeaders[$key] }
    if ($Token) { $headers['Authorization'] = "Bearer $Token" }
    $p = @{ Method = $Method; Uri = "$BaseUrl$Path"; Headers = $headers;
            UseBasicParsing = $true; ErrorAction = 'Stop'; TimeoutSec = 30 }
    if ($null -ne $Body) { $p.Body = ($Body | ConvertTo-Json -Depth 8 -Compress); $p.ContentType = 'application/json' }
    try {
        $r = Invoke-WebRequest @p
        $status = [int]$r.StatusCode
    } catch {
        if ($null -eq $_.Exception.Response) { throw }
        $status = [int]$_.Exception.Response.StatusCode
        if ($status -ne $Expected) { throw "FAILED: $Method $Path expected $Expected, got $status" }
        Check $true "$Method $Path => $status"
        return
    }
    Check ($status -eq $Expected) "$Method $Path => $status (expected $Expected)"
    if ($r.Content) { return ($r.Content | ConvertFrom-Json) }
}
function Login([string]$Email, [string]$Password) {
    $result = Call-Api -Method POST -Path '/api/auth/login' -Body @{email=$Email;password=$Password}
    Check (-not [string]::IsNullOrWhiteSpace($result.accessToken)) 'Login returns a token'
    return $result.accessToken
}
$secret = Read-Host 'Enter existing local admin password' -AsSecureString
$credential = [System.Management.Automation.PSCredential]::new('local-admin', $secret)
try {
    $admin = Login 'admin@paylink.test' ($credential.GetNetworkCredential().Password)
    $pw = [guid]::NewGuid().ToString('N')
    $email = "smoke-$([guid]::NewGuid().ToString('N'))@example.com"
    $customer = Call-Api -Method POST -Path '/api/accounts/register' -Body @{name='Smoke Customer';email=$email;phone='01012345678';password=$pw} -Expected 201
    Check ($customer.verificationLevel -eq 'Basic' -and $customer.status -eq 'Active') 'New customer is basic and active'
    $null = Call-Api -Method POST -Path '/api/auth/login' -Body @{email=$email;password=[guid]::NewGuid().ToString('N')} -Expected 401
    $token = Login $email $pw
    $wallet = $customer.walletId
    $id = $customer.id
    $null = Call-Api -Method GET -Path "/api/wallets/$wallet/balance" -Expected 401 -ExtraHeaders @{'X-Actor-Id'=$id}
    $null = Call-Api -Method GET -Path "/api/wallets/$wallet/balance" -Token 'invalid-token' -Expected 401
    $balance = Call-Api -Method GET -Path "/api/wallets/$wallet/balance" -Token $token
    Check ([decimal]$balance.availableBalance -eq 0 -and [decimal]$balance.heldBalance -eq 0) 'New wallet is empty'
    $topup = @{amount=1000;source='Card';referenceId=[guid]::NewGuid().ToString()}
    $balance = Call-Api -Method POST -Path "/api/wallets/$wallet/topup" -Token $token -Body $topup
    Check ([decimal]$balance.availableBalance -eq 1000) 'Top-up credited 1000 EGP'
    $balance = Call-Api -Method POST -Path "/api/wallets/$wallet/topup" -Token $token -Body $topup
    Check ([decimal]$balance.availableBalance -eq 1000) 'Duplicate reference did not credit twice'
    $history = @(Call-Api -Method GET -Path "/api/wallets/$wallet/transactions" -Token $token)
    Check ($history.Count -eq 1) 'One ledger movement for duplicate top-up'
    $null = Call-Api -Method POST -Path "/api/wallets/$wallet/topup" -Token $token -Body @{amount=-100;source='Card';referenceId=[guid]::NewGuid().ToString()} -Expected 400
    $null = Call-Api -Method PATCH -Path "/api/accounts/$id/verify" -Token $token -Expected 403 -ExtraHeaders @{'X-Actor-Id'=[guid]::NewGuid().ToString()}
    $verified = Call-Api -Method PATCH -Path "/api/accounts/$id/verify" -Token $admin
    Check ($verified.verificationLevel -eq 'Verified') 'Admin verified customer'
    $blocked = Call-Api -Method PATCH -Path "/api/accounts/$id/block" -Token $admin -Body @{reason='Smoke test';blockedUntil=$null}
    Check ($blocked.status -eq 'Blocked') 'Admin blocked customer'
    $active = Call-Api -Method PATCH -Path "/api/accounts/$id/unblock" -Token $admin
    Check ($active.status -eq 'Active') 'Admin unblocked customer'
    $otherEmail = "other-$([guid]::NewGuid().ToString('N'))@example.com"
    $other = Call-Api -Method POST -Path '/api/accounts/register' -Body @{name='Other Customer';email=$otherEmail;phone='01012345679';password=$pw} -Expected 201
    $null = Call-Api -Method GET -Path "/api/wallets/$($other.walletId)/balance" -Token $token -Expected 403
    $agentEmail = "agent-$([guid]::NewGuid().ToString('N'))@example.com"
    $agentBody = @{name='Smoke Agent';email=$agentEmail;phone='01012345670';password=$pw;agentCode=[guid]::NewGuid().ToString('N');terminalId=[guid]::NewGuid().ToString('N')}
    $null = Call-Api -Method POST -Path '/api/accounts/agents' -Token $token -Body $agentBody -Expected 403
    $agent = Call-Api -Method POST -Path '/api/accounts/agents' -Token $admin -Body $agentBody -Expected 201
    $agentToken = Login $agentEmail $pw
    $receipt = Call-Api -Method POST -Path "/api/wallets/$wallet/topup" -Token $agentToken -Body @{amount=500;source='AgentCash';referenceId=[guid]::NewGuid().ToString()}
    Check ($null -eq $receipt.availableBalance) 'Agent cash receipt does not disclose customer balance'
    $balance = Call-Api -Method GET -Path "/api/wallets/$wallet/balance" -Token $token
    Check ([decimal]$balance.availableBalance -eq 1500) 'Agent cash credited customer wallet'
    $null = Call-Api -Method GET -Path "/api/wallets/$wallet/balance" -Token $agentToken -Expected 403
    Write-Host "Completed: $script:Passed checks passed. Local demo records retained."
} finally {
    $credential = $null
    $secret.Dispose()
    $pw = $null; $admin = $null; $token = $null; $agentToken = $null
}
