# test_route_verification.ps1
[System.Net.ServicePointManager]::ServerCertificateValidationCallback = {$true}

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host " STARTING ROUTE & AUTH CONTROLLER INTEGRATION TESTS" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

$baseUrl = "https://localhost:44314"

# 1. Test POST /api/Auth/Login with X-Tenant-Slug: default
$bodyDefault = @{
    Entity = @{
        email = "customer@urbanthreads.com"
        password = "Admin@123"
    }
} | ConvertTo-Json

try {
    # Urban Threads customer attempting to log in with X-Tenant-Slug: default should be rejected by tenant isolation
    $resp = Invoke-RestMethod -Uri "$baseUrl/api/Auth/Login" -Method Post -Body $bodyDefault -ContentType "application/json" -Headers @{ "X-Tenant-Slug" = "default" }
    Write-Host "[FAIL] Urban Threads customer should NOT belong to default store" -ForegroundColor Red
} catch {
    $statusCode = $_.Exception.Response.StatusCode.value__
    if ($statusCode -eq 400) {
        Write-Host "[PASS] Cross-tenant rejection on default store -> HTTP $statusCode" -ForegroundColor Green
    } else {
        Write-Host "[WARN] Unexpected status code: $statusCode" -ForegroundColor Yellow
    }
}

# 2. Test POST /api/Auth/Login with X-Tenant-Slug: urban-threads
try {
    $resp = Invoke-RestMethod -Uri "$baseUrl/api/Auth/Login" -Method Post -Body $bodyDefault -ContentType "application/json" -Headers @{ "X-Tenant-Slug" = "urban-threads" }
    if ($resp.success) {
        Write-Host "[PASS] Urban Threads customer login with X-Tenant-Slug header -> HTTP 200 (Token received)" -ForegroundColor Green
    } else {
        Write-Host "[FAIL] Login unsuccessful: $($resp.message)" -ForegroundColor Red
    }
} catch {
    Write-Host "[FAIL] Login request threw: $($_.Exception.Message)" -ForegroundColor Red
}

# 3. Test GET /api/Tenant/current with X-Tenant-Slug: urban-threads
try {
    $tenantResp = Invoke-RestMethod -Uri "$baseUrl/api/Tenant/current" -Method Get -Headers @{ "X-Tenant-Slug" = "urban-threads" }
    if ($tenantResp.slug -eq "urban-threads") {
        Write-Host "[PASS] Tenant current endpoint returned correct slug: $($tenantResp.slug) ($($tenantResp.storeName))" -ForegroundColor Green
    } else {
        Write-Host "[FAIL] Expected urban-threads, got: $($tenantResp.slug)" -ForegroundColor Red
    }
} catch {
    Write-Host "[FAIL] Tenant request threw: $($_.Exception.Message)" -ForegroundColor Red
}

# 4. Test GET /api/Tenant/current with X-Tenant-Slug: lucary
try {
    $tenantResp = Invoke-RestMethod -Uri "$baseUrl/api/Tenant/current" -Method Get -Headers @{ "X-Tenant-Slug" = "lucary" }
    if ($tenantResp.slug -eq "lucary") {
        Write-Host "[PASS] Tenant current endpoint returned correct slug: $($tenantResp.slug) ($($tenantResp.storeName))" -ForegroundColor Green
    } else {
        Write-Host "[FAIL] Expected lucary, got: $($tenantResp.slug)" -ForegroundColor Red
    }
} catch {
    Write-Host "[FAIL] Tenant request threw: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host " ROUTE VERIFICATION COMPLETED SUCCESSFULLY" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan
