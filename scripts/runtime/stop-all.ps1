<#
.SYNOPSIS
Dung toan bo 3 Frontend, 13 Backend, SSH DB Tunnel va Local Control Server.

.DESCRIPTION
- Neu Control Server dang lang nghe tren 127.0.0.1:5199, goi POST /api/control/stop-all.
- Dung tien trinh Node Control Server theo %TEMP%\clinic-saas-control-server.pid (neu co).
- Goi them ssh-db-tunnel.ps1 -Action Stop lam lop bao ve du phong.

.EXAMPLE
.\scripts\runtime\stop-all.ps1
#>
[CmdletBinding()]
param(
    [int]$Port = 5199
)

$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$pidFile = Join-Path ([System.IO.Path]::GetTempPath()) "clinic-saas-control-server.pid"
$tunnelScript = Join-Path $repoRoot "infrastructure\scripts\ssh-db-tunnel.ps1"
$statusUrl = "http://127.0.0.1:{0}/api/control/status" -f $Port
$stopAllUrl = "http://127.0.0.1:{0}/api/control/stop-all" -f $Port

$serverReachable = $false
try {
    $probe = Invoke-WebRequest -Uri $statusUrl -Method Get -TimeoutSec 2 -UseBasicParsing
    $serverReachable = ($probe.StatusCode -eq 200)
}
catch {
    $serverReachable = $false
}

if ($serverReachable) {
    Write-Host ("Dang goi {0}..." -f $stopAllUrl)
    try {
        $null = Invoke-RestMethod -Uri $stopAllUrl -Method Post -TimeoutSec 60
        Write-Host "Da dung cac service qua Control Server."
    }
    catch {
        Write-Warning ("Khong the goi stop-all qua Control Server: {0}" -f $_.Exception.Message)
    }
}
else {
    Write-Host ("Control Server khong lang nghe tai cong {0}; tien hanh don dep du phong." -f $Port)
}

if (Test-Path $pidFile) {
    $rawPid = (Get-Content -Path $pidFile -ErrorAction SilentlyContinue | Select-Object -First 1)
    $parsedPid = 0
    if ([int]::TryParse($rawPid, [ref]$parsedPid) -and $parsedPid -gt 0) {
        $proc = Get-Process -Id $parsedPid -ErrorAction SilentlyContinue
        if ($proc -and $proc.ProcessName -eq "node") {
            & taskkill.exe /PID $parsedPid /T /F *> $null
            if ($LASTEXITCODE -ne 0) {
                Stop-Process -Id $parsedPid -Force -ErrorAction SilentlyContinue
            }
            Write-Host ("Da dung Control Server (PID {0})." -f $parsedPid)
        }
    }
    Remove-Item -Path $pidFile -Force -ErrorAction SilentlyContinue
}

if (Test-Path $tunnelScript) {
    & $tunnelScript -Action Stop
}
