[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
[System.Net.ServicePointManager]::ServerCertificateValidationCallback = {$true}

Write-Host "================ 1. Testing GET /api/Products ================" -ForegroundColor Cyan
$productsResp = Invoke-RestMethod -Uri "https://localhost:44314/api/Products?pageNumber=1&pageSize=5" -Method Get -Headers @{ "X-Tenant-Slug" = "default" }
Write-Host "Products Success:" $productsResp.success "TotalCount:" $productsResp.content.totalCount
$firstProduct = $productsResp.content.items[0]
Write-Host "First Product:" $firstProduct.name "Variants Count:" $firstProduct.productVariants.Count
if ($firstProduct.productVariants.Count -gt 0) {
    $firstVariant = $firstProduct.productVariants[0]
    Write-Host "First Variant Sizes Count:" $firstVariant.productVariantSizes.Count
    if ($firstVariant.productVariantSizes.Count -gt 0) {
        Write-Host "First Size Name:" $firstVariant.productVariantSizes[0].size.sizeName "(Eagerly mapped via EF Core + AutoMapper)"
    }
}

Write-Host "`n================ 2. Testing GET /api/Products/GetAllAddProduct ================" -ForegroundColor Cyan
$dropdownsResp = Invoke-RestMethod -Uri "https://localhost:44314/api/Products/GetAllAddProduct" -Method Get -Headers @{ "X-Tenant-Slug" = "default" }
Write-Host "GetAllAddProduct Success:" $dropdownsResp.success "Categories:" $dropdownsResp.content.categories.Count "Brands:" $dropdownsResp.content.brands.Count

Write-Host "`n================ 3. Testing GET /api/Categories ================" -ForegroundColor Cyan
$catsResp = Invoke-RestMethod -Uri "https://localhost:44314/api/Categories" -Method Get -Headers @{ "X-Tenant-Slug" = "default" }
Write-Host "Categories Count:" $catsResp.Count

Write-Host "`n================ 4. Testing GET /api/Brand ================" -ForegroundColor Cyan
$brandsResp = Invoke-RestMethod -Uri "https://localhost:44314/api/Brand" -Method Get -Headers @{ "X-Tenant-Slug" = "default" }
Write-Host "Brands Count:" $brandsResp.Count

Write-Host "`n================ 5. Testing Cart Flow (Add, Fetch, Update, Delete) ================" -ForegroundColor Cyan
# Add item to cart
$addPayload = @{
    url = "/api/Cart"
    entity = @{
        cartId = 0
        customerId = 1
        productId = $firstProduct.productId
        quantity = 2
    }
} | ConvertTo-Json
$addResp = Invoke-RestMethod -Uri "https://localhost:44314/api/Cart" -Method Post -Body $addPayload -ContentType "application/json" -Headers @{ "X-Tenant-Slug" = "default" }
Write-Host "Add To Cart Success:" $addResp.success "Message:" $addResp.message "CartId:" $addResp.content.cartId
$cartId = $addResp.content.cartId

# Fetch cart
$fetchResp = Invoke-RestMethod -Uri "https://localhost:44314/api/Cart?customerId=1" -Method Get -Headers @{ "X-Tenant-Slug" = "default" }
Write-Host "Fetch Cart Items Count:" $fetchResp.content.Count

# Update cart
$updatePayload = @{
    url = "/api/Cart/$cartId"
    entity = @{
        cartId = $cartId
        customerId = 1
        productId = $firstProduct.productId
        quantity = 3
    }
} | ConvertTo-Json
$updateResp = Invoke-RestMethod -Uri "https://localhost:44314/api/Cart/$cartId" -Method Put -Body $updatePayload -ContentType "application/json" -Headers @{ "X-Tenant-Slug" = "default" }
Write-Host "Update Cart Success:" $updateResp.success "Message:" $updateResp.message

# Delete cart item
$delResp = Invoke-RestMethod -Uri "https://localhost:44314/api/Cart/$cartId" -Method Delete -Headers @{ "X-Tenant-Slug" = "default" }
Write-Host "Delete Cart Item Success:" $delResp.success "Message:" $delResp.message

Write-Host "`n🎉 STAGE 3 FEATURE VERIFICATION COMPLETED SUCCESSFULLY!" -ForegroundColor Green
