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

Write-Host '=== Phase C acceptance ==='
$meta = Invoke-RestMethod "$base/api/meta"
if ($meta.phase -ne 'C') { throw "Expected phase C, got $($meta.phase)" }
Write-Host "meta phase=$($meta.phase) stage=$($meta.stage)"

$health = Invoke-RestMethod "$base/api/health"
if ($health.status -ne 'Healthy') { throw 'health not Healthy' }
if ($null -eq $health.features.oidcEnabled) { throw 'health missing features' }
Write-Host "health ok smtp=$($health.features.smtpEnabled) oidc=$($health.features.oidcEnabled)"

$ready = Invoke-RestMethod "$base/api/health/ready"
if ($ready.status -ne 'Ready') { throw 'not ready' }

$oidcCfg = Invoke-RestMethod "$base/api/auth/oidc/config"
Write-Host "oidc enabled=$($oidcCfg.enabled)"

$tokHead = Login 'head.it'
$tokAdmin = Login 'admin'
$tokDirector = Login 'director'
$deptIt = '22222222-2222-2222-2222-222222222201'

Write-Host '=== SLA dashboard ==='
$sla = Invoke-RestMethod -Uri "$base/api/reports/sla/departments/$deptIt" -Headers @{ Authorization = "Bearer $tokHead" }
Write-Host "sla onTime%=$($sla.onTimePercent) overtime=$($sla.completedOvertime)"

$org = Invoke-RestMethod -Uri "$base/api/reports/sla/org" -Headers @{ Authorization = "Bearer $tokDirector" }
Write-Host "org sla closed=$($org.totalClosed)"

Write-Host '=== audit ==='
$audit = Invoke-RestMethod -Uri "$base/api/admin/audit?take=20" -Headers @{ Authorization = "Bearer $tokAdmin" }
if ($audit.Count -lt 1) { throw 'expected audit events after logins' }
Write-Host "audit events=$($audit.Count)"

Write-Host 'PHASE C ACCEPTANCE OK'
