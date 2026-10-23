$ErrorActionPreference = "Stop"
[System.Net.ServicePointManager]::ServerCertificateValidationCallback = {$true}

$baseUrl = "https://localhost:44314"

# 1. Login Visitor
$custLoginBody = @{
    Entity = @{
        email = "visitor@stylethread.com"
        password = "Visitor@123"
    }
} | ConvertTo-Json

$custLoginRes = Invoke-RestMethod -Uri "$baseUrl/api/Auth/login" -Method Post -Body $custLoginBody -ContentType "application/json"
$custToken = $custLoginRes.content

# Get visitor user ID from DB
$connString = "Server=localhost,1433;Database=StyleThreadMultiTenant;User Id=sa;Password=StyleThread_123;TrustServerCertificate=True"
$sqlConn = New-Object System.Data.SqlClient.SqlConnection($connString)
$sqlConn.Open()
$sqlCmd = $sqlConn.CreateCommand()
$sqlCmd.CommandText = "SELECT Id FROM AspNetUsers WHERE Email = 'visitor@stylethread.com'"
$visitorId = [int]$sqlCmd.ExecuteScalar()
Write-Host "Visitor ID in DB: $visitorId" -ForegroundColor Cyan

$custHeaders = @{
    "Authorization" = "Bearer $custToken"
    "X-Tenant-Slug" = "default"
}

# Get a product to order
$productsResp = Invoke-RestMethod -Uri "$baseUrl/api/Products?pageNumber=1&pageSize=5" -Method Get -Headers $custHeaders
$product = $productsResp.content.items[0]
$variant = $product.productVariants[0]
$variantId = $variant.productVariantId
$initialStock = $variant.inventory

Write-Host "Ordering Product #$($product.productId) ('$($product.name)'), Variant #$variantId, Initial Stock: $initialStock" -ForegroundColor Cyan

# 2. Place Order
$orderBody = @{
    customerId = $visitorId
    total = $variant.price
    subtotal = $variant.price
    shippingCost = 0
    tax = 0
    status = "Paid"
    deliveryAddress = "Flat 102, Green Valley Apartments, Bengaluru"
    currency = "INR"
    items = @(
        @{
            productId = $product.productId
            productVariantId = $variantId
            quantity = 1
            price = $variant.price
        }
    )
} | ConvertTo-Json

$orderRes = Invoke-RestMethod -Uri "$baseUrl/api/Orders" -Method Post -Body $orderBody -Headers $custHeaders -ContentType "application/json"
$newOrderId = $orderRes.content.orderId
Write-Host "Order Placed Successfully! Order ID: $newOrderId, Status: $($orderRes.content.status)" -ForegroundColor Green

# Verify Stock Decremented in DB
$sqlCmd.CommandText = "SELECT Inventory FROM ProductVariants WHERE ProductVariantId = $variantId"
$stockAfterOrder = [int]$sqlCmd.ExecuteScalar()
Write-Host "Stock After Order: $stockAfterOrder (Expected: $($initialStock - 1))" -ForegroundColor Green
if ($stockAfterOrder -ne ($initialStock - 1)) {
    throw "Stock did not decrement correctly!"
}

# 3. Cancel Order
$cancelBody = @{
    reason = "Customer cancelled order before dispatch"
} | ConvertTo-Json

$cancelRes = Invoke-RestMethod -Uri "$baseUrl/api/Orders/$newOrderId/cancel" -Method Post -Body $cancelBody -Headers $custHeaders -ContentType "application/json"
Write-Host "Order Cancelled Successfully! Status: $($cancelRes.content.status), Reason: $($cancelRes.content.cancellationReason)" -ForegroundColor Green

# Verify Stock Restored in DB
$stockAfterCancel = [int]$sqlCmd.ExecuteScalar()
Write-Host "Stock After Cancellation: $stockAfterCancel (Expected: $initialStock)" -ForegroundColor Green
if ($stockAfterCancel -ne $initialStock) {
    throw "Stock was not restored correctly!"
}

$sqlConn.Close()
Write-Host "`nAll Order Placement & Cancellation Tests Passed Successfully!" -ForegroundColor Green
