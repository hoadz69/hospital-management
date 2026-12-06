<#
.SYNOPSIS
Áp dụng tuần tự toàn bộ SQL migrations của các backend services theo đúng thứ tự phụ thuộc,
có tùy chọn khôi phục backup PostgreSQL (pg_dump hoặc pg_dumpall) và MongoDB (mongodump .tar.gz) trước đó.

.DESCRIPTION
- Hỗ trợ Docker PostgreSQL cục bộ (-Mode LocalDocker) hoặc qua SSH tới server đích (-Mode RemoteSsh).
- Mọi migration đều idempotent (CREATE ... IF NOT EXISTS, ADD COLUMN IF NOT EXISTS, DROP CONSTRAINT IF EXISTS),
  nên có thể chạy nối sau khi restore backup cũ để bù phần schema còn thiếu.
- Backup dạng cluster dump (pg_dumpall) chứa CREATE ROLE / CREATE DATABASE nên bắt buộc dùng -ResetDatabase:
  script sẽ DROP database đích rồi nạp lại, đồng thời lọc bỏ các lệnh CREATE/ALTER ROLE để giữ nguyên
  user/mật khẩu local (không ghi đè mật khẩu dev bằng hash của server).
- Không lưu secret, mật khẩu hay IP thật trong script; cấu hình SSH đọc từ deploy.local.ps1 hoặc biến môi trường.
  Mật khẩu MongoDB được đọc ngay bên trong container qua biến MONGO_INITDB_ROOT_*.

.EXAMPLE
.\infrastructure\scripts\apply-migrations.ps1 -DryRun

.EXAMPLE
.\infrastructure\scripts\apply-migrations.ps1 -Mode LocalDocker -RestoreBackupPath "d:\project\database\backup_postgres.sql" -ResetDatabase -RestoreMongoArchivePath "d:\project\database\backup_mongo.tar.gz"
#>
param(
    [ValidateSet("LocalDocker", "RemoteSsh")]
    [string]$Mode = "LocalDocker",
    [string]$PostgresContainer = "clinic-saas-postgres",
    [string]$PostgresDatabase = "clinic_saas_dev",
    [string]$PostgresUser = "clinic_dev",
    [string]$MongoContainer = "clinic-saas-mongodb",
    [string]$MongoDatabase = "clinic_saas_cms_dev",
    [string]$RestoreBackupPath = "",
    [string]$RestoreMongoArchivePath = "",
    [switch]$ResetDatabase,
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$deployLocal = Join-Path $repoRoot "deploy.local.ps1"

# Thứ tự phụ thuộc bắt buộc giữa các service có SQL migrations.
# Khi thêm service mới có thư mục Migrations, phải bổ sung vào danh sách này (script sẽ fail nếu thiếu).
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

# Gửi một đoạn SQL tới psql của container PostgreSQL (local hoặc remote qua SSH), dừng ngay khi có lỗi.
function Invoke-SqlText {
    param(
        [string]$SqlText,
        [string]$Label,
        [string]$DatabaseName
    )

    Write-Host ("Applying {0}..." -f $Label)
    if ($DryRun) {
        return
    }

    if ($Mode -eq "LocalDocker") {
        $SqlText | & docker exec -i $PostgresContainer psql -q -v ON_ERROR_STOP=1 -U $PostgresUser -d $DatabaseName
        if ($LASTEXITCODE -ne 0) {
            throw "Local Docker SQL execution failed at: $Label"
        }
        return
    }

    $sqlBase64 = [Convert]::ToBase64String([System.Text.Encoding]::UTF8.GetBytes($SqlText))
    $remoteCmd = "set -o pipefail; tr -cd A-Za-z0-9+/= | base64 -d | docker exec -i '$PostgresContainer' psql -q -v ON_ERROR_STOP=1 -U '$PostgresUser' -d '$DatabaseName'"
    $sqlBase64 | & ssh -p $script:sshPort -i $script:sshKey -o BatchMode=yes -o ConnectTimeout=15 -o StrictHostKeyChecking=accept-new $script:sshTarget $remoteCmd
    if ($LASTEXITCODE -ne 0) {
        throw "Remote SSH SQL execution failed at: $Label"
    }
}

# Chuẩn bị nội dung backup PostgreSQL: nhận diện pg_dumpall và lọc các lệnh role/meta không an toàn khi nạp lại.
function Get-PostgresRestorePlan {
    param([string]$BackupPath)

    $text = [System.IO.File]::ReadAllText($BackupPath, [System.Text.Encoding]::UTF8)
    $isClusterDump = $text.Contains("PostgreSQL database cluster dump")

    if (-not $isClusterDump) {
        return [PSCustomObject]@{
            IsClusterDump = $false
            SqlText = $text
            TargetDatabase = $PostgresDatabase
            RemovedLines = 0
        }
    }

    $dumpDatabases = [regex]::Matches($text, '(?m)^CREATE DATABASE\s+"?([A-Za-z0-9_]+)"?') | ForEach-Object { $_.Groups[1].Value }
    if ($dumpDatabases -notcontains $PostgresDatabase) {
        throw ("Cluster dump does not contain database '{0}' (found: {1})." -f $PostgresDatabase, ($dumpDatabases -join ", "))
    }

    # Lọc CREATE/ALTER ROLE (giữ user + mật khẩu local) và meta-command \restrict/\unrestrict
    # (chỉ psql >= 17.6/16.10 hiểu; backup do chính hệ thống tạo nên an toàn khi bỏ qua).
    $removed = 0
    $keptLines = New-Object System.Collections.Generic.List[string]
    foreach ($line in ($text -split "`r?`n")) {
        if ($line -match '^(CREATE|ALTER) ROLE\s' -or $line -match '^\\(restrict|unrestrict)\b') {
            $removed++
            continue
        }
        $keptLines.Add($line)
    }

    return [PSCustomObject]@{
        IsClusterDump = $true
        SqlText = ($keptLines -join "`n")
        TargetDatabase = "postgres"
        RemovedLines = $removed
    }
}

function Restore-MongoArchive {
    param([string]$ArchivePath)

    $listing = & tar -tzf $ArchivePath
    if ($LASTEXITCODE -ne 0) {
        throw "Cannot read Mongo archive (tar.gz expected): $ArchivePath"
    }

    $dumpRoot = ($listing | Select-Object -First 1).TrimEnd("/")
    if (-not ($listing -match ("^{0}/{1}/" -f [regex]::Escape($dumpRoot), [regex]::Escape($MongoDatabase)))) {
        throw ("Mongo archive does not contain database folder '{0}'." -f $MongoDatabase)
    }

    Write-Host ("Restoring MongoDB database '{0}' from {1} (folder '{2}', --drop, chỉ namespace {0}.*)..." -f $MongoDatabase, [System.IO.Path]::GetFileName($ArchivePath), $dumpRoot)
    if ($DryRun) {
        return
    }

    if ($Mode -eq "RemoteSsh") {
        foreach ($token in @($dumpRoot, $MongoDatabase, $MongoContainer)) {
            if ($token -notmatch '^[A-Za-z0-9_.-]+$') {
                throw ("Unsafe identifier for remote MongoDB restore: '{0}'." -f $token)
            }
        }

        $runId = [Guid]::NewGuid().ToString("N")
        $remoteArchive = "/tmp/clinic_mongo_{0}.tar.gz" -f $runId
        & scp -P $script:sshPort -i $script:sshKey -o BatchMode=yes -o ConnectTimeout=15 -o StrictHostKeyChecking=accept-new $ArchivePath ("{0}:{1}" -f $script:sshTarget, $remoteArchive)
        if ($LASTEXITCODE -ne 0) {
            throw "Failed to upload Mongo archive to remote host."
        }

        $remoteScript = @'
set -euo pipefail
ARCHIVE='__REMOTE_ARCHIVE__'
EXTRACT='/tmp/clinic_mongo_extract___RUN_ID__'
cleanup() {
  rm -rf "$ARCHIVE" "$EXTRACT"
  docker exec '__MONGO_CONTAINER__' rm -rf /tmp/clinic_mongo_restore >/dev/null 2>&1 || true
}
trap cleanup EXIT
mkdir -p "$EXTRACT"
tar -xzf "$ARCHIVE" -C "$EXTRACT"
docker exec '__MONGO_CONTAINER__' rm -rf /tmp/clinic_mongo_restore
docker cp "$EXTRACT/__DUMP_ROOT__" '__MONGO_CONTAINER__:/tmp/clinic_mongo_restore'
docker exec '__MONGO_CONTAINER__' sh -c 'mongorestore --quiet --username "$MONGO_INITDB_ROOT_USERNAME" --password "$MONGO_INITDB_ROOT_PASSWORD" --authenticationDatabase admin --drop --nsInclude "__MONGO_DB__.*" /tmp/clinic_mongo_restore'
'@
        $remoteScript = $remoteScript.
            Replace('__REMOTE_ARCHIVE__', $remoteArchive).
            Replace('__RUN_ID__', $runId).
            Replace('__MONGO_CONTAINER__', $MongoContainer).
            Replace('__DUMP_ROOT__', $dumpRoot).
            Replace('__MONGO_DB__', $MongoDatabase)
        $remoteScriptB64 = [Convert]::ToBase64String([System.Text.Encoding]::UTF8.GetBytes(($remoteScript -replace "`r`n", "`n")))
        & ssh -p $script:sshPort -i $script:sshKey -o BatchMode=yes -o ConnectTimeout=15 -o StrictHostKeyChecking=accept-new $script:sshTarget ("echo '{0}' | base64 -d | bash" -f $remoteScriptB64)
        if ($LASTEXITCODE -ne 0) {
            throw "Remote SSH mongorestore failed for database $MongoDatabase."
        }
        return
    }

    $tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("clinic-mongo-restore-" + [Guid]::NewGuid().ToString("N"))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    try {
        & tar -xzf $ArchivePath -C $tempDir
        if ($LASTEXITCODE -ne 0) { throw "Failed to extract Mongo archive." }

        & docker exec $MongoContainer rm -rf /tmp/clinic_mongo_restore
        & docker cp (Join-Path $tempDir $dumpRoot) ("{0}:/tmp/clinic_mongo_restore" -f $MongoContainer)
        if ($LASTEXITCODE -ne 0) { throw "Failed to copy Mongo dump into container $MongoContainer." }

        # Mật khẩu chỉ được đọc bên trong container, không đi qua command line của host.
        $restoreCmd = 'mongorestore --quiet --username "$MONGO_INITDB_ROOT_USERNAME" --password "$MONGO_INITDB_ROOT_PASSWORD" --authenticationDatabase admin --drop --nsInclude "' + $MongoDatabase + '.*" /tmp/clinic_mongo_restore'
        & docker exec $MongoContainer sh -c $restoreCmd
        if ($LASTEXITCODE -ne 0) { throw "mongorestore failed for database $MongoDatabase." }
    }
    finally {
        & docker exec $MongoContainer rm -rf /tmp/clinic_mongo_restore 2>$null
        Remove-Item -Recurse -Force $tempDir -ErrorAction SilentlyContinue
    }
}

# ---------------------------------------------------------------------------
# 1. Thu thập migrations theo thứ tự phụ thuộc và kiểm tra không bỏ sót service.
# ---------------------------------------------------------------------------
$servicesRoot = Join-Path $repoRoot "backend\services"
$servicesWithMigrations = Get-ChildItem -Path $servicesRoot -Directory | Where-Object {
    $srcPath = Join-Path $_.FullName "src"
    (Test-Path $srcPath) -and (Get-ChildItem -Path $srcPath -Recurse -Filter "*.sql" -ErrorAction SilentlyContinue |
        Where-Object { $_.DirectoryName -match '[\\/]Migrations$' -and $_.FullName -notmatch '[\\/](bin|obj)[\\/]' } |
        Select-Object -First 1)
} | ForEach-Object { $_.Name }

$unorderedServices = $servicesWithMigrations | Where-Object { $orderedServices -notcontains $_ }
if ($unorderedServices) {
    throw ("Services with SQL migrations are missing from the dependency order list: {0}" -f ($unorderedServices -join ", "))
}

$migrationFiles = New-Object System.Collections.Generic.List[object]
foreach ($serviceName in $orderedServices) {
    $serviceRoot = Join-Path $servicesRoot ("{0}\src" -f $serviceName)
    if (-not (Test-Path $serviceRoot)) {
        throw "Service source folder not found: $serviceRoot"
    }

    $serviceSqlFiles = Get-ChildItem -Path $serviceRoot -Recurse -Filter "*.sql" |
        Where-Object { $_.DirectoryName -match '[\\/]Migrations$' -and $_.FullName -notmatch '[\\/](bin|obj)[\\/]' } |
        Sort-Object -Property Name

    if (-not $serviceSqlFiles -or @($serviceSqlFiles).Count -eq 0) {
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

Write-Host ("Discovered {0} SQL migrations across {1} services." -f $migrationFiles.Count, $orderedServices.Count)

# ---------------------------------------------------------------------------
# 2. Chuẩn bị kết nối (SSH hoặc Docker local).
# ---------------------------------------------------------------------------
$script:sshKey = ""
$script:sshTarget = ""
$script:sshPort = 22

if ($Mode -eq "RemoteSsh") {
    if (Test-Path $deployLocal) {
        . $deployLocal
        Write-Host "deploy.local.ps1: LOADED"
    }

    $script:sshKey = [Environment]::GetEnvironmentVariable("SSH_KEY_PATH")
    $deployHost = [Environment]::GetEnvironmentVariable("DEPLOY_HOST")
    $deployUser = [Environment]::GetEnvironmentVariable("DEPLOY_USER")
    $script:sshPort = Resolve-SshPort

    if ([string]::IsNullOrWhiteSpace($script:sshKey) -or [string]::IsNullOrWhiteSpace($deployHost) -or [string]::IsNullOrWhiteSpace($deployUser)) {
        throw "DEPLOY_HOST, DEPLOY_USER and SSH_KEY_PATH must be set for -Mode RemoteSsh."
    }

    if (-not (Test-Path $script:sshKey)) {
        throw "SSH_KEY_PATH does not point to an existing key file."
    }

    if (-not $DryRun -and -not (Test-TcpPort -TargetHost $deployHost -Port $script:sshPort)) {
        throw ("TCP connectivity check failed for remote SSH port {0}." -f $script:sshPort)
    }

    $script:sshTarget = "${deployUser}@${deployHost}"
    Write-Host ("Remote SSH mode ready (port {0})." -f $script:sshPort)
}
elseif (-not $DryRun) {
    $running = & docker ps --filter ("name=^{0}$" -f $PostgresContainer) --format "{{.Names}}" 2>$null
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($running)) {
        throw ("PostgreSQL container '{0}' is not running. Start Docker Desktop and run infrastructure\scripts\dev-up.ps1 first." -f $PostgresContainer)
    }
}

# ---------------------------------------------------------------------------
# 3. (Tùy chọn) Khôi phục backup PostgreSQL.
# ---------------------------------------------------------------------------
if (-not [string]::IsNullOrWhiteSpace($RestoreBackupPath)) {
    $resolvedBackup = (Resolve-Path $RestoreBackupPath).Path
    $plan = Get-PostgresRestorePlan -BackupPath $resolvedBackup
    $backupName = [System.IO.Path]::GetFileName($resolvedBackup)

    if ($plan.IsClusterDump) {
        if (-not $ResetDatabase) {
            throw ("{0} is a pg_dumpall cluster dump (contains CREATE DATABASE). Re-run with -ResetDatabase to drop and recreate '{1}'." -f $backupName, $PostgresDatabase)
        }

        Write-Host ("Cluster dump detected: filtered {0} role/meta lines (CREATE/ALTER ROLE, \restrict)." -f $plan.RemovedLines)
        Invoke-SqlText `
            -SqlText ('DROP DATABASE IF EXISTS "{0}" WITH (FORCE);' -f $PostgresDatabase) `
            -Label ("reset:drop database {0}" -f $PostgresDatabase) `
            -DatabaseName "postgres"
    }
    elseif ($ResetDatabase) {
        Invoke-SqlText `
            -SqlText ('DROP DATABASE IF EXISTS "{0}" WITH (FORCE); CREATE DATABASE "{0}" OWNER "{1}";' -f $PostgresDatabase, $PostgresUser) `
            -Label ("reset:recreate database {0}" -f $PostgresDatabase) `
            -DatabaseName "postgres"
    }

    Invoke-SqlText -SqlText $plan.SqlText -Label ("backup:{0}" -f $backupName) -DatabaseName $plan.TargetDatabase
}

# ---------------------------------------------------------------------------
# 4. Áp dụng migrations idempotent theo thứ tự phụ thuộc.
# ---------------------------------------------------------------------------
$index = 0
foreach ($migration in $migrationFiles) {
    $index++
    $label = ("[{0:D2}/{1:D2}] {2}/{3}" -f $index, $migrationFiles.Count, $migration.Service, $migration.Name)
    $sqlText = [System.IO.File]::ReadAllText($migration.FullPath, [System.Text.Encoding]::UTF8)
    Invoke-SqlText -SqlText $sqlText -Label $label -DatabaseName $PostgresDatabase
}

# ---------------------------------------------------------------------------
# 5. (Tùy chọn) Khôi phục MongoDB CMS.
# ---------------------------------------------------------------------------
if (-not [string]::IsNullOrWhiteSpace($RestoreMongoArchivePath)) {
    Restore-MongoArchive -ArchivePath (Resolve-Path $RestoreMongoArchivePath).Path
}

if ($DryRun) {
    Write-Host ("DRY RUN COMPLETE: {0} migrations verified in dependency order." -f $migrationFiles.Count)
}
else {
    Write-Host ("MIGRATIONS COMPLETE: {0} migrations applied successfully." -f $migrationFiles.Count)
}
