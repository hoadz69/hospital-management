<#
.SYNOPSIS
Bật, tắt hoặc kiểm tra SSH Tunnel chuyển tiếp các cổng PostgreSQL (5432), MongoDB (27017) và Redis (6379)
từ server từ xa về loopback 127.0.0.1 của máy local để chạy backend/tools dưới máy.

.DESCRIPTION
- Không lưu IP, khóa SSH hay mật khẩu trong script; toàn bộ tham số kết nối đọc từ deploy.local.ps1 hoặc biến môi trường
  (DEPLOY_HOST, DEPLOY_USER, SSH_PORT, SSH_KEY_PATH).
- Lưu PID của tiến trình ssh chạy nền tại %TEMP%\clinic-saas-ssh-tunnel.pid để dễ dừng lại khi không dùng.

.EXAMPLE
.\infrastructure\scripts\ssh-db-tunnel.ps1 -Action Start

.EXAMPLE
.\infrastructure\scripts\ssh-db-tunnel.ps1 -Action Status

.EXAMPLE
.\infrastructure\scripts\ssh-db-tunnel.ps1 -Action Stop
#>
param(
    [ValidateSet("Start", "Stop", "Status")]
    [string]$Action = "Start",
    [int]$PostgresPort = 5432,
    [int]$MongoPort = 27017,
    [int]$RedisPort = 6379
)

$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$deployLocal = Join-Path $repoRoot "deploy.local.ps1"
$pidFile = Join-Path ([System.IO.Path]::GetTempPath()) "clinic-saas-ssh-tunnel.pid"

function Test-LocalTcpPort {
    param(
        [int]$Port,
        [int]$TimeoutMs = 500
    )

    $client = [System.Net.Sockets.TcpClient]::new()
    try {
        $async = $client.BeginConnect("127.0.0.1", $Port, $null, $null)
        if (-not $async.AsyncWaitHandle.WaitOne($TimeoutMs)) {
            return $false
        }
        $client.EndConnect($async)
        return $true
    }
    catch {
        return $false
    }
    finally {
        $client.Close()
    }
}

function Get-SavedTunnelProcess {
    if (-not (Test-Path $pidFile)) {
        return $null
    }

    $rawPid = (Get-Content -Path $pidFile -ErrorAction SilentlyContinue | Select-Object -First 1)
    $parsedPid = 0
    if (-not [int]::TryParse($rawPid, [ref]$parsedPid) -or $parsedPid -le 0) {
        return $null
    }

    $proc = Get-Process -Id $parsedPid -ErrorAction SilentlyContinue
    if ($proc -and $proc.ProcessName -eq "ssh") {
        return $proc
    }

    return $null
}

function Show-TunnelStatus {
    $proc = Get-SavedTunnelProcess
    $pgOpen = Test-LocalTcpPort -Port $PostgresPort
    $mongoOpen = Test-LocalTcpPort -Port $MongoPort
    $redisOpen = Test-LocalTcpPort -Port $RedisPort

    Write-Host ("SSH Tunnel PID   : {0}" -f ($(if ($proc) { $proc.Id } else { "none" })))
    Write-Host ("127.0.0.1:{0,-5} : {1}" -f $PostgresPort, $(if ($pgOpen) { "OPEN" } else { "CLOSED" }))
    Write-Host ("127.0.0.1:{0,-5} : {1}" -f $MongoPort, $(if ($mongoOpen) { "OPEN" } else { "CLOSED" }))
    Write-Host ("127.0.0.1:{0,-5} : {1}" -f $RedisPort, $(if ($redisOpen) { "OPEN" } else { "CLOSED" }))
}

if ($Action -eq "Status") {
    Show-TunnelStatus
    exit 0
}

if ($Action -eq "Stop") {
    $proc = Get-SavedTunnelProcess
    if ($proc) {
        Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
        Write-Host ("Stopped SSH tunnel process (PID {0})." -f $proc.Id)
    }
    else {
        Write-Host "No tracked SSH tunnel process is currently running."
    }

    if (Test-Path $pidFile) {
        Remove-Item -Force $pidFile -ErrorAction SilentlyContinue
    }
    Show-TunnelStatus
    exit 0
}

# Action = Start
$existingProc = Get-SavedTunnelProcess
if ($existingProc -and (Test-LocalTcpPort -Port $PostgresPort) -and (Test-LocalTcpPort -Port $MongoPort)) {
    Write-Host ("SSH tunnel ALREADY RUNNING (PID {0})." -f $existingProc.Id)
    Show-TunnelStatus
    exit 0
}

if ($existingProc) {
    Stop-Process -Id $existingProc.Id -Force -ErrorAction SilentlyContinue
}

foreach ($port in @($PostgresPort, $MongoPort, $RedisPort)) {
    if (Test-LocalTcpPort -Port $port) {
        throw ("Local port 127.0.0.1:{0} is already in use by another process. Stop that process or pass a different port." -f $port)
    }
}

if (Test-Path $deployLocal) {
    . $deployLocal
}

$deployHost = [Environment]::GetEnvironmentVariable("DEPLOY_HOST")
$deployUser = [Environment]::GetEnvironmentVariable("DEPLOY_USER")
$sshKey = [Environment]::GetEnvironmentVariable("SSH_KEY_PATH")
$rawPort = [Environment]::GetEnvironmentVariable("SSH_PORT")
$sshPort = 22
if (-not [string]::IsNullOrWhiteSpace($rawPort)) {
    if (-not [int]::TryParse($rawPort.Trim(), [ref]$sshPort) -or $sshPort -lt 1 -or $sshPort -gt 65535) {
        throw "SSH_PORT must be a valid TCP port between 1 and 65535."
    }
}

if ([string]::IsNullOrWhiteSpace($deployHost) -or [string]::IsNullOrWhiteSpace($deployUser) -or [string]::IsNullOrWhiteSpace($sshKey)) {
    throw "DEPLOY_HOST, DEPLOY_USER and SSH_KEY_PATH must be configured (e.g. in deploy.local.ps1)."
}
if (-not (Test-Path $sshKey)) {
    throw "SSH_KEY_PATH does not point to an existing key file."
}

$sshExe = (Get-Command ssh.exe -ErrorAction Stop).Source
$sshArgs = @(
    "-N",
    "-o", "BatchMode=yes",
    "-o", "ExitOnForwardFailure=yes",
    "-o", "ServerAliveInterval=30",
    "-o", "ServerAliveCountMax=3",
    "-o", "StrictHostKeyChecking=accept-new",
    "-p", $sshPort.ToString(),
    "-i", ('"{0}"' -f $sshKey),
    "-L", ("127.0.0.1:{0}:127.0.0.1:5432" -f $PostgresPort),
    "-L", ("127.0.0.1:{0}:127.0.0.1:27017" -f $MongoPort),
    "-L", ("127.0.0.1:{0}:127.0.0.1:6379" -f $RedisPort),
    ("{0}@{1}" -f $deployUser, $deployHost)
)

$proc = Start-Process -FilePath $sshExe -ArgumentList $sshArgs -WindowStyle Hidden -PassThru
Set-Content -Path $pidFile -Value $proc.Id.ToString() -Encoding ASCII

$deadline = (Get-Date).AddSeconds(10)
$ready = $false
while ((Get-Date) -lt $deadline) {
    if ($proc.HasExited) {
        Remove-Item -Force $pidFile -ErrorAction SilentlyContinue
        throw ("SSH tunnel exited prematurely (exit code {0}). Check SSH_PORT, SSH_KEY_PATH, and server reachability." -f $proc.ExitCode)
    }

    if ((Test-LocalTcpPort -Port $PostgresPort) -and (Test-LocalTcpPort -Port $MongoPort) -and (Test-LocalTcpPort -Port $RedisPort)) {
        $ready = $true
        break
    }

    Start-Sleep -Milliseconds 300
}

if (-not $ready) {
    Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
    Remove-Item -Force $pidFile -ErrorAction SilentlyContinue
    throw "Timed out waiting for SSH tunnel ports (5432, 27017, 6379) to become ready."
}

Write-Host ("SSH tunnel READY (PID {0})." -f $proc.Id)
Show-TunnelStatus
