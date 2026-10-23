$baseUrl = "https://localhost:44314"
[System.Net.ServicePointManager]::ServerCertificateValidationCallback = {$true}
[System.Net.ServicePointManager]::SecurityProtocol = [System.Net.SecurityProtocolType]::Tls12

function Invoke-ApiTest {
    param(
        [string]$Name,
        [string]$Uri,
        [string]$Method,
        [hashtable]$Body = $null,
        [string]$Token = $null,
        [int]$ExpectedStatus = 200
    )

    $headers = @{
        "Content-Type" = "application/json"
    }
    if ($Token) {
        $headers["Authorization"] = "Bearer $Token"
    }

    $jsonBody = if ($Body) { $Body | ConvertTo-Json -Depth 5 } else { $null }

    try {
        $params = @{
            Uri = $Uri
            Method = $Method
            Headers = $headers
            ErrorAction = "Stop"
        }
        if ($jsonBody) { $params["Body"] = $jsonBody }

        $response = Invoke-RestMethod @params
        $statusCode = 200
        if ($statusCode -eq $ExpectedStatus) {
            Write-Host "[PASS] $Name -> HTTP $statusCode" -ForegroundColor Green
            return $response
        } else {
            Write-Host "[FAIL] $Name -> Expected HTTP $ExpectedStatus, got $statusCode" -ForegroundColor Red
            return $null
        }
    } catch {
        $resp = $_.Exception.Response
        if ($resp) {
            $actualStatus = [int]$resp.StatusCode
            if ($actualStatus -eq $ExpectedStatus) {
                Write-Host "[PASS] $Name -> Correctly returned HTTP $actualStatus" -ForegroundColor Green
                try {
                    $stream = $resp.GetResponseStream()
                    $reader = New-Object System.IO.StreamReader($stream)
                    $errText = $reader.ReadToEnd()
                    return ($errText | ConvertFrom-Json)
                } catch {
                    return $null
                }
            } else {
                Write-Host "[FAIL] $Name -> Expected HTTP $ExpectedStatus, got $actualStatus" -ForegroundColor Red
                return $null
            }
        } else {
            Write-Host "[ERROR] $Name -> $($_.Exception.Message)" -ForegroundColor Red
            return $null
        }
    }
}

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host " STARTING DEDICATED ADMIN & STORE AUTHENTICATION TESTS" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

# 1. Super Admin Portal Login
Write-Host "`n--- 1. SUPER ADMIN PORTAL TESTS (/api/admin/auth/super-admin-login) ---" -ForegroundColor Yellow

$superAdminRes = Invoke-ApiTest -Name "Super Admin Login (Valid)" `
    -Uri "$baseUrl/api/admin/auth/super-admin-login" `
    -Method "Post" `
    -Body @{ email = "superadmin@platform.com"; password = "Admin@123" } `
    -ExpectedStatus 200

if ($superAdminRes -and $superAdminRes.content) {
    Write-Host "   Super Admin: $($superAdminRes.content.email) | Role: $($superAdminRes.content.roles -join ', ') | Total Stores: $($superAdminRes.content.totalManagedStores)" -ForegroundColor Gray
}

# 2. Reject Store Admin from Super Admin Portal
$storeAdminReject = Invoke-ApiTest -Name "Store Admin Rejected from Super Admin Portal" `
    -Uri "$baseUrl/api/admin/auth/super-admin-login" `
    -Method "Post" `
    -Body @{ email = "admin@urbanthreads.com"; password = "Admin@123" } `
    -ExpectedStatus 403

# 3. Reject Customer from Super Admin Portal
$customerRejectSuper = Invoke-ApiTest -Name "Customer Rejected from Super Admin Portal" `
    -Uri "$baseUrl/api/admin/auth/super-admin-login" `
    -Method "Post" `
    -Body @{ email = "customer@urbanthreads.com"; password = "Admin@123" } `
    -ExpectedStatus 403

# 4. Store Admin Portal Login
Write-Host "`n--- 2. STORE ADMIN PORTAL TESTS (/api/admin/auth/store-admin-login) ---" -ForegroundColor Yellow

$storeAdminRes = Invoke-ApiTest -Name "Urban Threads Store Admin Login (Valid)" `
    -Uri "$baseUrl/api/admin/auth/store-admin-login" `
    -Method "Post" `
    -Body @{ email = "admin@urbanthreads.com"; password = "Admin@123" } `
    -ExpectedStatus 200

if ($storeAdminRes -and $storeAdminRes.content) {
    Write-Host "   Active Store: $($storeAdminRes.content.activeStoreName) ($($storeAdminRes.content.activeStoreSlug)) | Role: $($storeAdminRes.content.tenantRole)" -ForegroundColor Gray
}

# 5. Store Admin targeting specific assigned store
$styleAdminRes = Invoke-ApiTest -Name "StyleThread Store Admin with Target Store Slug" `
    -Uri "$baseUrl/api/admin/auth/store-admin-login" `
    -Method "Post" `
    -Body @{ email = "admin@stylethread.com"; password = "Admin@123"; storeSlug = "default" } `
    -ExpectedStatus 200

# 6. Store Admin targeting unassigned store
$unassignedReject = Invoke-ApiTest -Name "Store Admin Rejected from Unassigned Store" `
    -Uri "$baseUrl/api/admin/auth/store-admin-login" `
    -Method "Post" `
    -Body @{ email = "admin@urbanthreads.com"; password = "Admin@123"; storeSlug = "default" } `
    -ExpectedStatus 403

# 7. Customer Rejected from Store Admin Portal
$customerRejectStoreAdmin = Invoke-ApiTest -Name "Customer Rejected from Store Admin Portal" `
    -Uri "$baseUrl/api/admin/auth/store-admin-login" `
    -Method "Post" `
    -Body @{ email = "customer@urbanthreads.com"; password = "Admin@123" } `
    -ExpectedStatus 403

# 8. Store Customer Portal Logins
Write-Host "`n--- 3. STORE CUSTOMER PORTAL TESTS (/api/store/{slug}/auth/login) ---" -ForegroundColor Yellow

$urbanCustRes = Invoke-ApiTest -Name "Urban Threads Customer Login" `
    -Uri "$baseUrl/api/store/urban-threads/auth/login" `
    -Method "Post" `
    -Body @{ email = "customer@urbanthreads.com"; password = "Admin@123" } `
    -ExpectedStatus 200

if ($urbanCustRes -and $urbanCustRes.content) {
    Write-Host "   Customer: $($urbanCustRes.content.email) | Store: $($urbanCustRes.content.storeName) | Role: $($urbanCustRes.content.tenantRole)" -ForegroundColor Gray
}

$luxumCustRes = Invoke-ApiTest -Name "Luxum Burg Interior Customer Login" `
    -Uri "$baseUrl/api/store/lucary/auth/login" `
    -Method "Post" `
    -Body @{ email = "customer@luxumburg.com"; password = "Admin@123" } `
    -ExpectedStatus 200

if ($luxumCustRes -and $luxumCustRes.content) {
    Write-Host "   Customer: $($luxumCustRes.content.email) | Store: $($luxumCustRes.content.storeName) | Role: $($luxumCustRes.content.tenantRole)" -ForegroundColor Gray
}

# 9. Cross-Tenant Customer Login Rejection
$crossCustReject = Invoke-ApiTest -Name "Urban Customer Cross-Tenant Login to Luxum Burg (Rejected)" `
    -Uri "$baseUrl/api/store/lucary/auth/login" `
    -Method "Post" `
    -Body @{ email = "customer@urbanthreads.com"; password = "Admin@123" } `
    -ExpectedStatus 400

Write-Host "`n==========================================================" -ForegroundColor Cyan
Write-Host " AUTHENTICATION TESTS FINISHED" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan
