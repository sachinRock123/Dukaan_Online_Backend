$conn = New-Object System.Data.SqlClient.SqlConnection("Server=localhost,1433;Database=StyleThreadMultiTenant;User Id=sa;Password=StyleThread_123;Encrypt=False;TrustServerCertificate=True;")
$conn.Open()
$cmd = $conn.CreateCommand()
$cmd.CommandText = "SELECT Id, Name, NormalizedName FROM AspNetRoles"
$reader = $cmd.ExecuteReader()
while ($reader.Read()) {
    Write-Host "$($reader['Id']) | $($reader['Name']) | $($reader['NormalizedName'])"
}
$reader.Close()
$conn.Close()
