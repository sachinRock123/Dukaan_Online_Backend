$connectionString = "Server=localhost;Database=StyleThreadMultiTenant;User Id=sa;Password=StyleThread_123;TrustServerCertificate=True;"
$conn = New-Object System.Data.SqlClient.SqlConnection($connectionString)
$conn.Open()
$cmd = $conn.CreateCommand()
$cmd.CommandText = @"
IF NOT EXISTS (SELECT 1 FROM AspNetRoles WHERE NormalizedName = 'STOREADMIN')
BEGIN
    INSERT INTO AspNetRoles (Name, NormalizedName, CreatedAt, ConcurrencyStamp)
    VALUES ('StoreAdmin', 'STOREADMIN', '2025-01-01', NEWID())
END
"@
$affected = $cmd.ExecuteNonQuery()
Write-Host "AspNetRoles updated! Rows affected: $affected"

$cmd2 = $conn.CreateCommand()
$cmd2.CommandText = "SELECT Id, Name, NormalizedName FROM AspNetRoles"
$reader = $cmd2.ExecuteReader()
while ($reader.Read()) {
    Write-Host "$($reader['Id']) | $($reader['Name']) | $($reader['NormalizedName'])"
}
$reader.Close()
$conn.Close()
