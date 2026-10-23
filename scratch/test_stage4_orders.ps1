$ErrorActionPreference = "Stop"

# Ignore SSL errors for localhost
[System.Net.ServicePointManager]::ServerCertificateValidationCallback = {$true}

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host " Stage 4 Verification: Orders & Address Book" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan

$baseUrl = "https://localhost:44314"

# 1. Customer Login
Write-Host "`n[1] Customer Authentication..." -ForegroundColor Yellow
$loginPayload = @{
    Entity = @{
        email = "visitor@stylethread.com"
        password = "Visitor@123"
    }
} | ConvertTo-Json

$custLogin = Invoke-RestMethod -Uri "$baseUrl/api/Auth/login" -Method Post -Body $loginPayload -ContentType "application/json"
$custToken = $custLogin.content
Write-Host "  Success! Customer Logged In: Token=$($custToken.Substring(0, 15))..." -ForegroundColor Green

$custHeaders = @{
    "Authorization" = "Bearer $custToken"
    "X-Tenant-Slug" = "main"
}

# 2. Customer Address CRUD
Write-Host "`n[2] Testing Customer Address Book CQRS..." -ForegroundColor Yellow

# 2a. Get Addresses
$addressesResp = Invoke-RestMethod -Uri "$baseUrl/api/CustomerAddresses" -Method Get -Headers $custHeaders
Write-Host "  GET /api/CustomerAddresses returned $($addressesResp.content.Count) addresses." -ForegroundColor Green

# 2b. Create Address
$newAddress = @{
    fullName = "Test Stage4 Customer"
    phone = "9876543210"
    pincode = "560001"
    locality = "MG Road"
    addressLine1 = "Flat 401, Style Towers"
    city = "Bengaluru"
    state = "Karnataka"
    locationTypeTag = "HOME"
    isDefault = $false
} | ConvertTo-Json

$createdAddressResp = Invoke-RestMethod -Uri "$baseUrl/api/CustomerAddresses" -Method Post -Headers $custHeaders -Body $newAddress -ContentType "application/json"
$newAddressId = $createdAddressResp.content.customerAddressId
Write-Host "  POST /api/CustomerAddresses created Address ID=$($newAddressId): $($createdAddressResp.message)" -ForegroundColor Green

# 2c. Update Address
$updateAddress = @{
    customerAddressId = $newAddressId
    fullName = "Test Stage4 Customer Updated"
    phone = "9876543210"
    pincode = "560001"
    locality = "MG Road Indiranagar"
    addressLine1 = "Flat 401, Style Towers Phase 2"
    city = "Bengaluru"
    state = "Karnataka"
    locationTypeTag = "WORK"
    isDefault = $true
} | ConvertTo-Json

$updatedAddressResp = Invoke-RestMethod -Uri "$baseUrl/api/CustomerAddresses/$newAddressId" -Method Put -Headers $custHeaders -Body $updateAddress -ContentType "application/json"
Write-Host "  PUT /api/CustomerAddresses/$($newAddressId) updated: $($updatedAddressResp.message)" -ForegroundColor Green

# 2d. Set Default Address
$defaultResp = Invoke-RestMethod -Uri "$baseUrl/api/CustomerAddresses/$newAddressId/default" -Method Put -Headers $custHeaders
Write-Host "  PUT /api/CustomerAddresses/$($newAddressId)/default: $($defaultResp.message)" -ForegroundColor Green

# 2e. Delete Address
$deleteAddressResp = Invoke-RestMethod -Uri "$baseUrl/api/CustomerAddresses/$newAddressId" -Method Delete -Headers $custHeaders
Write-Host "  DELETE /api/CustomerAddresses/$($newAddressId): $($deleteAddressResp.message)" -ForegroundColor Green

# 3. Orders Queries
Write-Host "`n[3] Testing Orders CQRS Queries..." -ForegroundColor Yellow

# 3a. Customer Orders
$custOrders = Invoke-RestMethod -Uri "$baseUrl/api/Orders" -Method Get -Headers $custHeaders
Write-Host "  GET /api/Orders returned $($custOrders.content.Count) customer orders." -ForegroundColor Green
$latestOrderId = $custOrders.content[0].orderId

# 3b. Order Tracking
$trackingResp = Invoke-RestMethod -Uri "$baseUrl/api/Orders/$latestOrderId/tracking" -Method Get -Headers $custHeaders
Write-Host "  GET /api/Orders/$latestOrderId/tracking returned status: $($trackingResp.content.currentStatus) with $($trackingResp.content.milestones.Count) milestones." -ForegroundColor Green

# 4. Seller Orders
Write-Host "`n[4] Testing Seller Orders CQRS Query..." -ForegroundColor Yellow
$sellerLoginPayload = @{
    Entity = @{
        email = "seller@stylethread.com"
        password = "Seller@123"
    }
} | ConvertTo-Json

$sellerLogin = Invoke-RestMethod -Uri "$baseUrl/api/Auth/login" -Method Post -Body $sellerLoginPayload -ContentType "application/json"
$sellerToken = $sellerLogin.content
$sellerHeaders = @{
    "Authorization" = "Bearer $sellerToken"
    "X-Tenant-Slug" = "main"
}

$sellerOrders = Invoke-RestMethod -Uri "$baseUrl/api/Orders/seller" -Method Get -Headers $sellerHeaders
Write-Host "  GET /api/Orders/seller returned $($sellerOrders.content.Count) seller orders." -ForegroundColor Green

$sellerFiltered = Invoke-RestMethod -Uri "$baseUrl/api/Orders/seller?status=all&search=customer" -Method Get -Headers $sellerHeaders
Write-Host "  GET /api/Orders/seller?status=all&search=customer returned $($sellerFiltered.content.Count) filtered orders." -ForegroundColor Green

Write-Host "`n=========================================" -ForegroundColor Green
Write-Host " ALL STAGE 4 VERIFICATION CHECKS PASSED!" -ForegroundColor Green
Write-Host "=========================================" -ForegroundColor Green
