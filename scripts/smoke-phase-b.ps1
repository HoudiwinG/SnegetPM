$ErrorActionPreference = 'Stop'
$base = 'http://localhost:5100'

Write-Host '=== Phase B acceptance ==='
$meta = Invoke-RestMethod "$base/api/meta"
if ($meta.phase -notin @('B', 'C')) { throw "Expected phase B/C, got $($meta.phase)" }
Write-Host "meta phase=$($meta.phase) stage=$($meta.stage)"

& "$PSScriptRoot\smoke-artifacts.ps1"
& "$PSScriptRoot\smoke-projects.ps1"
& "$PSScriptRoot\smoke-tasks.ps1"
& "$PSScriptRoot\smoke-export.ps1"

Write-Host 'PHASE B ACCEPTANCE OK'
