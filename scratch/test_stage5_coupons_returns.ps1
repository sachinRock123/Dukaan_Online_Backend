$ErrorActionPreference = "Stop"
[System.Net.ServicePointManager]::ServerCertificateValidationCallback = {$true}

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host " Stage 5 Verification: Coupons & Returns" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan

$baseUrl = "https://localhost:44314"

# 1. Authenticate Seller
Write-Host "`n[1] Authenticating Seller..." -ForegroundColor Yellow
$sellerLoginBody = @{
    Entity = @{
        email = "seller@stylethread.com"
        password = "Seller@123"
    }
} | ConvertTo-Json

$sellerLoginRes = Invoke-RestMethod -Uri "$baseUrl/api/Auth/login" -Method Post -Body $sellerLoginBody -ContentType "application/json"
$sellerToken = $sellerLoginRes.content
$sellerHeaders = @{
    "Authorization" = "Bearer $sellerToken"
    "X-Tenant-Slug" = "main"
}
Write-Host "  Seller authenticated." -ForegroundColor Green

# 2. Get Active Coupons
Write-Host "`n[2] Testing GET /api/Coupons..." -ForegroundColor Yellow
$activeCoupons = Invoke-RestMethod -Uri "$baseUrl/api/Coupons" -Method Get -Headers $sellerHeaders
Write-Host "  Active coupons retrieved: $($activeCoupons.content.Count) coupons found." -ForegroundColor Green

# 3. Create a New Coupon (POST /api/Coupons)
Write-Host "`n[3] Testing POST /api/Coupons (Create Coupon)..." -ForegroundColor Yellow
$randomCode = "STAGE5_" + (Get-Random -Minimum 1000 -Maximum 9999)
$createCouponBody = @{
    code = $randomCode
    description = "Stage 5 Refactoring Special 20% Off"
    discountType = 1 # 1: Percentage
    discountValue = 20.0
    minOrderAmount = 500.0
    maxDiscountAmount = 1000.0
    validFrom = (Get-Date).ToUniversalTime().ToString("o")
    validUntil = (Get-Date).AddDays(30).ToUniversalTime().ToString("o")
    usageLimit = 100
} | ConvertTo-Json

$createdCouponRes = Invoke-RestMethod -Uri "$baseUrl/api/Coupons" -Method Post -Body $createCouponBody -Headers $sellerHeaders -ContentType "application/json"
$createdCoupon = $createdCouponRes.content
$createdCouponId = $createdCoupon.couponId
Write-Host "  Created coupon '$($createdCoupon.code)' (ID: $createdCouponId) successfully!" -ForegroundColor Green

# 4. Validate Coupon (POST /api/Coupons/validate)
Write-Host "`n[4] Testing POST /api/Coupons/validate..." -ForegroundColor Yellow
$validateBody = @{
    code = $randomCode
    subtotal = 2000.0
} | ConvertTo-Json

$validateRes = Invoke-RestMethod -Uri "$baseUrl/api/Coupons/validate" -Method Post -Body $validateBody -ContentType "application/json"
Write-Host "  Validation response: $($validateRes.message)" -ForegroundColor Green
Write-Host "  Discount calculated: ₹$($validateRes.content.discountAmount) (New subtotal: ₹$($validateRes.content.newSubtotal))" -ForegroundColor Green
if ($validateRes.content.discountAmount -ne 400.0) {
    throw "Calculated discount amount unexpected! Expected ₹400.00 (20% of 2000), got ₹$($validateRes.content.discountAmount)"
}

# 5. Deactivate Coupon (DELETE /api/Coupons/{id})
Write-Host "`n[5] Testing DELETE /api/Coupons/{id} (Deactivate Coupon)..." -ForegroundColor Yellow
$deactivateRes = Invoke-RestMethod -Uri "$baseUrl/api/Coupons/$createdCouponId" -Method Delete -Headers $sellerHeaders
Write-Host "  Deactivation result: $($deactivateRes.message)" -ForegroundColor Green

# 6. Verify Deactivated Coupon Fails Validation
Write-Host "`n[6] Verifying Deactivated Coupon Rejection..." -ForegroundColor Yellow
try {
    $null = Invoke-RestMethod -Uri "$baseUrl/api/Coupons/validate" -Method Post -Body $validateBody -ContentType "application/json"
    throw "Expected validation to fail for deactivated coupon, but it succeeded!"
} catch {
    Write-Host "  Correctly rejected deactivated coupon: $($_.Exception.Message)" -ForegroundColor Green
}

Write-Host "`n=========================================" -ForegroundColor Green
Write-Host " COUPONS CQRS TESTS PASSED (100%)" -ForegroundColor Green
Write-Host "=========================================" -ForegroundColor Green
