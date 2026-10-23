[System.Net.ServicePointManager]::SecurityProtocol = [System.Net.SecurityProtocolType]::Tls12
[System.Net.ServicePointManager]::ServerCertificateValidationCallback = {$true}

$body = @{
    email = "admin@urbanthreads.com"
    password = "Urban@123"
} | ConvertTo-Json

$login = Invoke-RestMethod -Uri "https://localhost:44314/api/store/urban-threads/auth/login" -Method Post -Body $body -ContentType "application/json"
$token = $login.content.token
Write-Host "Token obtained: $token"

try {
    $res = Invoke-RestMethod -Uri "https://localhost:44314/api/Tenant/2/memberships" -Method Get -Headers @{ Authorization = "Bearer $token" }
    Write-Host "Success: $($res | ConvertTo-Json)"
} catch {
    Write-Host "Error: $($_.Exception.ToString())"
    if ($_.Exception.Response) {
        Write-Host "StatusCode: $($_.Exception.Response.StatusCode.value__)"
        $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
        Write-Host "Body: $($reader.ReadToEnd())"
    }
}
