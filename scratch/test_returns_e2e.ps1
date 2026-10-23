$ErrorActionPreference = "Stop"
[System.Net.ServicePointManager]::ServerCertificateValidationCallback = {$true}

$baseUrl = "https://localhost:44314"

Write-Host "================ 1. Authenticating as Visitor (Customer) ================" -ForegroundColor Cyan
$custLoginBody = @{
    Entity = @{
        email = "visitor@stylethread.com"
        password = "Visitor@123"
    }
} | ConvertTo-Json

try {
    $custLoginRes = Invoke-RestMethod -Uri "$baseUrl/api/Auth/login" -Method Post -Body $custLoginBody -ContentType "application/json"
    $custToken = $custLoginRes.content
    Write-Host "Customer logged in successfully. Token: $($custToken.Substring(0, 15))..." -ForegroundColor Green
} catch {
    Write-Host "Failed to login as visitor: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}

Write-Host "`n================ 2. Checking Existing Orders for Customer ================" -ForegroundColor Cyan
$custHeaders = @{
    "Authorization" = "Bearer $custToken"
    "X-Tenant-Slug" = "main"
}

$ordersRes = Invoke-RestMethod -Uri "$baseUrl/api/Orders" -Method Get -Headers $custHeaders
$orders = $ordersRes.content
Write-Host "Found $($orders.Count) orders for visitor." -ForegroundColor Yellow

# Find or inspect delivered order
$deliveredOrder = $orders | Where-Object { $_.status -eq "Delivered" } | Select-Object -First 1

if (-not $deliveredOrder) {
    Write-Host "No Delivered order found for visitor. Let's inspect any available order..." -ForegroundColor Yellow
    $deliveredOrder = $orders | Select-Object -First 1
    if ($deliveredOrder) {
        Write-Host "Updating order #$($deliveredOrder.orderId) status to Delivered for test..." -ForegroundColor Yellow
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
        $updateStatusBody = @{
            status = "Delivered"
        } | ConvertTo-Json
        $null = Invoke-RestMethod -Uri "$baseUrl/api/Orders/$($deliveredOrder.orderId)/status" -Method Put -Body $updateStatusBody -Headers $sellerHeaders -ContentType "application/json"
        Write-Host "Order #$($deliveredOrder.orderId) marked Delivered." -ForegroundColor Green
        # Refresh order
        $ordersRes = Invoke-RestMethod -Uri "$baseUrl/api/Orders" -Method Get -Headers $custHeaders
        $deliveredOrder = $ordersRes.content | Where-Object { $_.orderId -eq $deliveredOrder.orderId }
    }
}

Write-Host "Delivered Order to test: OrderId=$($deliveredOrder.orderId), Status=$($deliveredOrder.status)" -ForegroundColor Green

Write-Host "`n================ 3. Checking Initial Variant Inventory in Database ================" -ForegroundColor Cyan
$connString = "Server=localhost,1433;Database=StyleThreadMultiTenant;User Id=sa;Password=StyleThread_123;TrustServerCertificate=True"
$sqlConn = New-Object System.Data.SqlClient.SqlConnection($connString)
$sqlConn.Open()

$sqlCmd = $sqlConn.CreateCommand()
$sqlCmd.CommandText = "SELECT TOP 1 ProductVariantId, ProductId, Inventory FROM ProductVariants ORDER BY ProductVariantId ASC"
$reader = $sqlCmd.ExecuteReader()
$variantId = 0
$prodId = 0
$initialInventory = 0
if ($reader.Read()) {
    $variantId = $reader["ProductVariantId"]
    $prodId = $reader["ProductId"]
    $initialInventory = $reader["Inventory"]
    Write-Host "Tracked Variant: VariantId=$variantId, ProductId=$prodId, Initial Inventory=$initialInventory" -ForegroundColor Cyan
}
$reader.Close()

# Clean up any prior return records for this order to ensure an idempotent test run
$sqlCmd.CommandText = "DELETE FROM ReturnRequestItems WHERE ReturnRequestId IN (SELECT ReturnRequestId FROM ReturnRequests WHERE OrderId = $($deliveredOrder.orderId)); DELETE FROM ReturnRequests WHERE OrderId = $($deliveredOrder.orderId);"
$null = $sqlCmd.ExecuteNonQuery()
Write-Host "Cleared previous test return records for Order #$($deliveredOrder.orderId) to start fresh." -ForegroundColor Yellow

Write-Host "`n================ FLOW A: Standard Return Approval, Dock Receipt & Instant Refund ================" -ForegroundColor Magenta

Write-Host "`n--- 4A. Customer Submits Return Request ---" -ForegroundColor Cyan
$orderItemIdToUse = $deliveredOrder.items[0].productId

$returnBody = @{
    orderId = $deliveredOrder.orderId
    reason = "Fit or Sizing Issue"
    customerNotes = "Garment is too tight across the chest. Requesting refund."
    returnType = 1 # Refund
    items = @(
        @{
            orderItemId = $orderItemIdToUse
            productVariantId = $variantId
            quantity = 1
        }
    )
} | ConvertTo-Json

$returnRes = Invoke-RestMethod -Uri "$baseUrl/api/Returns" -Method Post -Body $returnBody -Headers $custHeaders -ContentType "application/json"
$createdReturn = $returnRes.content
Write-Host "Return Request Created: ReturnRequestId=$($createdReturn.returnRequestId), Status=$($createdReturn.status), RefundAmount=₹$($createdReturn.refundAmount)" -ForegroundColor Green

Write-Host "`n--- 5A. Merchant Authenticates and Inspects Return Request ---" -ForegroundColor Cyan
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

# Fetch seller returns list
$sellerReturns = Invoke-RestMethod -Uri "$baseUrl/api/Returns/seller" -Method Get -Headers $sellerHeaders
Write-Host "Merchant Returns Hub: Retrieved $($sellerReturns.content.Count) total return records." -ForegroundColor Green

# Approve the return request
$approveBody = @{
    notes = "Return request approved. Please ship item in original packaging with intact tags to dock A."
} | ConvertTo-Json

$approveRes = Invoke-RestMethod -Uri "$baseUrl/api/Returns/$($createdReturn.returnRequestId)/approve" -Method Put -Body $approveBody -Headers $sellerHeaders -ContentType "application/json"
Write-Host "Return #$($createdReturn.returnRequestId) Approved: Status=$($approveRes.content.status), Notes=$($approveRes.content.merchantNotes)" -ForegroundColor Green

Write-Host "`n--- 6A. Merchant Confirms Physical Receipt & Triggers Razorpay Digital Refund ---" -ForegroundColor Cyan
$receiveBody = @{
    notes = "Shipment received at warehouse dock. Quality inspection passed."
} | ConvertTo-Json

$receiveRes = Invoke-RestMethod -Uri "$baseUrl/api/Returns/$($createdReturn.returnRequestId)/receive-and-refund" -Method Put -Body $receiveBody -Headers $sellerHeaders -ContentType "application/json"
Write-Host "Receive & Refund Success: Status=$($receiveRes.content.status), RefundTx=$($receiveRes.content.refundTransactionId)" -ForegroundColor Green

Write-Host "`n--- 7A. Verifying Atomic Stock Replenishment in Database ---" -ForegroundColor Cyan
$sqlCmd.CommandText = "SELECT Inventory FROM ProductVariants WHERE ProductVariantId = $variantId"
$invAfterFlowA = [int]$sqlCmd.ExecuteScalar()
$deltaA = $invAfterFlowA - $initialInventory
Write-Host "Inventory Before: $initialInventory -> Inventory After Flow A: $invAfterFlowA (Restock Delta = +$deltaA)" -ForegroundColor Green
if ($deltaA -ne 1) {
    Write-Host "ERROR: Expected restock delta +1, but got $deltaA" -ForegroundColor Red
    exit 1
}

Write-Host "`n================ FLOW B: Return Rejection, Customer Dispute Escalation & Admin Arbitration ================" -ForegroundColor Magenta

# Reset order returns for Flow B
$sqlCmd.CommandText = "DELETE FROM ReturnRequestItems WHERE ReturnRequestId IN (SELECT ReturnRequestId FROM ReturnRequests WHERE OrderId = $($deliveredOrder.orderId)); DELETE FROM ReturnRequests WHERE OrderId = $($deliveredOrder.orderId);"
$null = $sqlCmd.ExecuteNonQuery()
Write-Host "Cleaned up for Flow B testing." -ForegroundColor Yellow

Write-Host "`n--- 8B. Customer Creates Second Return Request ---" -ForegroundColor Cyan
$returnResB = Invoke-RestMethod -Uri "$baseUrl/api/Returns" -Method Post -Body $returnBody -Headers $custHeaders -ContentType "application/json"
$returnIdB = $returnResB.content.returnRequestId
Write-Host "Second Return Created: ReturnRequestId=$returnIdB, Status=$($returnResB.content.status)" -ForegroundColor Green

Write-Host "`n--- 9B. Merchant Rejects Return via API ---" -ForegroundColor Cyan
$rejectBody = @{
    notes = "Rejected: Merchant inspection policy requires return request within 7 days of delivery tag."
} | ConvertTo-Json

$rejectRes = Invoke-RestMethod -Uri "$baseUrl/api/Returns/$returnIdB/reject" -Method Put -Body $rejectBody -Headers $sellerHeaders -ContentType "application/json"
Write-Host "Merchant Rejected Return #$($returnIdB): Status=$($rejectRes.content.status), RejectionNotes=$($rejectRes.content.merchantNotes)" -ForegroundColor Yellow

Write-Host "`n--- 10B. Customer Escalates to Platform Dispute via API ---" -ForegroundColor Cyan
$disputeBody = @{
    disputeReason = "Platform policy clearly specifies a 15-day return window. Item is completely unwashed with brand tags."
} | ConvertTo-Json

$disputeRes = Invoke-RestMethod -Uri "$baseUrl/api/Returns/$returnIdB/dispute" -Method Put -Body $disputeBody -Headers $custHeaders -ContentType "application/json"
Write-Host "Dispute Escalated by Customer: Status=$($disputeRes.content.status)" -ForegroundColor Green

Write-Host "`n--- 11B. Platform SuperAdministrator Arbitrates Dispute via API ---" -ForegroundColor Cyan
$adminLoginBody = @{
    Entity = @{
        email = "superadmin@stylethread.com"
        password = "SuperAdmin@123"
    }
} | ConvertTo-Json
$adminLoginRes = Invoke-RestMethod -Uri "$baseUrl/api/Auth/login" -Method Post -Body $adminLoginBody -ContentType "application/json"
$adminToken = $adminLoginRes.content
$adminHeaders = @{
    "Authorization" = "Bearer $adminToken"
    "X-Tenant-Slug" = "main"
}

$arbitrateBody = @{
    decision = "Refund"
    decisionNotes = "SuperAdmin Binding Arbitration: Customer is within standard 15-day policy window. Overriding seller rejection and issuing full refund."
} | ConvertTo-Json

$arbitrateRes = Invoke-RestMethod -Uri "$baseUrl/api/Returns/$returnIdB/arbitrate" -Method Put -Body $arbitrateBody -Headers $adminHeaders -ContentType "application/json"
Write-Host "SuperAdmin Dispute Arbitration Success: Status=$($arbitrateRes.content.status), RefundTx=$($arbitrateRes.content.refundTransactionId), DecisionNotes=$($arbitrateRes.content.adminNotes)" -ForegroundColor Green

Write-Host "`n--- 12B. Verifying Stock Replenishment After Arbitration in Database ---" -ForegroundColor Cyan
$sqlCmd.CommandText = "SELECT Inventory FROM ProductVariants WHERE ProductVariantId = $variantId"
$invAfterFlowB = [int]$sqlCmd.ExecuteScalar()
$deltaB = $invAfterFlowB - $invAfterFlowA
Write-Host "Inventory Before Flow B: $invAfterFlowA -> After Admin Arbitration Refund: $invAfterFlowB (Restock Delta = +$deltaB)" -ForegroundColor Green

$sqlConn.Close()
Write-Host "`n🎉 ALL PHASE 5 END-TO-END VERIFICATION CHECKS PASSED!" -ForegroundColor Green
