$connectionString = "Server=localhost;Database=StyleThreadMultiTenant;User Id=sa;Password=StyleThread_123;TrustServerCertificate=True;"
$connection = New-Object System.Data.SqlClient.SqlConnection($connectionString)
$connection.Open()

$cmd = $connection.CreateCommand()
$cmd.CommandText = "SELECT Id, Email, UserName FROM AspNetUsers"
$reader = $cmd.ExecuteReader()
while ($reader.Read()) {
    Write-Host "$($reader['Id']): $($reader['Email']) ($($reader['UserName']))"
}
$reader.Close()

Write-Host "`n--- Tenant Memberships ---"
$cmd.CommandText = "SELECT m.TenantUserMembershipId, m.TenantId, t.Slug, m.UserId, u.Email, m.Role, m.Status FROM TenantUserMemberships m JOIN Tenants t ON m.TenantId = t.TenantId JOIN AspNetUsers u ON m.UserId = u.Id"
$reader = $cmd.ExecuteReader()
while ($reader.Read()) {
    Write-Host "Membership #$($reader['TenantUserMembershipId']): Tenant=$($reader['Slug'])(#$($reader['TenantId'])) User=$($reader['Email'])(#$($reader['UserId'])) Role=$($reader['Role']) Status=$($reader['Status'])"
}
$reader.Close()

$connection.Close()
