$conn = New-Object System.Data.SqlClient.SqlConnection("Server=localhost,1433;Database=StyleThreadMultiTenant;User Id=sa;Password=StyleThread_123;Encrypt=False;TrustServerCertificate=True;")
$conn.Open()

# 1. Check Orders
$cmd = $conn.CreateCommand()
$cmd.CommandText = "SELECT COUNT(*) AS TotalOrders, COUNT(DISTINCT CustomerId) AS UniqueCustomers FROM [Order]"
$reader = $cmd.ExecuteReader()
if ($reader.Read()) {
    Write-Host "Orders Total: $($reader['TotalOrders']) | Unique Customers: $($reader['UniqueCustomers'])" -ForegroundColor Green
}
$reader.Close()

# 2. Check Users and Roles
$cmd.CommandText = @"
SELECT u.Id, u.Email, u.FirstName, u.LastName, r.Name AS RoleName, t.Slug AS StoreSlug, tm.Role AS StoreRole
FROM AspNetUsers u
LEFT JOIN AspNetUserRoles ur ON u.Id = ur.UserId
LEFT JOIN AspNetRoles r ON ur.RoleId = r.Id
LEFT JOIN TenantUserMemberships tm ON u.Id = tm.UserId
LEFT JOIN Tenants t ON tm.TenantId = t.TenantId
ORDER BY u.Id;
"@
$reader = $cmd.ExecuteReader()
Write-Host "`n--- USERS, ROLES & STORE MEMBERSHIPS ---" -ForegroundColor Cyan
while ($reader.Read()) {
    Write-Host "User $($reader['Id']): $($reader['Email']) ($($reader['FirstName']) $($reader['LastName'])) | GlobalRole: $($reader['RoleName']) | Store: $($reader['StoreSlug']) ($($reader['StoreRole']))"
}
$reader.Close()

# 3. Check Tenant Owners
$cmd.CommandText = "SELECT TenantId, Slug, StoreName, OwnerCustomerId FROM Tenants"
$reader = $cmd.ExecuteReader()
Write-Host "`n--- TENANT OWNERS ---" -ForegroundColor Cyan
while ($reader.Read()) {
    Write-Host "Tenant $($reader['TenantId']) ($($reader['Slug'])): $($reader['StoreName']) | OwnerId: $($reader['OwnerCustomerId'])"
}
$reader.Close()

$conn.Close()
