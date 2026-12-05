<#
.SYNOPSIS
Áp dụng tuần tự toàn bộ 36 file SQL migrations của 9 backend services theo đúng thứ tự phụ thuộc.

.DESCRIPTION
Hỗ trợ chạy trên Docker PostgreSQL cục bộ (-Mode LocalDocker) hoặc qua SSH tới server đích (-Mode RemoteSsh).
Có thể nạp trước file backup SQL qua -RestoreBackupPath trước khi chạy migrations.
Không lưu trữ secret, mật khẩu hay IP thật trong script; đọc cấu hình SSH từ deploy.local.ps1 hoặc biến môi trường.
#>
param(
    [ValidateSet("LocalDocker", "RemoteSsh")]
    [string]$Mode = "LocalDocker",
    [string]$PostgresContainer = "clinic-saas-postgres",
    [string]$PostgresDatabase = "clinic_saas_dev",
    [string]$PostgresUser = "clinic_dev",
    [string]$RestoreBackupPath = "",
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$deployLocal = Join-Path $repoRoot "deploy.local.ps1"

# Thứ tự phụ thuộc bắt buộc của 9 services (tổng 36 file SQL migrations).
$orderedServices = @(
    "tenant-service",
    "identity-service",
    "template-service",
    "catalog-service",
    "booking-service",
    "customer-service",
    "billing-service",
    "notification-service",
    "report-service"
)

function Resolve-SshPort {
    $rawPort = [Environment]::GetEnvironmentVariable("SSH_PORT")
    if ([string]::IsNullOrWhiteSpace($rawPort)) {
        return 22
    }

    $parsedPort = 0
    if (-not [int]::TryParse($rawPort.Trim(), [ref]$parsedPort) -or $parsedPort -lt 1 -or $parsedPort -gt 65535) {
        throw "SSH_PORT must be a valid TCP port between 1 and 65535."
    }

    return $parsedPort
}

function Test-TcpPort {
    param(
        [string]$TargetHost,
        [int]$Port,
        [int]$TimeoutMs = 5000
    )

    $client = [System.Net.Sockets.TcpClient]::new()
    try {
        $async = $client.BeginConnect($TargetHost, $Port, $null, $null)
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

function Invoke-SqlFile {
    param(
        [string]$FilePath,
        [string]$Label,
        [string]$ExecutionMode,
        [string]$ContainerName,
        [string]$DatabaseName,
        [string]$UserName,
        [string]$SshKey,
        [string]$SshTarget,
        [int]$SshPort
    )

    if (-not (Test-Path $FilePath)) {
        throw "SQL file not found: $FilePath"
    }

    Write-Host ("Applying {0}..." -f $Label)
    if ($DryRun) {
        return
    }

    $sqlBytes = [System.IO.File]::ReadAllBytes($FilePath)
    $sqlBase64 = [Convert]::ToBase64String($sqlBytes)

    if ($ExecutionMode -eq "LocalDocker") {
        $sqlText = [System.IO.File]::ReadAllText($FilePath, [System.Text.Encoding]::UTF8)
        $sqlText | & docker exec -i $ContainerName psql -v ON_ERROR_STOP=1 -U $UserName -d $DatabaseName
        if ($LASTEXITCODE -ne 0) {
            throw "Local Docker migration failed at: $Label"
        }
        return
    }

    $remoteCmd = "base64 -d | docker exec -i '$ContainerName' psql -v ON_ERROR_STOP=1 -U '$UserName' -d '$DatabaseName'"
    $sqlBase64 | & ssh -p $SshPort -i $SshKey -o BatchMode=yes -o ConnectTimeout=15 -o StrictHostKeyChecking=accept-new $SshTarget $remoteCmd
    if ($LASTEXITCODE -ne 0) {
        throw "Remote SSH migration failed at: $Label"
    }
}

$migrationFiles = New-Object System.Collections.Generic.List[object]
foreach ($serviceName in $orderedServices) {
    $serviceRoot = Join-Path $repoRoot ("backend\services\{0}\src" -f $serviceName)
    if (-not (Test-Path $serviceRoot)) {
        throw "Service source folder not found: $serviceRoot"
    }

    $serviceSqlFiles = Get-ChildItem -Path $serviceRoot -Recurse -Filter "*.sql" |
        Where-Object { $_.DirectoryName -match '[\\/]Migrations$' } |
        Sort-Object -Property Name

    if (-not $serviceSqlFiles -or $serviceSqlFiles.Count -eq 0) {
        throw "No SQL migration files found for service: $serviceName"
    }

    foreach ($file in $serviceSqlFiles) {
        $migrationFiles.Add([PSCustomObject]@{
            Service = $serviceName
            Name = $file.Name
            FullPath = $file.FullName
        })
    }
}

if ($migrationFiles.Count -ne 36) {
    throw ("Expected 36 SQL migration files across 9 services, but found {0}." -f $migrationFiles.Count)
}

Write-Host ("Discovered {0} SQL migrations across {1} services." -f $migrationFiles.Count, $orderedServices.Count)

$sshKey = ""
$sshTarget = ""
$sshPort = 22

if ($Mode -eq "RemoteSsh") {
    if (Test-Path $deployLocal) {
        . $deployLocal
        Write-Host "deploy.local.ps1: LOADED"
    }

    $sshKey = [Environment]::GetEnvironmentVariable("SSH_KEY_PATH")
    $deployHost = [Environment]::GetEnvironmentVariable("DEPLOY_HOST")
    $deployUser = [Environment]::GetEnvironmentVariable("DEPLOY_USER")
    $sshPort = Resolve-SshPort

    if ([string]::IsNullOrWhiteSpace($sshKey) -or [string]::IsNullOrWhiteSpace($deployHost) -or [string]::IsNullOrWhiteSpace($deployUser)) {
        throw "DEPLOY_HOST, DEPLOY_USER and SSH_KEY_PATH must be set for -Mode RemoteSsh."
    }

    if (-not (Test-Path $sshKey)) {
        throw "SSH_KEY_PATH does not point to an existing key file."
    }

    if (-not $DryRun) {
        if (-not (Test-TcpPort -TargetHost $deployHost -Port $sshPort)) {
            throw ("TCP connectivity check failed for remote SSH port {0}." -f $sshPort)
        }
    }

    $sshTarget = "${deployUser}@${deployHost}"
    Write-Host ("Remote SSH mode ready (port {0})." -f $sshPort)
}

if (-not [string]::IsNullOrWhiteSpace($RestoreBackupPath)) {
    $resolvedBackup = (Resolve-Path $RestoreBackupPath).Path
    Invoke-SqlFile `
        -FilePath $resolvedBackup `
        -Label ("backup:{0}" -f [System.IO.Path]::GetFileName($resolvedBackup)) `
        -ExecutionMode $Mode `
        -ContainerName $PostgresContainer `
        -DatabaseName $PostgresDatabase `
        -UserName $PostgresUser `
        -SshKey $sshKey `
        -SshTarget $sshTarget `
        -SshPort $sshPort
}

$index = 0
foreach ($migration in $migrationFiles) {
    $index++
    $label = ("[{0:D2}/{1:D2}] {2}/{3}" -f $index, $migrationFiles.Count, $migration.Service, $migration.Name)
    Invoke-SqlFile `
        -FilePath $migration.FullPath `
        -Label $label `
        -ExecutionMode $Mode `
        -ContainerName $PostgresContainer `
        -DatabaseName $PostgresDatabase `
        -UserName $PostgresUser `
        -SshKey $sshKey `
        -SshTarget $sshTarget `
        -SshPort $sshPort
}

if ($DryRun) {
    Write-Host "DRY RUN COMPLETE: 36 migrations verified in dependency order."
}
else {
    Write-Host "MIGRATIONS COMPLETE: 36 migrations applied successfully."
}
