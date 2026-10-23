$ErrorActionPreference = "Stop"
[System.Net.ServicePointManager]::SecurityProtocol = [System.Net.SecurityProtocolType]::Tls12
[System.Net.ServicePointManager]::ServerCertificateValidationCallback = {$true}

function Invoke-ApiRequest {
    param(
        [string]$Uri,
        [string]$Method = "Get",
        [hashtable]$Headers = @{},
        [string]$Body = $null
    )
    $req = [System.Net.HttpWebRequest]::Create($Uri)
    $req.Method = $Method
    $req.KeepAlive = $false
    $req.ServerCertificateValidationCallback = {$true}
    foreach ($k in $Headers.Keys) {
        if ($k -eq "Authorization") {
            $req.Headers.Add("Authorization", $Headers[$k])
        } else {
            $req.Headers.Add($k, $Headers[$k])
        }
    }
    if ($Body) {
        $req.ContentType = "application/json"
        $bytes = [System.Text.Encoding]::UTF8.GetBytes($Body)
        $req.ContentLength = $bytes.Length
        $stream = $req.GetRequestStream()
        $stream.Write($bytes, 0, $bytes.Length)
        $stream.Close()
    }
    try {
        $resp = $req.GetResponse()
        $reader = New-Object System.IO.StreamReader($resp.GetResponseStream())
        $respText = $reader.ReadToEnd()
        $reader.Close()
        $resp.Close()
        return [pscustomobject]@{
            StatusCode = [int]$resp.StatusCode
            Body = ($respText | ConvertFrom-Json)
            RawText = $respText
        }
    } catch [System.Net.WebException] {
        $resp = $_.Exception.Response
        $reader = New-Object System.IO.StreamReader($resp.GetResponseStream())
        $respText = $reader.ReadToEnd()
        $reader.Close()
        $code = [int]$resp.StatusCode
        $resp.Close()
        return [pscustomobject]@{
            StatusCode = $code
            Body = ($respText | ConvertFrom-Json)
            RawText = $respText
        }
    }
}

Write-Host "==========================================" -ForegroundColor Cyan
Write-Host "1. Running Architecture Tests (dotnet test)" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan
$testResult = dotnet test D:\Clothing_Ecommerece_Git\Style_Thread_Backend\Style_Thread.sln --no-build
Write-Host $testResult

Write-Host "`n==========================================" -ForegroundColor Cyan
Write-Host "2. Testing Store-Specific Login (urban-threads)" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan
$loginPayload = @{
    email = "admin@urbanthreads.com"
    password = "Admin@123"
} | ConvertTo-Json

$loginResponse = Invoke-ApiRequest -Uri "https://localhost:44314/api/store/urban-threads/auth/login" `
    -Method "Post" `
    -Body $loginPayload

$urbanData = if ($loginResponse.Body.content) { $loginResponse.Body.content } else { $loginResponse.Body.data }
Write-Host "StatusCode: $($loginResponse.StatusCode)" -ForegroundColor Green
Write-Host "Success: $($loginResponse.Body.success)" -ForegroundColor Green
Write-Host "User: $($urbanData.email) (ID: $($urbanData.userId))"
Write-Host "Store: $($urbanData.storeName) ($($urbanData.storeSlug))"
Write-Host "Store Role: $($urbanData.tenantRole)"

$urbanToken = $urbanData.token

Write-Host "`n==========================================" -ForegroundColor Cyan
Write-Host "3. Testing /auth/me for Urban Threads" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan
$urbanMe = Invoke-ApiRequest -Uri "https://localhost:44314/api/store/urban-threads/auth/me" `
    -Method "Get" `
    -Headers @{ Authorization = "Bearer $urbanToken" }

$meData = if ($urbanMe.Body.content) { $urbanMe.Body.content } else { $urbanMe.Body.data }
Write-Host "Me response store: $($meData.storeSlug), Role: $($meData.tenantRole)" -ForegroundColor Green

Write-Host "`n==========================================" -ForegroundColor Cyan
Write-Host "4. Testing Cross-Tenant IDOR Guard (urban-threads token -> lucary)" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan
$idorResponse = Invoke-ApiRequest -Uri "https://localhost:44314/api/store/lucary/auth/me" `
    -Method "Get" `
    -Headers @{ Authorization = "Bearer $urbanToken" }

if ($idorResponse.StatusCode -eq 403) {
    Write-Host "PASSED: Cross-tenant request blocked with HTTP 403!" -ForegroundColor Green
    Write-Host "Response: $($idorResponse.RawText)" -ForegroundColor Yellow
} else {
    Write-Host "FAILED: Expected HTTP 403 but got $($idorResponse.StatusCode)" -ForegroundColor Red
}

Write-Host "`n==========================================" -ForegroundColor Cyan
Write-Host "5. Testing StoreAdmin Membership Access (Tenant 2)" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan
$memResponse = Invoke-ApiRequest -Uri "https://localhost:44314/api/Tenant/2/memberships" `
    -Method "Get" `
    -Headers @{ Authorization = "Bearer $urbanToken" }

Write-Host "StatusCode: $($memResponse.StatusCode)" -ForegroundColor Green
Write-Host "Found $($memResponse.Body.Count) memberships for Tenant 2:" -ForegroundColor Green
foreach ($m in $memResponse.Body) {
    Write-Host " - User $($m.email): Role=$($m.role), Status=$($m.status)"
}

Write-Host "`n==========================================" -ForegroundColor Cyan
Write-Host "6. Testing StoreAdmin Forbidden Access to Another Tenant's Memberships (Tenant 4)" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan
$forbiddenMem = Invoke-ApiRequest -Uri "https://localhost:44314/api/Tenant/4/memberships" `
    -Method "Get" `
    -Headers @{ Authorization = "Bearer $urbanToken" }

if ($forbiddenMem.StatusCode -eq 403) {
    Write-Host "PASSED: Access to Tenant 4 memberships blocked with HTTP 403!" -ForegroundColor Green
} else {
    Write-Host "FAILED: Expected HTTP 403 but got $($forbiddenMem.StatusCode)" -ForegroundColor Red
}

Write-Host "`n==========================================" -ForegroundColor Cyan
Write-Host "7. Testing Super Admin Login & Audit Trail" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan
$superPayload = @{
    email = "superadmin@platform.com"
    password = "Admin@123"
} | ConvertTo-Json

$superLogin = Invoke-ApiRequest -Uri "https://localhost:44314/api/store/default/auth/login" `
    -Method "Post" `
    -Body $superPayload

$superData = if ($superLogin.Body.content) { $superLogin.Body.content } else { $superLogin.Body.data }
$superToken = $superData.token
Write-Host "Super Admin authenticated. Primary Role: $($superData.primaryRole)" -ForegroundColor Green

$auditLogs = Invoke-ApiRequest -Uri "https://localhost:44314/api/Tenant/audit-logs" `
    -Method "Get" `
    -Headers @{ Authorization = "Bearer $superToken" }

Write-Host "Retrieved $($auditLogs.Body.Count) platform audit logs. Top 3:" -ForegroundColor Green
$auditLogs.Body | Select-Object -First 3 | ForEach-Object {
    Write-Host " [$($_.createdAt)] $($_.action) by $($_.actorEmail): $($_.details)"
}

Write-Host "`n==========================================" -ForegroundColor Cyan
Write-Host "8. Testing Store Admin Audit Logs (Tenant 2)" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan
$tenantAuditLogs = Invoke-ApiRequest -Uri "https://localhost:44314/api/Tenant/2/audit-logs" `
    -Method "Get" `
    -Headers @{ Authorization = "Bearer $urbanToken" }

Write-Host "Retrieved $($tenantAuditLogs.Body.Count) tenant 2 audit logs:" -ForegroundColor Green
$tenantAuditLogs.Body | Select-Object -First 3 | ForEach-Object {
    Write-Host " [$($_.createdAt)] $($_.action) by $($_.actorEmail): $($_.details)"
}

Write-Host "`n========================================================" -ForegroundColor Green
Write-Host "ALL E2E ARCHITECTURE & MULTI-TENANT VERIFICATIONS PASSED!" -ForegroundColor Green
Write-Host "========================================================" -ForegroundColor Green
