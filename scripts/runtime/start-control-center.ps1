<#
.SYNOPSIS
Khoi dong Local Runtime Control Center (Node server tren 127.0.0.1:5199) va tuy chon bat toan bo stack.

.DESCRIPTION
- Khoi dong control-server.mjs chay nen (detached/hidden) neu cong 5199 chua lang nghe.
- Luu PID cua Node Control Server vao %TEMP%\clinic-saas-control-server.pid.
- Cho toi da 10 giay de GET http://127.0.0.1:5199/api/control/status tra ve 200 OK.
- Khi truyen -StartAll, goi POST http://127.0.0.1:5199/api/control/start-all de bat DB Tunnel + 13 BE + 3 FE.

.EXAMPLE
.\scripts\runtime\start-control-center.ps1

.EXAMPLE
.\scripts\runtime\start-control-center.ps1 -StartAll
#>
[CmdletBinding()]
param(
    [switch]$StartAll,
    [int]$Port = 5199
)

$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$controlScript = Join-Path $PSScriptRoot "control-server.mjs"
$pidFile = Join-Path ([System.IO.Path]::GetTempPath()) "clinic-saas-control-server.pid"
$statusUrl = "http://127.0.0.1:{0}/api/control/status" -f $Port
$startAllUrl = "http://127.0.0.1:{0}/api/control/start-all" -f $Port

if (-not (Test-Path $controlScript)) {
    throw "Khong tim thay control-server.mjs tai $controlScript"
}

function Test-ControlServerAlive {
    param([string]$Url)

    try {
        $resp = Invoke-WebRequest -Uri $Url -Method Get -TimeoutSec 2 -UseBasicParsing
        return ($resp.StatusCode -eq 200)
    }
    catch {
        return $false
    }
}

$alreadyAlive = Test-ControlServerAlive -Url $statusUrl
if ($alreadyAlive) {
    Write-Host ("Control Server da dang chay tai http://127.0.0.1:{0}" -f $Port)
}
else {
    $nodeCmd = Get-Command node.exe -ErrorAction SilentlyContinue
    if (-not $nodeCmd) {
        $nodeCmd = Get-Command node -ErrorAction Stop
    }

    $previousPortEnv = $env:CONTROL_SERVER_PORT
    try {
        $env:CONTROL_SERVER_PORT = $Port.ToString()
        $proc = Start-Process -FilePath $nodeCmd.Source -ArgumentList @($controlScript) -WorkingDirectory $repoRoot -WindowStyle Hidden -PassThru
    }
    finally {
        if ($null -eq $previousPortEnv) {
            Remove-Item Env:CONTROL_SERVER_PORT -ErrorAction SilentlyContinue
        }
        else {
            $env:CONTROL_SERVER_PORT = $previousPortEnv
        }
    }

    Set-Content -Path $pidFile -Value $proc.Id.ToString() -Encoding ASCII

    $deadline = (Get-Date).AddSeconds(10)
    $ready = $false
    while ((Get-Date) -lt $deadline) {
        if ($proc.HasExited) {
            Remove-Item -Path $pidFile -Force -ErrorAction SilentlyContinue
            throw ("Control Server thoat som voi ma loi {0}." -f $proc.ExitCode)
        }

        if (Test-ControlServerAlive -Url $statusUrl) {
            $ready = $true
            break
        }

        Start-Sleep -Milliseconds 300
    }

    if (-not $ready) {
        Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
        Remove-Item -Path $pidFile -Force -ErrorAction SilentlyContinue
        throw ("Het thoi gian cho Control Server san sang tai {0}" -f $statusUrl)
    }

    Write-Host ("Control Server SAN SANG tai http://127.0.0.1:{0} (PID {1})." -f $Port, $proc.Id)
}

if ($StartAll) {
    Write-Host "Dang goi start-all (SSH DB Tunnel + 13 Backend + 3 Frontend)..."
    $result = Invoke-RestMethod -Uri $startAllUrl -Method Post -TimeoutSec 180
    $runningCount = @($result.units | Where-Object { $_.status -eq "running" }).Count
    $totalCount = @($result.units).Count
    Write-Host ("Start-all hoan tat: {0}/{1} units running (envLoaded={2})." -f $runningCount, $totalCount, $result.envLoaded)
}
