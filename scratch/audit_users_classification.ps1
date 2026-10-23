$connStr = "Server=localhost,1433;Database=StyleThreadMultiTenant;User Id=sa;Password=StyleThread_123;Encrypt=False;TrustServerCertificate=True;"
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
$conn.Open()

Write-Host "=================== ASPNETUSERS & CUSTOMERS ===================" -ForegroundColor Cyan
$cmd = $conn.CreateCommand()
$cmd.CommandText = @"
SELECT 
    u.Id, 
    u.Email, 
    u.UserName, 
    u.FirstName, 
    u.LastName,
    (SELECT COUNT(*) FROM [Order] o WHERE o.CustomerId = u.Id) AS OrderCount,
    (SELECT COUNT(*) FROM CustomerAddresses a WHERE a.CustomerId = u.Id) AS AddressCount,
    (SELECT COUNT(*) FROM Cart c WHERE c.CustomerId = u.Id) AS CartCount,
    (SELECT COUNT(*) FROM Wishlist w WHERE w.CustomerId = u.Id) AS WishlistCount,
    (SELECT COUNT(*) FROM Review r WHERE r.CustomerId = u.Id) AS ReviewCount,
    (SELECT COUNT(*) FROM Tenants t WHERE t.OwnerCustomerId = u.Id) AS OwnedTenantsCount,
    (SELECT COUNT(*) FROM TenantUserMemberships m WHERE m.UserId = u.Id) AS MembershipCount,
    (SELECT COUNT(*) FROM StoreRequests sr WHERE sr.RequesterUserId = u.Id) AS StoreRequestCount,
    (SELECT COUNT(*) FROM TenantAuditLogs al WHERE al.ActorUserId = u.Id) AS AuditLogCount
FROM AspNetUsers u
ORDER BY u.Id;
"@

$reader = $cmd.ExecuteReader()
while ($reader.Read()) {
    Write-Host "User ID $($reader['Id']): $($reader['Email']) ($($reader['FirstName']) $($reader['LastName']))"
    Write-Host "   Orders: $($reader['OrderCount']), Addresses: $($reader['AddressCount']), Carts: $($reader['CartCount']), Wishlists: $($reader['WishlistCount']), Reviews: $($reader['ReviewCount']), OwnedTenants: $($reader['OwnedTenantsCount']), Memberships: $($reader['MembershipCount']), StoreRequests: $($reader['StoreRequestCount']), AuditLogs: $($reader['AuditLogCount'])"
}
$reader.Close()

Write-Host "`n=================== ORDERS DETAIL ===================" -ForegroundColor Cyan
$cmd.CommandText = @"
SELECT o.OrderId, o.CustomerId, u.Email, o.TenantId, t.Slug, o.OrderDate, o.Total, o.OrderStatus 
FROM [Order] o
LEFT JOIN AspNetUsers u ON o.CustomerId = u.Id
LEFT JOIN Tenants t ON o.TenantId = t.TenantId
ORDER BY o.OrderId;
"@
$reader = $cmd.ExecuteReader()
while ($reader.Read()) {
    Write-Host "Order #$($reader['OrderId']): Customer=$($reader['Email'])(#$($reader['CustomerId'])), Tenant=$($reader['Slug'])(#$($reader['TenantId'])), Total=$($reader['Total']), Status=$($reader['OrderStatus']), Date=$($reader['OrderDate'])"
}
$reader.Close()

$conn.Close()
