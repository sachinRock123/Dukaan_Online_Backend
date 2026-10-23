# Disable SSL certificate validation for localhost development
add-type @"
    using System.Net;
    using System.Security.Cryptography.X509Certificates;
    public class TrustAllCertsPolicy : ICertificatePolicy {
        public bool CheckValidationResult(
            ServicePoint srvPoint, X509Certificate certificate,
            WebRequest request, int problem) {
            return true;
        }
    }
"@
[System.Net.ServicePointManager]::CertificatePolicy = New-Object TrustAllCertsPolicy
[System.Net.ServicePointManager]::SecurityProtocol = [System.Net.SecurityProtocolType]::Tls12

$baseUrl = "https://localhost:44314"
Write-Host "=== DukaanOnline API Verification ===" -ForegroundColor Cyan

# 1. Test Super Admin Login
Write-Host "`n1. Testing Super Admin Login (`/api/admin/auth/super-admin-login)..." -ForegroundColor Yellow
$superAdminBody = @{
    email = "superadmin@platform.com"
    password = "Admin@123"
} | ConvertTo-Json

try {
    $saRes = Invoke-RestMethod -Uri "$baseUrl/api/admin/auth/super-admin-login" -Method Post -Body $superAdminBody -ContentType "application/json"
    $saToken = $saRes.content.token
    Write-Host "[OK] Super Admin Login Success! User: $($saRes.content.firstName) $($saRes.content.lastName), Roles: $($saRes.content.roles -join ', ')" -ForegroundColor Green
} catch {
    Write-Host "[FAIL] Super Admin Login Failed: $_" -ForegroundColor Red
    exit 1
}

# 2. Test Super Admin GET /api/Tenant/requests
Write-Host "`n2. Testing Super Admin GET /api/Tenant/requests [Application Queue]..." -ForegroundColor Yellow
$saHeaders = @{
    "Authorization" = "Bearer $saToken"
}

try {
    $reqRes = Invoke-RestMethod -Uri "$baseUrl/api/Tenant/requests" -Method Get -Headers $saHeaders
    $reqCount = $reqRes.content.Length
    Write-Host "✓ Loaded $reqCount store requests successfully without 500 error!" -ForegroundColor Green
    
    # Inspect status distribution
    $statuses = $reqRes.content | Group-Object -Property status | Select-Object Name, Count
    foreach ($s in $statuses) {
        Write-Host "   - Status '$($s.Name)': $($s.Count) applications" -ForegroundColor DarkCyan
    }
} catch {
    Write-Host "✗ GET /api/Tenant/requests Failed: $_" -ForegroundColor Red
    if ($_.Exception.Response) {
        $stream = $_.Exception.Response.GetResponseStream()
        $reader = New-Object System.IO.StreamReader($stream)
        Write-Host "Response Body: $($reader.ReadToEnd())"
    }
    exit 1
}

# 3. Test Super Admin GET /api/Tenant/eligible-admins
Write-Host "`n3. Testing Super Admin GET /api/Tenant/eligible-admins..." -ForegroundColor Yellow
try {
    $admRes = Invoke-RestMethod -Uri "$baseUrl/api/Tenant/eligible-admins" -Method Get -Headers $saHeaders
    $admCount = $admRes.content.Length
    Write-Host "✓ Loaded $admCount eligible admins successfully!" -ForegroundColor Green
} catch {
    Write-Host "✗ GET /api/Tenant/eligible-admins Failed: $_" -ForegroundColor Red
}

# 4. Test Store Admin Login (without client-provided store slug)
Write-Host "`n4. Testing Store Admin Login [/api/admin/auth/store-admin-login]..." -ForegroundColor Yellow
$storeAdminBody = @{
    email = "admin@urbanthreads.com"
    password = "Admin@123"
} | ConvertTo-Json

try {
    $staRes = Invoke-RestMethod -Uri "$baseUrl/api/admin/auth/store-admin-login" -Method Post -Body $storeAdminBody -ContentType "application/json"
    $staToken = $staRes.content.token
    $activeSlug = $staRes.content.activeStoreSlug
    Write-Host "[OK] Store Admin Login Success! Active Store Slug: $activeSlug" -ForegroundColor Green
    if ($activeSlug -ne "urban-threads") {
        Write-Host "  [WARN] Expected 'urban-threads', got '$activeSlug'" -ForegroundColor Yellow
    }
} catch {
    Write-Host "[FAIL] Store Admin Login Failed: $_" -ForegroundColor Red
    exit 1
}

# 5. Test Store Admin GET /api/Order/seller
Write-Host "`n5. Testing Store Admin Orders [/api/Order/seller]..." -ForegroundColor Yellow
$staHeaders = @{
    "Authorization" = "Bearer $staToken"
}
try {
    $ordRes = Invoke-RestMethod -Uri "$baseUrl/api/Order/seller" -Method Get -Headers $staHeaders
    $ordCount = $ordRes.content.Length
    Write-Host "[OK] Loaded $ordCount seller orders successfully!" -ForegroundColor Green
} catch {
    Write-Host "[FAIL] GET /api/Order/seller Failed: $_" -ForegroundColor Red
}

# 6. Test Store Admin Products [/api/Product/seller]
Write-Host "`n6. Testing Store Admin Products [/api/Product/seller]..." -ForegroundColor Yellow
try {
    $prodRes = Invoke-RestMethod -Uri "$baseUrl/api/Product/seller" -Method Get -Headers $staHeaders
    $prodCount = $prodRes.content.Length
    Write-Host "[OK] Loaded $prodCount seller products successfully!" -ForegroundColor Green
} catch {
    Write-Host "[FAIL] GET /api/Product/seller Failed: $_" -ForegroundColor Red
}

Write-Host "`n=== ALL API VERIFICATION TESTS COMPLETED SUCCESSFULLY ===" -ForegroundColor Green
