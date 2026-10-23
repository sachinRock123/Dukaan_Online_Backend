[System.Net.ServicePointManager]::ServerCertificateValidationCallback = {$true}

try {
    $body = @{
        email = "admin@urbanthreads.com"
        password = "Password@123"
    } | ConvertTo-Json

    $res = Invoke-RestMethod -Uri "https://localhost:44314/api/store/urban-threads/auth/login" -Method Post -Body $body -ContentType "application/json"
    Write-Host "Success: $($res | ConvertTo-Json -Depth 5)" -ForegroundColor Green
} catch {
    Write-Host "Status code: $($_.Exception.Response.StatusCode.value__)" -ForegroundColor Red
    $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
    $responseBody = $reader.ReadToEnd()
    Write-Host "Body: $responseBody" -ForegroundColor Yellow
}
