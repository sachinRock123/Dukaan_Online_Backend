$ErrorActionPreference = "Stop"
[System.Net.ServicePointManager]::ServerCertificateValidationCallback = {$true}

$baseUrl = "https://localhost:44314"

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "  PRODUCTION BUG FIX VERIFICATION: INVENTORY & PAYMENT    " -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

# 1. Login Customer (visitor)
$loginBody = @{
    Entity = @{
        email = "visitor@stylethread.com"
        password = "Visitor@123"
    }
} | ConvertTo-Json

$loginRes = Invoke-RestMethod -Uri "$baseUrl/api/Auth/login" -Method Post -Body $loginBody -ContentType "application/json"
$token = $loginRes.content

$connString = "Server=localhost,1433;Database=StyleThreadMultiTenant;User Id=sa;Password=StyleThread_123;TrustServerCertificate=True"
$sqlConn = New-Object System.Data.SqlClient.SqlConnection($connString)
$sqlConn.Open()

$sqlCmd = $sqlConn.CreateCommand()
$sqlCmd.CommandText = "SELECT Id FROM AspNetUsers WHERE Email = 'visitor@stylethread.com'"
$visitorId = [int]$sqlCmd.ExecuteScalar()

$sqlCmd.CommandText = "SELECT Inventory FROM ProductVariants WHERE ProductVariantId = 4 AND ProductId = 4"
$p4Stock = [int]$sqlCmd.ExecuteScalar()

Write-Host "Logged in as Visitor (ID: $visitorId). Product #4 Variant #4 Stock in DB: $p4Stock" -ForegroundColor Green

$headers = @{
    "Authorization" = "Bearer $token"
    "X-Tenant-Slug" = "default"
}

# Clean existing cart for clean test run
$sqlCmd.CommandText = "DELETE FROM Cart WHERE CustomerId = $visitorId"
$sqlCmd.ExecuteNonQuery() | Out-Null

# ------------------------------------------------------------
# TEST 1: Attempt to add out-of-stock Product #4 to Cart
# ------------------------------------------------------------
Write-Host "`n[TEST 1] Testing AddToCart with 0-inventory Product #4..." -ForegroundColor Yellow
$addToCartFailed = $false
try {
    $cartBody = @{
        customerId = $visitorId
        productId = 4
        quantity = 1
    } | ConvertTo-Json

    $addCartRes = Invoke-RestMethod -Uri "$baseUrl/api/Cart" -Method Post -Body $cartBody -Headers $headers -ContentType "application/json"
    if ($addCartRes.success -eq $false) {
        $addToCartFailed = $true
        Write-Host "  [PASS] Add to cart returned success=false: '$($addCartRes.message)'" -ForegroundColor Green
    } else {
        Write-Host "  [FAIL] Out-of-stock product was added to cart!" -ForegroundColor Red
        exit 1
    }
} catch {
    $statusCode = $_.Exception.Response.StatusCode.value__
    $respStream = $_.Exception.Response.GetResponseStream()
    $reader = New-Object System.IO.StreamReader($respStream)
    $errorJson = $reader.ReadToEnd()
    Write-Host "  [PASS] Backend rejected with HTTP $($statusCode): $errorJson" -ForegroundColor Green
    $addToCartFailed = $true
}

if (-not $addToCartFailed) {
    Write-Host "  [FAIL] Out of stock item was not rejected." -ForegroundColor Red
    exit 1
}

# Verify cart in DB is still 0
$sqlCmd.CommandText = "SELECT COUNT(*) FROM Cart WHERE CustomerId = $visitorId AND ProductId = 4"
$p4InCart = [int]$sqlCmd.ExecuteScalar()
if ($p4InCart -eq 0) {
    Write-Host "  [PASS] DB verification confirmed Product #4 is NOT in cart." -ForegroundColor Green
} else {
    Write-Host "  [FAIL] Product #4 found in Cart table!" -ForegroundColor Red
    exit 1
}

# ------------------------------------------------------------
# TEST 2: Add in-stock product to cart & test UpdateCart stock overshoot
# ------------------------------------------------------------
Write-Host "`n[TEST 2] Testing AddToCart for In-Stock Product #1 and UpdateCart stock limit..." -ForegroundColor Yellow
$sqlCmd.CommandText = "SELECT TOP 1 ProductId, ProductVariantId, Inventory FROM ProductVariants WHERE Inventory > 0 AND ProductId != 4 ORDER BY ProductId"
$reader = $sqlCmd.ExecuteReader()
$reader.Read() | Out-Null
$validProdId = [int]$reader["ProductId"]
$validVariantId = [int]$reader["ProductVariantId"]
$validStock = [int]$reader["Inventory"]
$reader.Close()

Write-Host "  Selected In-Stock Product #$validProdId, Variant #$validVariantId, Stock: $validStock" -ForegroundColor Cyan

# Add 1 unit
$validCartBody = @{
    customerId = $visitorId
    productId = $validProdId
    quantity = 1
} | ConvertTo-Json

$addValidRes = Invoke-RestMethod -Uri "$baseUrl/api/Cart" -Method Post -Body $validCartBody -Headers $headers -ContentType "application/json"
Write-Host "  [PASS] In-stock product added successfully: $($addValidRes.message)" -ForegroundColor Green

# Get CartId
$sqlCmd.CommandText = "SELECT CartId FROM Cart WHERE CustomerId = $visitorId AND ProductId = $validProdId"
$newCartId = [int]$sqlCmd.ExecuteScalar()

# Now attempt UpdateCart with quantity exceeding stock
$overshootQty = $validStock + 10
Write-Host "  Attempting to update cart quantity to $overshootQty (exceeding stock $validStock)..." -ForegroundColor Cyan
$updateCartFailed = $false
try {
    $updateBody = @{
        cartId = $newCartId
        customerId = $visitorId
        productId = $validProdId
        quantity = $overshootQty
    } | ConvertTo-Json

    $updateRes = Invoke-RestMethod -Uri "$baseUrl/api/Cart/$newCartId" -Method Put -Body $updateBody -Headers $headers -ContentType "application/json"
    if ($updateRes.success -eq $false) {
        $updateCartFailed = $true
        Write-Host "  [PASS] UpdateCart rejected stock overshoot: '$($updateRes.message)'" -ForegroundColor Green
    } else {
        Write-Host "  [FAIL] UpdateCart permitted stock overshoot!" -ForegroundColor Red
        exit 1
    }
} catch {
    $statusCode = $_.Exception.Response.StatusCode.value__
    Write-Host "  [PASS] UpdateCart rejected with HTTP $($statusCode)." -ForegroundColor Green
    $updateCartFailed = $true
}

# ------------------------------------------------------------
# TEST 3: Pre-Checkout Cart Validation Endpoint
# ------------------------------------------------------------
Write-Host "`n[TEST 3] Testing Cart Checkout Validation Endpoint (GET /api/Cart/validate)..." -ForegroundColor Yellow
$valRes = Invoke-RestMethod -Uri "$baseUrl/api/Cart/validate?customerId=$visitorId" -Method Get -Headers $headers

Write-Host "  Validation Result IsValid: $($valRes.content.isValid), Message: '$($valRes.content.message)'" -ForegroundColor Cyan
if ($valRes.content.isValid -eq $true -and $valRes.content.items.Count -gt 0) {
    Write-Host "  [PASS] Pre-checkout validation successfully approved available cart item." -ForegroundColor Green
} else {
    Write-Host "  [FAIL] Pre-checkout validation failed for valid items!" -ForegroundColor Red
    exit 1
}

# ------------------------------------------------------------
# TEST 4: End-to-End Order Placement with Atomic Stock Decrement
# ------------------------------------------------------------
Write-Host "`n[TEST 4] Testing End-to-End Order Placement & Atomic Stock Decrement..." -ForegroundColor Yellow
$testPaymentId = "pay_test_inv_" + [Guid]::NewGuid().ToString().Substring(0, 8)
$testRazorpayOrderId = "order_test_" + [Guid]::NewGuid().ToString().Substring(0, 8)

$sqlCmd.CommandText = "SELECT Inventory FROM ProductVariants WHERE ProductVariantId = $validVariantId"
$stockBeforeOrder = [int]$sqlCmd.ExecuteScalar()

$orderPayload = @{
    customerId = $visitorId
    total = 299.00
    subtotal = 299.00
    shippingCost = 0
    tax = 0
    status = "Paid"
    deliveryAddress = "123 Test Boulevard, Suite 500, Mumbai"
    currency = "INR"
    razorpayOrderId = $testRazorpayOrderId
    paymentId = $testPaymentId
    items = @(
        @{
            productId = $validProdId
            productVariantId = $validVariantId
            quantity = 1
            price = 299.00
        }
    )
} | ConvertTo-Json

$orderRes = Invoke-RestMethod -Uri "$baseUrl/api/Orders" -Method Post -Body $orderPayload -Headers $headers -ContentType "application/json"
$createdOrderId = $orderRes.content.orderId

Write-Host "  [PASS] Order placed successfully! Order ID: $createdOrderId" -ForegroundColor Green

$sqlCmd.CommandText = "SELECT Inventory FROM ProductVariants WHERE ProductVariantId = $validVariantId"
$stockAfterOrder = [int]$sqlCmd.ExecuteScalar()

Write-Host "  Initial Stock: $stockBeforeOrder, Stock After Order: $stockAfterOrder" -ForegroundColor Cyan
if ($stockAfterOrder -eq ($stockBeforeOrder - 1)) {
    Write-Host "  [PASS] Stock decremented atomically by exactly 1!" -ForegroundColor Green
} else {
    Write-Host "  [FAIL] Stock was not decremented correctly (Expected $($stockBeforeOrder - 1), Got $stockAfterOrder)!" -ForegroundColor Red
    exit 1
}

# ------------------------------------------------------------
# TEST 5: Payment Idempotency Guard (Duplicate Order Placement)
# ------------------------------------------------------------
Write-Host "`n[TEST 5] Testing Payment Idempotency Guard (Retrying with duplicate PaymentId)..." -ForegroundColor Yellow

$dupOrderRes = Invoke-RestMethod -Uri "$baseUrl/api/Orders" -Method Post -Body $orderPayload -Headers $headers -ContentType "application/json"
$dupOrderId = $dupOrderRes.content.orderId

Write-Host "  Idempotent Order ID: $dupOrderId, Message: '$($dupOrderRes.message)'" -ForegroundColor Cyan
if ($dupOrderId -eq $createdOrderId) {
    Write-Host "  [PASS] Idempotent call returned existing Order #$createdOrderId without duplication!" -ForegroundColor Green
} else {
    Write-Host "  [FAIL] Created new order with duplicate payment ID!" -ForegroundColor Red
    exit 1
}

$sqlCmd.CommandText = "SELECT Inventory FROM ProductVariants WHERE ProductVariantId = $validVariantId"
$stockAfterDup = [int]$sqlCmd.ExecuteScalar()
if ($stockAfterDup -eq $stockAfterOrder) {
    Write-Host "  [PASS] Stock was NOT double-decremented on idempotent retry!" -ForegroundColor Green
} else {
    Write-Host "  [FAIL] Stock was decremented again on retry!" -ForegroundColor Red
    exit 1
}

# ------------------------------------------------------------
# TEST 6: Direct Order Placement on Out-of-Stock Product #4
# ------------------------------------------------------------
Write-Host "`n[TEST 6] Testing Order Placement for Out-of-Stock Product #4..." -ForegroundColor Yellow
$outOfStockOrderRejected = $false
try {
    $outOfStockOrderPayload = @{
        customerId = $visitorId
        total = 1299.00
        subtotal = 1299.00
        shippingCost = 0
        tax = 0
        status = "Paid"
        deliveryAddress = "123 Test Boulevard, Suite 500, Mumbai"
        currency = "INR"
        razorpayOrderId = "order_out_of_stock"
        paymentId = "pay_out_of_stock"
        items = @(
            @{
                productId = 4
                productVariantId = 4
                quantity = 1
                price = 1299.00
            }
        )
    } | ConvertTo-Json

    $badOrderRes = Invoke-RestMethod -Uri "$baseUrl/api/Orders" -Method Post -Body $outOfStockOrderPayload -Headers $headers -ContentType "application/json"
    if ($badOrderRes.success -eq $false) {
        $outOfStockOrderRejected = $true
        Write-Host "  [PASS] Order creation rejected out-of-stock product: '$($badOrderRes.message)'" -ForegroundColor Green
    }
} catch {
    $statusCode = $_.Exception.Response.StatusCode.value__
    $respStream = $_.Exception.Response.GetResponseStream()
    $reader = New-Object System.IO.StreamReader($respStream)
    $errorJson = $reader.ReadToEnd()
    Write-Host "  [PASS] Order rejected with HTTP $($statusCode): $errorJson" -ForegroundColor Green
    $outOfStockOrderRejected = $true
}

if (-not $outOfStockOrderRejected) {
    Write-Host "  [FAIL] Order was placed for out-of-stock product!" -ForegroundColor Red
    exit 1
}

# Cleanup test order and restore stock
$sqlCmd.CommandText = "UPDATE ProductVariants SET Inventory = Inventory + 1 WHERE ProductVariantId = $validVariantId"
$sqlCmd.ExecuteNonQuery() | Out-Null
$sqlCmd.CommandText = "DELETE FROM OrderItem WHERE OrderId = $createdOrderId"
$sqlCmd.ExecuteNonQuery() | Out-Null
$sqlCmd.CommandText = "DELETE FROM [Order] WHERE OrderId = $createdOrderId"
$sqlCmd.ExecuteNonQuery() | Out-Null
$sqlCmd.CommandText = "DELETE FROM Cart WHERE CustomerId = $visitorId"
$sqlCmd.ExecuteNonQuery() | Out-Null
$sqlConn.Close()

Write-Host "`n==========================================================" -ForegroundColor Green
Write-Host "  ALL INVENTORY & PAYMENT WORKFLOW TESTS PASSED 100%!     " -ForegroundColor Green
Write-Host "==========================================================" -ForegroundColor Green
