$conn = New-Object System.Data.SqlClient.SqlConnection("Server=localhost,1433;Database=StyleThreadMultiTenant;User Id=sa;Password=StyleThread_123;Encrypt=False;TrustServerCertificate=True;")
$conn.Open()
$cmd = $conn.CreateCommand()
$cmd.CommandText = "SELECT TenantId, Slug, StoreName, OwnerCustomerId, Status FROM Tenants"
$reader = $cmd.ExecuteReader()
while ($reader.Read()) {
    Write-Host "TenantId: $($reader['TenantId']) | Slug: $($reader['Slug']) | Name: $($reader['StoreName']) | OwnerId: $($reader['OwnerCustomerId']) | Status: $($reader['Status'])"
}
$reader.Close()
$conn.Close()
