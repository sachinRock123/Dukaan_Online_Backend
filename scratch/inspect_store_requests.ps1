$connectionString = "Server=localhost;Database=StyleThreadMultiTenant;User Id=sa;Password=StyleThread_123;TrustServerCertificate=True;"
$connection = New-Object System.Data.SqlClient.SqlConnection($connectionString)
$connection.Open()

$cmd = $connection.CreateCommand()
$cmd.CommandText = "SELECT TABLE_NAME, COLUMN_NAME, DATA_TYPE, IS_NULLABLE FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME IN ('StoreRequests', 'Tenants') ORDER BY TABLE_NAME, ORDINAL_POSITION"
$reader = $cmd.ExecuteReader()
while ($reader.Read()) {
    Write-Host "$($reader['TABLE_NAME']).$($reader['COLUMN_NAME']) ($($reader['DATA_TYPE']), nullable: $($reader['IS_NULLABLE']))"
}
$reader.Close()
$connection.Close()
