param([string]$Password = $env:PMS_PASSWORD)

$ErrorActionPreference = 'Stop'
$base = 'http://localhost:5100'

if ([string]::IsNullOrWhiteSpace($Password)) {
  throw 'Set PMS_PASSWORD before running the smoke script.'
}

function Login([string]$login) {
  $body = @{ login = $login; password = $Password } | ConvertTo-Json
  return (Invoke-RestMethod -Method Post -Uri "$base/api/auth/login" -ContentType 'application/json' -Body $body).accessToken
}

$tokHead = Login 'head.it'
$tokAdmin = Login 'admin'
$deptIt = '22222222-2222-2222-2222-222222222201'
$work = Join-Path $PSScriptRoot '_tmp_export'
New-Item -ItemType Directory -Force -Path $work | Out-Null

Write-Host '=== export xlsx ==='
curl.exe -s -S -f -H "Authorization: Bearer $tokHead" `
  -o (Join-Path $work 'dept.xlsx') `
  "$base/api/reports/departments/$deptIt/export?format=xlsx"
if ((Get-Item (Join-Path $work 'dept.xlsx')).Length -lt 100) { throw 'xlsx too small' }
Write-Host 'xlsx ok'

Write-Host '=== export pdf ==='
$pdfPath = Join-Path $work 'dept.pdf'
curl.exe -s -S -f -H "Authorization: Bearer $tokHead" `
  -o $pdfPath `
  "$base/api/reports/departments/$deptIt/export?format=pdf"
$bytes = [System.IO.File]::ReadAllBytes($pdfPath)
if ($bytes.Length -lt 5 -or [char]$bytes[0] -ne '%') { throw 'not a pdf' }
Write-Host 'pdf ok'

Write-Host '=== retention job ==='
Invoke-RestMethod -Method Post -Uri "$base/api/admin/jobs/retention/run" -Headers @{ Authorization = "Bearer $tokAdmin" } | Out-Null
Write-Host 'retention ok'

Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
Write-Host 'SMOKE EXPORT/RETENTION OK'
