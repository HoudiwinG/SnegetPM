#Requires -Version 5.1
$ErrorActionPreference = 'Stop'
$base = if ($env:API_BASE) { $env:API_BASE } else { 'http://localhost:5100' }

function Login([string]$login, [string]$password = 'Demo123!') {
  $body = @{ login = $login; password = $password } | ConvertTo-Json
  return (Invoke-RestMethod -Method Post -Uri "$base/api/auth/login" -ContentType 'application/json' -Body $body).accessToken
}

function Api([string]$method, [string]$path, [string]$token, $obj = $null) {
  $headers = @{ Authorization = "Bearer $token" }
  $params = @{ Method = $method; Uri = "$base$path"; Headers = $headers }
  if ($null -ne $obj) {
    $params.ContentType = 'application/json'
    $params.Body = ($obj | ConvertTo-Json -Depth 8)
  }
  return Invoke-RestMethod @params
}

Write-Host "E2E against $base"

$tokSpec = Login 'demo.user04'
$tokHead = Login 'demo.user03'
$tokPm = Login 'demo.pm'

Write-Host '1) department-request → head assign'
$deps = Api GET '/api/departments' $tokSpec
$deptId = $deps[0].id
$req = Api POST '/api/tasks/department-request' $tokSpec @{
  title = "E2E request $(Get-Date -Format HHmmss)"
  purpose = 'E2E'
  doneCriteria = 'Готово'
  departmentId = $deptId
}
$members = Api GET "/api/departments/$deptId/members" $tokHead
$assignee = ($members | Where-Object { $_.login -eq 'demo.user04' } | Select-Object -First 1).userId
if (-not $assignee) { $assignee = $members[0].userId }
$assigned = Api POST "/api/tasks/$($req.id)/assign" $tokHead @{ assigneeId = $assignee }
Write-Host "  assigned $($assigned.id) status=$($assigned.status)"

Write-Host '2) claim → review → close'
$board = Api GET "/api/departments/$deptId/board" $tokSpec
$claimable = $board.tasks | Where-Object { -not $_.assigneeId -and $_.status -eq 'Backlog' } | Select-Object -First 1
if ($claimable) {
  $claimed = Api POST "/api/tasks/$($claimable.id)/claim" $tokSpec @{}
  Write-Host "  claimed $($claimed.id)"
  [void](Api POST "/api/tasks/$($claimed.id)/transition" $tokSpec @{ toStatus = 'Review' })
  $closed = Api POST "/api/tasks/$($claimed.id)/close" $tokSpec @{
    effectSummary = 'E2E effect'
    artifactUrl = 'https://example.local/e2e'
  }
  Write-Host "  closed $($closed.id) status=$($closed.status)"
} else {
  Write-Host '  skip claim (no backlog)'
}

Write-Host '3) project task visible on plan'
$projects = Api GET '/api/projects/' $tokPm
$project = $projects | Select-Object -First 1
if ($project) {
  $active = $project.departments | Where-Object { $_.status -eq 'Active' } | Select-Object -First 1
  if ($active) {
    $task = Api POST '/api/tasks/' $tokPm @{
      title = "E2E plan $(Get-Date -Format HHmmss)"
      purpose = 'E2E'
      doneCriteria = 'Готово'
      departmentId = $active.departmentId
      projectId = $project.id
    }
    $plan = Api GET "/api/projects/$($project.id)/plan" $tokPm
    $found = $plan.tasks | Where-Object { $_.id -eq $task.id }
    if (-not $found) { throw 'Project task missing from plan' }
    Write-Host "  plan ok tasks=$($plan.tasks.Count) deps=$($plan.dependencies.Count)"
  } else {
    Write-Host '  skip (no active dept on project)'
  }
} else {
  Write-Host '  skip (no projects)'
}

Write-Host '4) search'
$search = Api GET '/api/search?q=E2E&limit=10' $tokPm
Write-Host "  hits=$($search.hits.Count)"

Write-Host 'E2E OK'
