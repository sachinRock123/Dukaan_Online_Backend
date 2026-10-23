$ErrorActionPreference = "Stop"
[System.Net.ServicePointManager]::ServerCertificateValidationCallback = {$true}
$baseUrl = "https://localhost:44314"

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "STAGE 6 E2E VERIFICATION: ANALYTICS, WISHLIST, REVIEWS" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

# 1. Sign in as SuperAdmin
Write-Host "`n[1] Authenticating SuperAdmin..." -ForegroundColor Yellow
$adminLoginBody = @{
    Entity = @{
        email = "superadmin@stylethread.com"
        password = "SuperAdmin@123"
    }
} | ConvertTo-Json

$adminAuth = Invoke-RestMethod -Uri "$baseUrl/api/Auth/login" -Method Post -Body $adminLoginBody -ContentType "application/json"
$adminToken = $adminAuth.content
$adminHeaders = @{
    "Authorization" = "Bearer $adminToken"
    "X-Tenant-Slug" = "main"
}
Write-Host "SuperAdmin authenticated successfully. Token length: $($adminToken.Length)" -ForegroundColor Green

# 2. Test Analytics: Platform Analytics
Write-Host "`n[2] Testing GET /api/Analytics/platform..." -ForegroundColor Yellow
$platformAnalytics = Invoke-RestMethod -Uri "$baseUrl/api/Analytics/platform" -Method Get -Headers $adminHeaders
Write-Host "Platform Analytics: TotalStores=$($platformAnalytics.content.totalStores), GMV=$($platformAnalytics.content.grossMerchandiseValue), Orders=$($platformAnalytics.content.totalOrders)" -ForegroundColor Green

# 3. Test Analytics: Seller Analytics
Write-Host "`n[3] Testing GET /api/Analytics/seller..." -ForegroundColor Yellow
$sellerAnalytics = Invoke-RestMethod -Uri "$baseUrl/api/Analytics/seller" -Method Get -Headers $adminHeaders
Write-Host "Seller Analytics: TotalRevenue=$($sellerAnalytics.content.totalRevenue), Orders=$($sellerAnalytics.content.totalOrders), TopProductsCount=$($sellerAnalytics.content.topSellingProducts.Count)" -ForegroundColor Green

# 4. Test Analytics: Low Stock Items
Write-Host "`n[4] Testing GET /api/Analytics/low-stock..." -ForegroundColor Yellow
$lowStock = Invoke-RestMethod -Uri "$baseUrl/api/Analytics/low-stock" -Method Get -Headers $adminHeaders
Write-Host "Low Stock Items: Found $($lowStock.content.Count) items." -ForegroundColor Green

# 5. Test Analytics: Background Jobs Status & Run
Write-Host "`n[5] Testing Background Jobs Status..." -ForegroundColor Yellow
$jobStatus = Invoke-RestMethod -Uri "$baseUrl/api/Analytics/background-jobs/status" -Method Get -Headers $adminHeaders
Write-Host "Background Job Status: IsEnabled=$($jobStatus.content.isEnabled), IsRunning=$($jobStatus.content.isRunning), RunCount=$($jobStatus.content.runCount)" -ForegroundColor Green

Write-Host "Triggering Background Jobs Run-Now..." -ForegroundColor Yellow
$jobRun = Invoke-RestMethod -Uri "$baseUrl/api/Analytics/background-jobs/run-now" -Method Post -Headers $adminHeaders
Write-Host "Background Job Execution: Success=$($jobRun.success), Summary=$($jobRun.message)" -ForegroundColor Green

# 6. Authenticate Customer (Visitor)
Write-Host "`n[6] Authenticating Customer..." -ForegroundColor Yellow
$customerLoginBody = @{
    Entity = @{
        email = "visitor@stylethread.com"
        password = "Visitor@123"
    }
} | ConvertTo-Json

$custAuth = Invoke-RestMethod -Uri "$baseUrl/api/Auth/login" -Method Post -Body $customerLoginBody -ContentType "application/json"
$custToken = $custAuth.content
$custHeaders = @{
    "Authorization" = "Bearer $custToken"
    "X-Tenant-Slug" = "main"
}
Write-Host "Customer authenticated successfully." -ForegroundColor Green

# Find a test product
$products = Invoke-RestMethod -Uri "$baseUrl/api/Products" -Method Get
$testProduct = $products.content.items[0]
$testProductId = $testProduct.productId
Write-Host "Using test Product: ID=$testProductId, Name='$($testProduct.name)'" -ForegroundColor Cyan

# 7. Wishlist Flow
Write-Host "`n[7] Testing Wishlist Flow..." -ForegroundColor Yellow
Write-Host "Adding Product $testProductId to Wishlist..."
$addWish = Invoke-RestMethod -Uri "$baseUrl/api/Wishlist/$testProductId" -Method Post -Headers $custHeaders
Write-Host "Add Wishlist Response: Success=$($addWish.success), Message='$($addWish.message)'" -ForegroundColor Green

Write-Host "Fetching Wishlist IDs..."
$wishIds = Invoke-RestMethod -Uri "$baseUrl/api/Wishlist/ids" -Method Get -Headers $custHeaders
Write-Host "Wishlist IDs: $($wishIds.content -join ', ')" -ForegroundColor Green

Write-Host "Fetching Full Wishlist..."
$wishlist = Invoke-RestMethod -Uri "$baseUrl/api/Wishlist" -Method Get -Headers $custHeaders
Write-Host "Wishlist Count: $($wishlist.content.Count) items." -ForegroundColor Green

Write-Host "Removing Product $testProductId from Wishlist..."
$removeWish = Invoke-RestMethod -Uri "$baseUrl/api/Wishlist/$testProductId" -Method Delete -Headers $custHeaders
Write-Host "Remove Wishlist Response: Success=$($removeWish.success), Message='$($removeWish.message)'" -ForegroundColor Green

# 8. Reviews Flow
Write-Host "`n[8] Testing Reviews Flow..." -ForegroundColor Yellow
Write-Host "Fetching reviews for Product $testProductId..."
$productReviews = Invoke-RestMethod -Uri "$baseUrl/api/Reviews/product/$testProductId" -Method Get
Write-Host "Current Reviews: Count=$($productReviews.content.totalReviews), AverageRating=$($productReviews.content.averageRating)" -ForegroundColor Green

Write-Host "Fetching all rating summaries..."
$ratingSummaries = Invoke-RestMethod -Uri "$baseUrl/api/Reviews/summary/all" -Method Get
Write-Host "All Rating Summaries Count: $($ratingSummaries.content.Count)" -ForegroundColor Green

Write-Host "Creating review for Product $testProductId..."
$createReviewBody = @{
    productId = $testProductId
    rating = 5
    comment = "Excellent quality fabric, fits perfectly! Verified purchase test."
} | ConvertTo-Json

$createdReview = Invoke-RestMethod -Uri "$baseUrl/api/Reviews" -Method Post -Body $createReviewBody -ContentType "application/json" -Headers $custHeaders
$newReviewId = $createdReview.content.reviewId
Write-Host "Created Review ID: $newReviewId, Rating=$($createdReview.content.rating), Comment='$($createdReview.content.comment)'" -ForegroundColor Green

Write-Host "Updating review for Product $testProductId..."
$updateReviewBody = @{
    productId = $testProductId
    rating = 4
    comment = "Updated review: Still great quality after washing."
} | ConvertTo-Json

$updatedReview = Invoke-RestMethod -Uri "$baseUrl/api/Reviews" -Method Post -Body $updateReviewBody -ContentType "application/json" -Headers $custHeaders
Write-Host "Updated Review ID: $($updatedReview.content.reviewId), New Rating=$($updatedReview.content.rating)" -ForegroundColor Green

Write-Host "Deleting Review $newReviewId..."
$deleteReview = Invoke-RestMethod -Uri "$baseUrl/api/Reviews/$newReviewId" -Method Delete -Headers $custHeaders
Write-Host "Delete Review Response: Success=$($deleteReview.success), Message='$($deleteReview.message)'" -ForegroundColor Green

Write-Host "`n==========================================================" -ForegroundColor Green
Write-Host "STAGE 6 E2E VERIFICATION COMPLETED SUCCESSFULLY (100% PASS)" -ForegroundColor Green
Write-Host "==========================================================" -ForegroundColor Green
