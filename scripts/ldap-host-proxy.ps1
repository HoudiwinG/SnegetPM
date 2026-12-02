# TCP-прокси LDAP: контейнеры Docker Desktop на Windows не имеют маршрута до DC в LAN,
# Windows-хост — имеет. Слушаем LDAP_DOCKER_PORT (по умолчанию 1389) и пересылаем на LDAP_HOST:LDAP_PORT.
# Запуск:
#   powershell -ExecutionPolicy Bypass -File .\scripts\ldap-host-proxy.ps1

$ErrorActionPreference = 'Stop'
$listenPort = 1389
$root = Split-Path -Parent $PSScriptRoot
$envFile = Join-Path $root '.env'

$targetHost = 'dc.example.local'
$targetPort = 389
if (Test-Path $envFile) {
  foreach ($line in Get-Content $envFile) {
    if ($line -match '^\s*#' -or $line -notmatch '=') { continue }
    $key, $value = $line.Split('=', 2)
    switch ($key.Trim()) {
      'LDAP_HOST' { if ($value.Trim()) { $targetHost = $value.Trim() } }
      'LDAP_PORT' { if ($value.Trim()) { $targetPort = [int]$value.Trim() } }
      'LDAP_DOCKER_PORT' { if ($value.Trim()) { $listenPort = [int]$value.Trim() } }
    }
  }
}

$existing = Get-NetTCPConnection -LocalPort $listenPort -State Listen -ErrorAction SilentlyContinue
if ($existing) {
  Write-Host "Порт $listenPort уже слушается (PID $($existing[0].OwningProcess)). Прокси не запускаю повторно."
  exit 0
}

$src = @"
using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;

public static class LdapHostProxy
{
    public static void Run(string targetHost, int targetPort, int listenPort)
    {
        var listener = new TcpListener(IPAddress.Any, listenPort);
        listener.Start();
        Console.WriteLine("LDAP host proxy: 0.0.0.0:" + listenPort + " -> " + targetHost + ":" + targetPort);
        while (true)
        {
            var client = listener.AcceptTcpClient();
            ThreadPool.QueueUserWorkItem(_ => Handle(client, targetHost, targetPort));
        }
    }

    static void Handle(TcpClient incoming, string targetHost, int targetPort)
    {
        TcpClient remote = new TcpClient();
        try
        {
            incoming.NoDelay = true;
            remote.NoDelay = true;
            remote.Connect(targetHost, targetPort);
            var a = incoming.GetStream();
            var b = remote.GetStream();
            var t1 = a.CopyToAsync(b);
            var t2 = b.CopyToAsync(a);
            t1.Wait();
        }
        catch (Exception ex)
        {
            Console.WriteLine("proxy error: " + ex.Message);
        }
        finally
        {
            try { incoming.Close(); } catch {}
            try { remote.Close(); } catch {}
        }
    }
}
"@

Add-Type -TypeDefinition $src -Language CSharp
[LdapHostProxy]::Run($targetHost, $targetPort, $listenPort)
