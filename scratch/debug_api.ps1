add-type @"
    using System.Net;
    using System.Security.Cryptography.X509Certificates;
    public class TrustAllCertsPolicy : ICertificatePolicy {
        public bool CheckValidationResult(
            ServicePoint srvPoint, X509Certificate certificate,
            WebRequest request, int problem) {
            return true;
        }
    }
"@
[System.Net.ServicePointManager]::CertificatePolicy = New-Object TrustAllCertsPolicy
[System.Net.ServicePointManager]::SecurityProtocol = [System.Net.SecurityProtocolType]::Tls12

$baseUrl = "https://localhost:44314"
Write-Host "1. Testing Super Admin Login..."
$body = @{
    email = "superadmin@platform.com"
    password = "Admin@123"
} | ConvertTo-Json

try {
    $res = Invoke-RestMethod -Uri "$baseUrl/api/Account/login" -Method Post -Body $body -ContentType "application/json"
    Write-Host "Success: $($res | ConvertTo-Json -Depth 2)"
    $token = $res.content.token

    Write-Host "`n2. Testing /api/Tenant/requests..."
    $headers = @{ "Authorization" = "Bearer $token" }
    $req = Invoke-RestMethod -Uri "$baseUrl/api/Tenant/requests" -Method Get -Headers $headers
    Write-Host "Success: $($req.content.Count) items"
} catch {
    Write-Host "Error: $_"
    if ($_.Exception.Response) {
        $stream = $_.Exception.Response.GetResponseStream()
        $reader = New-Object System.IO.StreamReader($stream)
        Write-Host "Response Body: $($reader.ReadToEnd())"
    }
}
