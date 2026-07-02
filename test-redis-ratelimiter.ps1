$headers = @{"X-Client-ID" = "test-user-1"}

$response = Invoke-WebRequest `
	-Uri "http://localhost:5271/api/test" `
	-Headers $headers `
	-UseBasicParsing

$data = $response.Content | ConvertFrom-Json

Write-Host "=== Rate Limiter Test ===" -ForegroundColor Green
Write-Host ""
Write-Host "Request 1:" -ForegroundColor Cyan
Write-Host "  Allowed: $($data.allowed)"
Write-Host "  Remaining: $($data.remainingRequests)"
Write-Host "  Message: $($data.message)"
Write-Host ""

# Make 9 more requests
for ($i = 2; $i -le 10; $i++) {
	$resp = Invoke-WebRequest `
		-Uri "http://localhost:5271/api/test" `
		-Headers $headers `
		-UseBasicParsing | ConvertFrom-Json
	Write-Host "Request $i - Allowed: $($resp.allowed), Remaining: $($resp.remainingRequests)"
}

# Try the 11th request (should be blocked)
Write-Host ""
Write-Host "Request 11 (should be blocked):" -ForegroundColor Yellow
try {
	$resp = Invoke-WebRequest `
		-Uri "http://localhost:5271/api/test" `
		-Headers $headers `
		-UseBasicParsing
	Write-Host "Response: " + $resp.Content
} catch {
	Write-Host "Status: $($_.Exception.Response.StatusCode)" -ForegroundColor Red
	Write-Host "Message: $($_.Exception.Message)"
}
