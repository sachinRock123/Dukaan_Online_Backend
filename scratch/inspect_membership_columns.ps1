$conn = New-Object System.Data.SqlClient.SqlConnection("Server=localhost,1433;Database=StyleThreadMultiTenant;User Id=sa;Password=StyleThread_123;Encrypt=False;TrustServerCertificate=True;")
$conn.Open()
$cmd = $conn.CreateCommand()
$cmd.CommandText = "SELECT COLUMN_NAME, DATA_TYPE, IS_NULLABLE FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'TenantUserMemberships'"
$reader = $cmd.ExecuteReader()
while ($reader.Read()) {
    Write-Host "$($reader['COLUMN_NAME']) | $($reader['DATA_TYPE']) | Nullable: $($reader['IS_NULLABLE'])"
}
$reader.Close()
$conn.Close()
