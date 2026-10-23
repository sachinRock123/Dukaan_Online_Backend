$conn = New-Object System.Data.SqlClient.SqlConnection("Server=localhost,1433;Database=master;User Id=sa;Password=StyleThread_123;Encrypt=False;TrustServerCertificate=True;")
$conn.Open()
$cmd = $conn.CreateCommand()
$backupPath = "C:\Users\DOTNET\.gemini\antigravity\brain\7efba781-b04e-43a5-b84a-33f74fed7fad\StyleThreadMultiTenant_pre_cleanup.bak"
# In case SQL Server service doesn't have access to user profile, try default backup dir or temp
try {
    $cmd.CommandText = "BACKUP DATABASE StyleThreadMultiTenant TO DISK = '$backupPath' WITH FORMAT, INIT;"
    $cmd.ExecuteNonQuery()
    Write-Host "Backup succeeded at: $backupPath" -ForegroundColor Green
} catch {
    Write-Host "Backup to user dir failed, trying C:\temp or SQL default dir: $($_.Exception.Message)" -ForegroundColor Yellow
    $backupPath2 = "C:\temp\StyleThreadMultiTenant_pre_cleanup.bak"
    if (-not (Test-Path "C:\temp")) { New-Item -ItemType Directory -Path "C:\temp" -Force }
    $cmd.CommandText = "BACKUP DATABASE StyleThreadMultiTenant TO DISK = '$backupPath2' WITH FORMAT, INIT;"
    $cmd.ExecuteNonQuery()
    Write-Host "Backup succeeded at: $backupPath2" -ForegroundColor Green
}
$conn.Close()
