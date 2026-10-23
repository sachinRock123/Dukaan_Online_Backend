[System.Net.ServicePointManager]::ServerCertificateValidationCallback = {$true}
[System.Net.ServicePointManager]::SecurityProtocol = [System.Net.SecurityProtocolType]::Tls12

$baseUrl = "https://localhost:44314"
$saBody = '{"email":"admin@urbanthreads.com","password":"Admin@123"}'
$saRes = Invoke-RestMethod -Uri "$baseUrl/api/admin/auth/store-admin-login" -Method Post -Body $saBody -ContentType "application/json"
$token = $saRes.content.token

Write-Host "Raw Token:"
$parts = $token.Split('.')
$payload = $parts[1]
# Add padding if needed
while ($payload.Length % 4 -ne 0) { $payload += "=" }
$bytes = [System.Convert]::FromBase64String($payload)
$json = [System.Text.Encoding]::UTF8.GetString($bytes)
Write-Host "JWT Payload: $json"
