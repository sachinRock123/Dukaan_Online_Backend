$connectionString = "Server=localhost;Database=StyleThreadMultiTenant;User Id=sa;Password=StyleThread_123;TrustServerCertificate=True;"
$conn = New-Object System.Data.SqlClient.SqlConnection($connectionString)
$conn.Open()
$cmd = $conn.CreateCommand()
$cmd.CommandText = @"
SELECT u.Id, u.Email, u.EmailConfirmed, r.Name as RoleName 
FROM AspNetUsers u 
LEFT JOIN AspNetUserRoles ur ON u.Id = ur.UserId 
LEFT JOIN AspNetRoles r ON ur.RoleId = r.Id
"@
$reader = $cmd.ExecuteReader()
while ($reader.Read()) {
    $id = $reader["Id"]
    $email = $reader["Email"]
    $confirmed = $reader["EmailConfirmed"]
    $role = $reader["RoleName"]
    Write-Host "$id | $email | Confirmed: $confirmed | Role: $role"
}
$conn.Close()
