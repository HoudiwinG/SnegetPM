# Открывает порты веб и API для доступа из локальной сети.
# Запускать от имени администратора один раз:
#   powershell -ExecutionPolicy Bypass -File .\scripts\open-lan-firewall.ps1

$ErrorActionPreference = 'Stop'

foreach ($port in 3020, 5100) {
  $name = "SnegetPM TCP $port"
  $existing = Get-NetFirewallRule -DisplayName $name -ErrorAction SilentlyContinue
  if ($existing) {
    Write-Host "Правило уже есть: $name"
    continue
  }
  New-NetFirewallRule `
    -DisplayName $name `
    -Direction Inbound `
    -Action Allow `
    -Protocol TCP `
    -LocalPort $port `
    -Profile Any | Out-Null
  Write-Host "Создано правило: $name"
}

Write-Host ""
Write-Host "Адреса для доступа из сети:"
Get-NetIPConfiguration |
  Where-Object { $_.IPv4DefaultGateway -ne $null -and $_.NetAdapter.Status -eq 'Up' } |
  ForEach-Object {
    $ip = $_.IPv4Address.IPAddress
    Write-Host "  http://${ip}:3020"
  }
