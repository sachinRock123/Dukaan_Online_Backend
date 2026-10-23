$login = Invoke-RestMethod -Uri 'https://localhost:44314/api/admin/auth/super-admin-login' -Method Post -Body (@{ email = 'superadmin@platform.com'; password = 'Admin@123' } | ConvertTo-Json) -ContentType 'application/json'
Write-Host "Login Success: $($login.success)"
$token = $login.content.token

try {
    $reqs = Invoke-RestMethod -Uri 'https://localhost:44314/api/Tenant/requests' -Method Get -Headers @{ Authorization = "Bearer $token" }
    Write-Host "Tenant/requests count: $($reqs.Count)"
} catch {
    Write-Host "Tenant/requests failed: $($_.Exception.Message)"
    if ($_.Exception.Response) {
        $stream = $_.Exception.Response.GetResponseStream()
        $reader = New-Object System.IO.StreamReader($stream)
        Write-Host "Response body: $($reader.ReadToEnd())"
    }
}

try {
    $admins = Invoke-RestMethod -Uri 'https://localhost:44314/api/Tenant/eligible-admins' -Method Get -Headers @{ Authorization = "Bearer $token" }
    Write-Host "Tenant/eligible-admins count: $($admins.Count)"
} catch {
    Write-Host "Tenant/eligible-admins failed: $($_.Exception.Message)"
    if ($_.Exception.Response) {
        $stream = $_.Exception.Response.GetResponseStream()
        $reader = New-Object System.IO.StreamReader($stream)
        Write-Host "Response body: $($reader.ReadToEnd())"
    }
}
