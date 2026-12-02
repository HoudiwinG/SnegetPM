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

$tokPm = Login 'pm'
$tokHead = Login 'head.it'
$tokSpec = Login 'spec.dual'
$deptIt = '22222222-2222-2222-2222-222222222201'

Write-Host '=== create project ==='
$p = PostJson "$base/api/projects/" $tokPm @{ title = 'Novyi proekt'; description = 'demo' }
Write-Host "project=$($p.id)"

Write-Host '=== invite IT ==='
$p = PostJson "$base/api/projects/$($p.id)/invite" $tokPm @{ departmentId = $deptIt }
Write-Host "invite status=$($p.departments[0].status)"

Write-Host '=== accept invite ==='
$p = PostJson "$base/api/projects/$($p.id)/departments/$deptIt/accept" $tokHead @{}
Write-Host "after accept=$($p.departments[0].status)"

Write-Host '=== PM create project task ==='
$task = PostJson "$base/api/tasks/" $tokPm @{
  title = 'Project task'
  purpose = 'Scope'
  doneCriteria = 'Done'
  departmentId = $deptIt
  projectId = $p.id
  assigneeId = '11111111-1111-1111-1111-111111111106'
}
Write-Host "task projectId=$($task.projectId) status=$($task.status)"

Write-Host '=== comment ==='
$c = PostJson "$base/api/tasks/$($task.id)/comments" $tokHead @{ body = 'Proverte srok' }
Write-Host "comment by=$($c.authorLogin)"

$notes = GetJson "$base/api/notifications?unreadOnly=true" $tokSpec
Write-Host "spec notifications unread=$($notes.Count)"

Write-Host 'PROJECT/COMMENT SMOKE OK'
