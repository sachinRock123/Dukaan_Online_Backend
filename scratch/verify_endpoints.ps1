[System.Net.ServicePointManager]::ServerCertificateValidationCallback = {$true}
[System.Net.ServicePointManager]::SecurityProtocol = [System.Net.SecurityProtocolType]::Tls12

$baseUrl = "https://localhost:44314"
Write-Host "=== 1. Super Admin Login ==="
$body = '{"email":"superadmin@platform.com","password":"Admin@123"}'
$res = Invoke-RestMethod -Uri "$baseUrl/api/admin/auth/super-admin-login" -Method Post -Body $body -ContentType "application/json"
$token = $res.content.token
Write-Host "Token obtained: $($token.Substring(0, 20))..."

Write-Host "`n=== 2. GET /api/Tenant/requests ==="
$headers = @{ "Authorization" = "Bearer $token" }
$reqs = Invoke-RestMethod -Uri "$baseUrl/api/Tenant/requests" -Method Get -Headers $headers
Write-Host "Total Store Requests returned: $($reqs.content.Count)"

Write-Host "`n=== 3. GET /api/Tenant/eligible-admins ==="
$admins = Invoke-RestMethod -Uri "$baseUrl/api/Tenant/eligible-admins" -Method Get -Headers $headers
Write-Host "Total Eligible Admins returned: $($admins.content.Count)"

Write-Host "`n=== 4. Store Admin Login (without target slug) ==="
$saBody = '{"email":"admin@urbanthreads.com","password":"Admin@123"}'
$saRes = Invoke-RestMethod -Uri "$baseUrl/api/admin/auth/store-admin-login" -Method Post -Body $saBody -ContentType "application/json"
$saToken = $saRes.content.token
Write-Host "Store Admin Token obtained: $($saToken.Substring(0, 20))..."
Write-Host "Resolved Active Store Slug: $($saRes.content.activeStoreSlug)"

Write-Host "`n=== 5. Store Admin Seller Orders (/api/Orders/seller) ==="
$saHeaders = @{ "Authorization" = "Bearer $saToken" }
$orders = Invoke-RestMethod -Uri "$baseUrl/api/Orders/seller" -Method Get -Headers $saHeaders
Write-Host "Seller Orders returned: $($orders.content.Count)"

Write-Host "`n=== 6. Store Admin Seller Products (/api/Products/GetAllAddProduct) ==="
$prods = Invoke-RestMethod -Uri "$baseUrl/api/Products/GetAllAddProduct" -Method Get -Headers $saHeaders
Write-Host "Seller Products returned: $($prods.content.Count)"
