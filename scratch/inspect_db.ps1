$connStr = "Server=localhost,1433;Database=StyleThreadMultiTenant;User Id=sa;Password=StyleThread_123;TrustServerCertificate=True;"
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
$conn.Open()
$cmd = $conn.CreateCommand()
$cmd.CommandText = "SELECT COLUMN_NAME, IS_NULLABLE, DATA_TYPE FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'StoreRequests'"
$reader = $cmd.ExecuteReader()
while ($reader.Read()) {
    Write-Host "$($reader['COLUMN_NAME']) | $($reader['DATA_TYPE']) | Nullable: $($reader['IS_NULLABLE'])"
}
$reader.Close()

Write-Host "`n--- Checking rows in StoreRequests ---"
$cmd.CommandText = "SELECT TOP 5 * FROM StoreRequests"
$reader2 = $cmd.ExecuteReader()
$schema = $reader2.GetSchemaTable()
while ($reader2.Read()) {
    Write-Host "--- Row ---"
    for ($i = 0; $i -lt $reader2.FieldCount; $i++) {
        $col = $reader2.GetName($i)
        $val = if ($reader2.IsDBNull($i)) { "<NULL>" } else { $reader2.GetValue($i) }
        Write-Host "  $col = $val"
    }
}
$reader2.Close()
$conn.Close()
