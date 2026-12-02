$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$out = Join-Path $root "data/backups/backup-$stamp"
New-Item -ItemType Directory -Force -Path $out | Out-Null

Write-Host "Backup -> $out"

# Postgres dump via compose
docker compose -f (Join-Path $root 'docker-compose.yml') exec -T postgres pg_dump -U pms sneget_pms | Set-Content -Encoding utf8 (Join-Path $out 'postgres.sql')

# Artifact volumes
$art = Join-Path $root 'data/artifacts'
$arch = Join-Path $root 'data/artifacts-archive'
if (Test-Path $art) {
  Copy-Item -Recurse -Force $art (Join-Path $out 'artifacts')
}
if (Test-Path $arch) {
  Copy-Item -Recurse -Force $arch (Join-Path $out 'artifacts-archive')
}

Write-Host 'BACKUP OK'
Get-ChildItem $out | Format-Table Name, Length
