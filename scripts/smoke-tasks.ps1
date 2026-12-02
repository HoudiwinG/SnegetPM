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
Start-Sleep -Seconds 3

$tokReq = Login 'requester'
$tokHead = Login 'head.it'
$tokSpec = Login 'spec.it'
$deptIt = '22222222-2222-2222-2222-222222222201'
$specIt = '11111111-1111-1111-1111-111111111107'

Write-Host '=== 1. department-request ==='
$req = PostJson "$base/api/tasks/department-request" $tokReq @{
  title = 'Sboi printera sklada'
  purpose = 'Nuzhna pechat'
  doneCriteria = 'Printer pechataet'
  departmentId = $deptIt
  priority = 'P2'
}
Write-Host "created $($req.id) status=$($req.status) priority=$($req.priority)"

Write-Host '=== 2. claim ==='
$claimed = PostJson "$base/api/tasks/$($req.id)/claim" $tokSpec @{}
Write-Host "status=$($claimed.status) assignee=$($claimed.assigneeLogin)"

Write-Host '=== 3. subtask ==='
$sub = PostJson "$base/api/tasks/$($req.id)/subtasks" $tokSpec @{
  title = 'Diagnostika'
  purpose = 'Naiti prichinu'
  doneCriteria = 'Prichina izvestna'
}
Write-Host "sub depth=$($sub.depth)"

Write-Host '=== 4. close sub + parent ==='
$closeSub = PostJson "$base/api/tasks/$($sub.id)/close" $tokSpec @{
  effectSummary = 'Kabel'
  artifactUrl = 'https://files.local/act-1'
  completedAtLocal = '2026-08-03T10:00:00'
}
Write-Host "sub overtime=$($closeSub.completedOvertime)"

$closeParent = PostJson "$base/api/tasks/$($req.id)/close" $tokSpec @{
  effectSummary = 'OK'
  artifactUrl = 'https://files.local/act-2'
  completedAtLocal = '2026-08-03T17:00:00'
}
Write-Host "parent overtime=$($closeParent.completedOvertime) arts=$($closeParent.artifacts.Count)"

Write-Host '=== 5. reject ==='
$t2 = PostJson "$base/api/tasks/department-request" $tokReq @{
  title = 'Lishnyaya'
  purpose = 'test'
  doneCriteria = 'n/a'
  departmentId = $deptIt
}
$rej = PostJson "$base/api/tasks/$($t2.id)/reject" $tokHead @{ reviewComment = 'Ne aktualno' }
Write-Host "rejected=$($rej.status)"

Write-Host '=== 6. head create assigned ==='
$created = PostJson "$base/api/tasks/" $tokHead @{
  title = 'Update antivirus'
  purpose = 'Plan'
  doneCriteria = 'Version OK'
  departmentId = $deptIt
  assigneeId = $specIt
}
Write-Host "head task status=$($created.status) assignee=$($created.assigneeLogin)"

Write-Host 'SMOKE OK'
