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

function PostJson([string]$url, [string]$token, $obj) {
  $json = if ($null -eq $obj) { '{}' } else { $obj | ConvertTo-Json -Depth 6 }
  try {
    return Invoke-RestMethod -Method Post -Uri $url -Headers @{ Authorization = "Bearer $token" } -ContentType 'application/json' -Body $json
  }
  catch {
    $resp = $_.Exception.Response
    if ($resp) {
      $reader = New-Object System.IO.StreamReader($resp.GetResponseStream())
      Write-Host "ERR $([int]$resp.StatusCode) $($reader.ReadToEnd())"
    }
    throw
  }
}

Write-Host 'Waiting for API...'
Start-Sleep -Seconds 2

$tokSpec = Login 'spec.it'
$tokReq = Login 'requester'
$deptIt = '22222222-2222-2222-2222-222222222201'

Write-Host '=== 1. create + claim ==='
$req = PostJson "$base/api/tasks/department-request" $tokReq @{
  title = 'Artifact smoke'
  purpose = 'Upload test'
  doneCriteria = 'File attached'
  departmentId = $deptIt
  priority = 'P3'
}
$task = PostJson "$base/api/tasks/$($req.id)/claim" $tokSpec @{}
Write-Host "task=$($task.id)"

Write-Host '=== 2. upload small file ==='
$work = Join-Path $PSScriptRoot '_tmp'
New-Item -ItemType Directory -Force -Path $work | Out-Null
$tmp = Join-Path $work "sneget-art.txt"
Set-Content -Path $tmp -Value "hello artifact $(Get-Date -Format o)" -Encoding UTF8
$upload = curl.exe -s -S -X POST `
  -H "Authorization: Bearer $tokSpec" `
  -F "file=@$tmp;type=text/plain" `
  "$base/api/tasks/$($task.id)/artifacts/upload"
$art = $upload | ConvertFrom-Json
if (-not $art.id) { throw "Upload failed: $upload" }
Write-Host "uploaded kind=$($art.kind) file=$($art.fileName) size=$($art.sizeBytes)"

Write-Host '=== 3. download ACL ==='
$dlPath = Join-Path $work "sneget-dl.txt"
curl.exe -s -S -f -H "Authorization: Bearer $tokSpec" `
  -o $dlPath `
  "$base/api/artifacts/$($art.id)/download"
$dlText = Get-Content -Raw $dlPath
if ($dlText -notmatch 'hello artifact') { throw "Download content mismatch" }
Write-Host "download ok ($($dlText.Length) chars)"

Write-Host '=== 4. close with existing File artifact ==='
$closed = PostJson "$base/api/tasks/$($task.id)/close" $tokSpec @{
  effectSummary = 'File ok'
  completedAtLocal = '2026-08-04T10:00:00'
}
Write-Host "closed status=$($closed.status) arts=$($closed.artifacts.Count)"

Write-Host '=== 5. reject >20MB ==='
$req2 = PostJson "$base/api/tasks/department-request" $tokReq @{
  title = 'Too big'
  purpose = 'size'
  doneCriteria = 'reject'
  departmentId = $deptIt
}
$task2 = PostJson "$base/api/tasks/$($req2.id)/claim" $tokSpec @{}
$big = Join-Path $work "sneget-big.bin"
$fs = [System.IO.File]::Create($big)
$fs.SetLength(21 * 1024 * 1024)
$fs.Close()
$errFile = Join-Path $work 'sneget-upload-err.json'
$httpCode = curl.exe -s -S -o $errFile -w "%{http_code}" `
  -X POST `
  -H "Authorization: Bearer $tokSpec" `
  -F "file=@$big;type=application/octet-stream" `
  "$base/api/tasks/$($task2.id)/artifacts/upload"
$errBody = Get-Content -Raw $errFile
Write-Host "HTTP $httpCode body=$errBody"
if ([int]$httpCode -lt 400) { throw "Expected rejection for >20MB file" }
if ($errBody -notmatch '20') { throw "Expected 20MB hint in error" }
Write-Host 'big file rejected as expected'

Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue

Write-Host 'SMOKE ARTIFACTS OK'
