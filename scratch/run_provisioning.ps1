$connStr = "Server=localhost,1433;Database=StyleThreadMultiTenant;User Id=sa;Password=StyleThread_123;Encrypt=False;TrustServerCertificate=True;"
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
$conn.Open()

$sqlPath = "d:\Clothing_Ecommerece_Git\Style_Thread_Backend\scratch\fresh_user_provisioning.sql"
$sql = Get-Content -Path $sqlPath -Raw

$cmd = $conn.CreateCommand()
$cmd.CommandText = $sql
try {
    $cmd.ExecuteNonQuery()
    Write-Host "Fresh user provisioning executed successfully." -ForegroundColor Green
} catch {
    Write-Host "Error executing provisioning: $($_.Exception.Message)" -ForegroundColor Red
    throw
}

$conn.Close()
