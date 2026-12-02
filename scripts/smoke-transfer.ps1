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

function GetJson([string]$url, [string]$token) {
  return Invoke-RestMethod -Uri $url -Headers @{ Authorization = "Bearer $token" }
}

$tokSpec = Login 'spec.dual'
$tokHeadIt = Login 'head.it'
$tokHeadKip = Login 'head.kipia'
$deptIt = '22222222-2222-2222-2222-222222222201'
$deptKip = '22222222-2222-2222-2222-222222222202'
$specKip = '11111111-1111-1111-1111-111111111108'

Write-Host '=== create task in IT ==='
$task = PostJson "$base/api/tasks/" $tokHeadIt @{
  title = 'Transfer demo'
  purpose = 'Need KIPIA'
  doneCriteria = 'Done in KIPIA'
  departmentId = $deptIt
  assigneeId = '11111111-1111-1111-1111-111111111106'
}
Write-Host "task=$($task.id) dept=$($task.departmentCode) status=$($task.status)"

Write-Host '=== request transfer IT -> KIPIA ==='
$tr = PostJson "$base/api/tasks/$($task.id)/transfer" $tokSpec @{
  toDepartmentId = $deptKip
  targetAssigneeId = $specKip
  reason = 'Nuzhen kalibrator'
}
Write-Host "transfer=$($tr.id) status=$($tr.status)"

Write-Host '=== approve source ==='
$tr = PostJson "$base/api/transfers/$($tr.id)/approve-source" $tokHeadIt @{}
Write-Host "after source status=$($tr.status)"

Write-Host '=== approve target ==='
$tr = PostJson "$base/api/transfers/$($tr.id)/approve-target" $tokHeadKip @{}
Write-Host "after target status=$($tr.status) to=$($tr.toDepartmentCode)"

$task2 = GetJson "$base/api/tasks/$($task.id)" $tokHeadKip
Write-Host "task now dept=$($task2.departmentCode) status=$($task2.status) assignee=$($task2.assigneeLogin)"

Write-Host '=== timeline ==='
$tl = GetJson "$base/api/tasks/$($task.id)/timeline" $tokHeadKip
Write-Host "timeline items=$($tl.Count)"
$tl | ForEach-Object { Write-Host " - $($_.occurredAt) $($_.type): $($_.summary)" }

Write-Host 'TRANSFER SMOKE OK'
