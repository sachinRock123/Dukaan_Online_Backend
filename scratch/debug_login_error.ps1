[System.Net.ServicePointManager]::ServerCertificateValidationCallback = {$true}
try {
    $res = Invoke-RestMethod -Uri 'https://localhost:44314/api/admin/auth/super-admin-login' -Method Post -Body (@{ email = 'superadmin@platform.com'; password = 'Admin@123' } | ConvertTo-Json) -ContentType 'application/json'
    Write-Host "Success:" -ForegroundColor Green
    $res | ConvertTo-Json -Depth 4
} catch {
    Write-Host "Status: $([int]$_.Exception.Response.StatusCode)" -ForegroundColor Red
    $stream = $_.Exception.Response.GetResponseStream()
    $reader = New-Object System.IO.StreamReader($stream)
    $errText = $reader.ReadToEnd()
    Write-Host "Response Body: $errText" -ForegroundColor Yellow
}
