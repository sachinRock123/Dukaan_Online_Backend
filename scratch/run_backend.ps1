$env:LAUNCHER_PATH = "D:\Clothing_Ecommerece_Git\Style_Thread_Backend\WebApi\bin\Debug\net8.0\WebApi.exe"
$env:LAUNCHER_ARGS = ""
$env:ASPNETCORE_ENVIRONMENT = "Development"

Write-Host "Starting IIS Express Supervisor on port 44314..." -ForegroundColor Green
while ($true) {
    try {
        & "C:\Program Files\IIS Express\iisexpress.exe" /config:"D:\Clothing_Ecommerece_Git\Style_Thread_Backend\.vs\Style_Thread\config\applicationhost.config" /site:"WebApi" /apppool:"WebApi AppPool"
    } catch {
        Write-Host "IIS Express instance stopped: $($_.Exception.Message)" -ForegroundColor Yellow
    }
    Start-Sleep -Seconds 1
}
