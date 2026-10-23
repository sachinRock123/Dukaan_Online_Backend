# End-to-End Onboarding Lifecycle Verification Script
[System.Net.ServicePointManager]::SecurityProtocol = [System.Net.SecurityProtocolType]::Tls12

if (-not ([System.Management.Automation.PSTypeName]'TrustAllCertsPolicy').Type) {
    Add-Type @"
        using System.Net;
        using System.Security.Cryptography.X509Certificates;
        public class TrustAllCertsPolicy : ICertificatePolicy {
            public bool CheckValidationResult(ServicePoint srvPoint, X509Certificate certificate, WebRequest request, int problem) {
                return true;
            }
        }
"@
}
[System.Net.ServicePointManager]::CertificatePolicy = New-Object TrustAllCertsPolicy

$baseUrl = "https://localhost:44314"
$randomId = Get-Random -Minimum 1000 -Maximum 9999
$testSlug = "e2e-boutique-$randomId"
$testEmail = "applicant$randomId@boutiquetest.com"

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "   Style Thread Multi-Tenant Onboarding E2E Verification   " -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

# 1. Test Slug Availability
Write-Host "`n1. Testing Slug Availability Check..." -ForegroundColor Yellow
$checkReserved = Invoke-RestMethod -Uri ($baseUrl + "/api/Tenant/requests/check-slug?slug=admin") -Method Get
Write-Host "  Slug 'admin': available=$($checkReserved.available), reason=$($checkReserved.reason)"
if ($checkReserved.available -ne $false) { throw "Expected 'admin' to be unavailable/reserved!" }

$checkUrban = Invoke-RestMethod -Uri ($baseUrl + "/api/Tenant/requests/check-slug?slug=urban-threads") -Method Get
Write-Host "  Slug 'urban-threads': available=$($checkUrban.available)"
if ($checkUrban.available -ne $false) { throw "Expected 'urban-threads' to be unavailable!" }

$checkNew = Invoke-RestMethod -Uri ($baseUrl + "/api/Tenant/requests/check-slug?slug=" + $testSlug) -Method Get
Write-Host "  Slug '$testSlug': available=$($checkNew.available)"
if ($checkNew.available -ne $true) { throw "Expected '$testSlug' to be available!" }
Write-Host "  [PASS] Slug availability check passed!" -ForegroundColor Green

# 2. Public Store Application Submission
Write-Host "`n2. Submitting Public Store Application..." -ForegroundColor Yellow
$applyBody = @{
    businessName = 'E2E Artisan Threads Ltd';
    businessCategory = 'Luxury and Haute Couture';
    taxIdOrRegistrationNumber = 'GSTIN27AAACE1234F1Z5';
    businessAddress = '104 Fashion Boulevard, Mumbai, MH, 400001';
    websiteOrSocialUrl = 'https://instagram.com/e2eartisan';
    estimatedInventoryScale = 'Medium (50 - 500 SKUs)';
    customDomain = "$testSlug.threads.com";
    storeName = 'E2E Artisan Boutique';
    desiredSlug = $testSlug;
    businessDescription = 'Handcrafted organic cotton and silk apparel crafted by certified artisans.';
    contactEmail = $testEmail;
    contactPhone = '+91 98765 43210';
    ownerFirstName = 'Priya';
    ownerLastName = 'Sharma';
} | ConvertTo-Json

$applyResponse = Invoke-RestMethod -Uri ($baseUrl + "/api/Tenant/apply") -Method Post -Body $applyBody -ContentType "application/json"
$refNum = $applyResponse.referenceNumber
$requestId = $applyResponse.storeRequestId
Write-Host "  Submitted! ID: $requestId | Ref: $refNum | Status: $($applyResponse.status)"
if (-not $refNum.StartsWith("APP-")) { throw "Expected reference number format APP-YYYYMMDD-XXXX!" }
if ($applyResponse.status -ne 1 -and $applyResponse.status -ne "Pending") { throw "Expected status to be Pending!" }
Write-Host "  [PASS] Application submission generated tracking reference: $refNum" -ForegroundColor Green

# 3. Public Status Lookup
Write-Host "`n3. Checking Public Application Status via Ref # and Email..." -ForegroundColor Yellow
$lookupUrl = $baseUrl + "/api/Tenant/requests/status?referenceNumber=" + $refNum + "&email=" + $testEmail
$statusLookup = Invoke-RestMethod -Uri $lookupUrl -Method Get
Write-Host "  Found Application: $($statusLookup.storeName) | Status: $($statusLookup.status)"
if ($statusLookup.referenceNumber -ne $refNum) { throw "Status lookup reference number mismatch!" }
Write-Host "  [PASS] Public status lookup successfully retrieved pending record!" -ForegroundColor Green

# 4. Super Admin Login
Write-Host "`n4. Authenticating Super Administrator..." -ForegroundColor Yellow
$loginBody = @{
    email = 'superadmin@platform.com';
    password = 'Admin@123';
} | ConvertTo-Json

$loginResponse = Invoke-RestMethod -Uri ($baseUrl + "/api/admin/auth/super-admin-login") -Method Post -Body $loginBody -ContentType "application/json"
$superAdminToken = $loginResponse.content.token
if (-not $superAdminToken) { throw "Could not authenticate as Super Admin!" }
Write-Host "  [PASS] Super Admin logged in successfully!" -ForegroundColor Green

$authHeaders = @{
    "Authorization" = "Bearer $superAdminToken";
    "Content-Type" = "application/json";
}

# 5. Super Admin Requests Additional Information
Write-Host "`n5. Super Admin Requesting Additional Information..." -ForegroundColor Yellow
$reqInfoBody = @{
    inquiryNotes = 'Please upload an official government Trade License certificate and clarify shipping logistics.';
    adminNotes = 'Audit: Applicant verified initial phone number, awaiting trade license.';
} | ConvertTo-Json

$infoUrl = $baseUrl + "/api/Tenant/requests/" + $requestId + "/request-info"
$infoResponse = Invoke-RestMethod -Uri $infoUrl -Method Post -Headers $authHeaders -Body $reqInfoBody
Write-Host "  Store Request Status: $($infoResponse.status)"
if ($infoResponse.status -ne 4 -and $infoResponse.status -ne "InformationRequired") {
    throw "Expected status to be InformationRequired (4)!"
}
Write-Host "  [PASS] Application successfully moved to InformationRequired (4)!" -ForegroundColor Green

# 6. Verify Public Status Reflects Clarification Request
Write-Host "`n6. Checking Public Status Portal as Applicant..." -ForegroundColor Yellow
$applicantView = Invoke-RestMethod -Uri $lookupUrl -Method Get
Write-Host "  Inquiry received by applicant: '$($applicantView.inquiryNotes)'"
if (-not $applicantView.inquiryNotes.Contains("Trade License")) { throw "Inquiry notes missing in applicant view!" }
Write-Host "  [PASS] Applicant portal correctly surfaced Super Admin inquiry notes!" -ForegroundColor Green

# 7. Applicant Resubmits Clarification
Write-Host "`n7. Applicant Resubmitting Required Clarification..." -ForegroundColor Yellow
$resubmitBody = @{
    contactEmail = $testEmail;
    businessDescription = 'Handcrafted organic cotton apparel. Trade License certificate #TL-2026-9872 has been verified with local municipal authority. Shipping via BlueDart express.';
    websiteOrSocialUrl = 'https://instagram.com/e2eartisan_verified';
    contactPhone = '+91 98765 99999';
    applicantNotes = 'Attached municipal certificate details and updated logistics provider.';
} | ConvertTo-Json

$resubmitUrl = $baseUrl + "/api/Tenant/requests/" + $refNum + "/resubmit"
$resubmitResponse = Invoke-RestMethod -Uri $resubmitUrl -Method Put -Body $resubmitBody -ContentType "application/json"
Write-Host "  Resubmit Status: $($resubmitResponse.status)"
if ($resubmitResponse.status -ne 5 -and $resubmitResponse.status -ne "UnderReview") {
    throw "Expected status to transition to UnderReview (5)!"
}
Write-Host "  [PASS] Application successfully resubmitted and placed in UnderReview queue (5)!" -ForegroundColor Green

# 8. Super Admin Approves Application and Provisions Turnkey Storefront with New Admin Account
Write-Host "`n8. Super Admin Approving Application and Provisioning Admin..." -ForegroundColor Yellow
$adminPassword = "StoreAdmin@123!"
$approveBody = @{
    adminNotes = 'Trade license verified. Approved by Super Admin. Turnkey storefront provisioned.';
    createNewAdmin = $true;
    adminEmail = $testEmail;
    adminFirstName = 'Priya';
    adminLastName = 'Sharma';
    adminPassword = $adminPassword;
} | ConvertTo-Json

$approveUrl = $baseUrl + "/api/Tenant/requests/" + $requestId + "/approve"
$approveResponse = Invoke-RestMethod -Uri $approveUrl -Method Post -Headers $authHeaders -Body $approveBody
Write-Host "  Created Tenant ID: $($approveResponse.createdTenantId) | Store Name: $($approveResponse.storeName)"
Write-Host "  Assigned Admin ID: $($approveResponse.assignedAdminUserId) | Request Status: $($approveResponse.status)"
if (-not $approveResponse.createdTenantId) { throw "Expected createdTenantId to be returned!" }
if ($approveResponse.status -ne 2 -and $approveResponse.status -ne "Approved") {
    throw "Expected request status to be Approved!"
}
Write-Host "  [PASS] Turnkey storefront provisioned with Tenant ID $($approveResponse.createdTenantId) and assigned admin!" -ForegroundColor Green

# 9. Verify Storefront is Live via Tenant API
Write-Host "`n9. Verifying Storefront Availability via Tenant API..." -ForegroundColor Yellow
$storeInfoUrl = $baseUrl + "/api/Tenant/" + $testSlug
$storeInfo = Invoke-RestMethod -Uri $storeInfoUrl -Method Get
Write-Host "  Storefront '$($storeInfo.storeName)' Slug='$($storeInfo.slug)' Status=$($storeInfo.status) ActivatedAt=$($storeInfo.activatedAt)"
if ($storeInfo.status -ne 1 -and $storeInfo.status -ne "Active") { throw "Expected storefront to be Active!" }
if (-not $storeInfo.activatedAt) { throw "Expected ActivatedAt timestamp!" }
Write-Host "  [PASS] Storefront is fully Active and reachable at /store/$testSlug!" -ForegroundColor Green

# 10. Test Logging In as the newly provisioned Store Administrator
Write-Host "`n10. Testing Store Admin Authentication..." -ForegroundColor Yellow
$storeAdminLoginBody = @{
    email = $testEmail;
    password = $adminPassword;
    storeSlug = $testSlug;
} | ConvertTo-Json

$storeAdminLogin = Invoke-RestMethod -Uri ($baseUrl + "/api/admin/auth/store-admin-login") -Method Post -Body $storeAdminLoginBody -ContentType "application/json"
$adminContent = $storeAdminLogin.content
Write-Host "  Login Success! User: $($adminContent.firstName) $($adminContent.lastName) (ID: $($adminContent.userId))"
Write-Host "  Roles: $($adminContent.globalRoles -join ', ') | Assigned Store: $($adminContent.activeStoreName) ($($adminContent.activeStoreSlug)) | Tenant Role: $($adminContent.tenantRole)"
if ($adminContent.tenantRole -ne "StoreAdmin" -and ($adminContent.globalRoles -notcontains "StoreAdmin")) {
    throw "Expected assigned user to have StoreAdmin role!"
}
Write-Host "  [PASS] Store Administrator authenticated successfully with StoreAdmin role and tenant isolation!" -ForegroundColor Green

Write-Host "`n==========================================================" -ForegroundColor Green
Write-Host "  ALL 10 ONBOARDING LIFECYCLE TESTS COMPLETED SUCCESSFULLY!  " -ForegroundColor Green
Write-Host "==========================================================" -ForegroundColor Green
