<#
.SYNOPSIS
Khởi tạo lại toàn bộ dữ liệu dev chuẩn cho Phòng Khám Chuyên Khoa Mắt Ánh Sáng
(PostgreSQL + MongoDB CMS + dọn cache Redis).

.DESCRIPTION
- Tự động nạp deploy.local.ps1 ở thư mục gốc repo nếu tồn tại.
- Chế độ -Mode Auto (mặc định): tự động dùng RemoteSsh nếu DEPLOY_HOST, DEPLOY_USER
  và SSH_KEY_PATH hợp lệ; ngược lại dùng LocalDocker.
- Chạy bootstrap-eye-clinic.sql vào PostgreSQL (clinic-saas-postgres / clinic_saas_dev),
  bootstrap-eye-clinic-mongo.js vào MongoDB (clinic-saas-mongodb / clinic_saas_cms_dev),
  và chạy FLUSHDB trên Redis (clinic-saas-redis).
- Truyền payload SQL/JS qua Base64 trên stdin khi chạy RemoteSsh để tránh lỗi quote
  của PowerShell 5.1 / bash và bảo toàn 100% UTF-8 tiếng Việt có dấu.
- Tuyệt đối không lưu IP máy chủ, mật khẩu, khóa SSH hay connection string trong script.

.EXAMPLE
.\infrastructure\scripts\seed-dev-data.ps1 -DryRun

.EXAMPLE
.\infrastructure\scripts\seed-dev-data.ps1

.EXAMPLE
.\infrastructure\scripts\seed-dev-data.ps1 -Mode LocalDocker
#>
param(
    [ValidateSet("Auto", "RemoteSsh", "LocalDocker")]
    [string]$Mode = "Auto",
    [string]$PostgresContainer = "clinic-saas-postgres",
    [string]$PostgresDatabase = "clinic_saas_dev",
    [string]$PostgresUser = "clinic_dev",
    [string]$MongoContainer = "clinic-saas-mongodb",
    [string]$MongoDatabase = "clinic_saas_cms_dev",
    [string]$RedisContainer = "clinic-saas-redis",
    [switch]$SkipRedisFlush,
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"
$OutputEncoding = New-Object System.Text.UTF8Encoding($false)

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$deployLocal = Join-Path $repoRoot "deploy.local.ps1"
$sqlBootstrapPath = Join-Path $PSScriptRoot "bootstrap-eye-clinic.sql"
$mongoBootstrapPath = Join-Path $PSScriptRoot "bootstrap-eye-clinic-mongo.js"

if (-not (Test-Path $sqlBootstrapPath)) {
    throw "Required SQL bootstrap file not found: $sqlBootstrapPath"
}

if (-not (Test-Path $mongoBootstrapPath)) {
    throw "Required MongoDB bootstrap file not found: $mongoBootstrapPath"
}

foreach ($identifier in @($PostgresContainer, $PostgresDatabase, $PostgresUser, $MongoContainer, $MongoDatabase, $RedisContainer)) {
    if ([string]::IsNullOrWhiteSpace($identifier) -or ($identifier -notmatch '^[A-Za-z0-9_.-]+$')) {
        throw ("Unsafe container/database identifier: '{0}'." -f $identifier)
    }
}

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

function Invoke-RemoteShellScript {
    param(
        [string]$ShellScript,
        [string]$StdinPayload = "",
        [string]$Label = "remote-command"
    )

    $normalizedScript = ($ShellScript -replace "`r`n", "`n")
    $wrapperB64 = [Convert]::ToBase64String([System.Text.Encoding]::UTF8.GetBytes($normalizedScript))
    # Không dùng dấu nháy kép/nháy đơn trong tham số ssh để tương thích tuyệt đối PowerShell 5.1.
    $remoteCmd = 'w=/tmp/eye_seed_wrap_$$.sh; echo ' + $wrapperB64 + ' | base64 -d > $w; sh $w; rc=$?; rm -f $w; exit $rc'

    if ([string]::IsNullOrEmpty($StdinPayload)) {
        & ssh -p $script:sshPort -i $script:sshKey -o BatchMode=yes -o ConnectTimeout=15 -o StrictHostKeyChecking=accept-new $script:sshTarget $remoteCmd
    }
    else {
        $StdinPayload | & ssh -p $script:sshPort -i $script:sshKey -o BatchMode=yes -o ConnectTimeout=15 -o StrictHostKeyChecking=accept-new $script:sshTarget $remoteCmd
    }

    if ($LASTEXITCODE -ne 0) {
        throw ("Remote SSH execution failed at: {0}" -f $Label)
    }
}

# ---------------------------------------------------------------------------
# 1. Nạp deploy.local.ps1 (nếu có) và xác định chế độ thực thi
# ---------------------------------------------------------------------------
if (Test-Path $deployLocal) {
    . $deployLocal
    Write-Host "deploy.local.ps1: LOADED"
}

$deployHost = [Environment]::GetEnvironmentVariable("DEPLOY_HOST")
$deployUser = [Environment]::GetEnvironmentVariable("DEPLOY_USER")
$sshKeyPath = [Environment]::GetEnvironmentVariable("SSH_KEY_PATH")
$hasRemoteEnv = (
    (-not [string]::IsNullOrWhiteSpace($deployHost)) -and
    (-not [string]::IsNullOrWhiteSpace($deployUser)) -and
    (-not [string]::IsNullOrWhiteSpace($sshKeyPath)) -and
    (Test-Path $sshKeyPath)
)

$resolvedMode = $Mode
if ($resolvedMode -eq "Auto") {
    if ($hasRemoteEnv) {
        $resolvedMode = "RemoteSsh"
    }
    else {
        $resolvedMode = "LocalDocker"
    }
}

$script:sshKey = ""
$script:sshTarget = ""
$script:sshPort = 22

Write-Host ("Eye Clinic Seed Runner mode: {0}" -f $resolvedMode)

if ($resolvedMode -eq "RemoteSsh") {
    $script:sshKey = $sshKeyPath
    $script:sshPort = Resolve-SshPort

    if ([string]::IsNullOrWhiteSpace($script:sshKey) -or [string]::IsNullOrWhiteSpace($deployHost) -or [string]::IsNullOrWhiteSpace($deployUser)) {
        throw "DEPLOY_HOST, DEPLOY_USER and SSH_KEY_PATH must be set for RemoteSsh mode."
    }

    if (-not (Test-Path $script:sshKey)) {
        throw "SSH_KEY_PATH does not point to an existing key file."
    }

    if (-not $DryRun -and -not (Test-TcpPort -TargetHost $deployHost -Port $script:sshPort)) {
        throw ("TCP connectivity check failed for remote SSH port {0}." -f $script:sshPort)
    }

    $script:sshTarget = "${deployUser}@${deployHost}"
    Write-Host ("Remote SSH target ready (port {0})." -f $script:sshPort)
}
elseif (-not $DryRun) {
    foreach ($containerName in @($PostgresContainer, $MongoContainer)) {
        $running = & docker ps --filter ("name=^{0}$" -f $containerName) --format "{{.Names}}" 2>$null
        if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($running)) {
            throw ("Local Docker container '{0}' is not running. Start Docker Desktop and run infrastructure\scripts\dev-up.ps1 first." -f $containerName)
        }
    }
}

# ---------------------------------------------------------------------------
# 2. Thực thi bootstrap-eye-clinic.sql trên PostgreSQL
# ---------------------------------------------------------------------------
Write-Host ("Step 1/3: Applying PostgreSQL bootstrap ({0} -> {1}/{2})..." -f [System.IO.Path]::GetFileName($sqlBootstrapPath), $PostgresContainer, $PostgresDatabase)
if (-not $DryRun) {
    if ($resolvedMode -eq "RemoteSsh") {
        $sqlBytes = [System.IO.File]::ReadAllBytes($sqlBootstrapPath)
        $sqlBase64 = [Convert]::ToBase64String($sqlBytes)
        $pgRemoteCmd = "set -o pipefail; tr -cd A-Za-z0-9+/= | base64 -d | docker exec -i '$PostgresContainer' psql -v ON_ERROR_STOP=1 -U '$PostgresUser' -d '$PostgresDatabase'"
        $sqlBase64 | & ssh -p $script:sshPort -i $script:sshKey -o BatchMode=yes -o ConnectTimeout=15 -o StrictHostKeyChecking=accept-new $script:sshTarget $pgRemoteCmd
        if ($LASTEXITCODE -ne 0) {
            throw "Remote SSH PostgreSQL bootstrap failed."
        }
    }
    else {
        $containerSqlPath = "/tmp/bootstrap-eye-clinic.sql"
        try {
            & docker cp $sqlBootstrapPath ("{0}:{1}" -f $PostgresContainer, $containerSqlPath)
            if ($LASTEXITCODE -ne 0) {
                throw "Failed to copy SQL bootstrap into local container $PostgresContainer."
            }

            & docker exec $PostgresContainer psql -v ON_ERROR_STOP=1 -U $PostgresUser -d $PostgresDatabase -f $containerSqlPath
            if ($LASTEXITCODE -ne 0) {
                throw "Local Docker PostgreSQL bootstrap failed."
            }
        }
        finally {
            & docker exec $PostgresContainer rm -f $containerSqlPath 2>$null
        }
    }
}

# ---------------------------------------------------------------------------
# 3. Thực thi bootstrap-eye-clinic-mongo.js trên MongoDB
# ---------------------------------------------------------------------------
Write-Host ("Step 2/3: Applying MongoDB CMS bootstrap ({0} -> {1}/{2})..." -f [System.IO.Path]::GetFileName($mongoBootstrapPath), $MongoContainer, $MongoDatabase)
if (-not $DryRun) {
    if ($resolvedMode -eq "RemoteSsh") {
        $mongoBytes = [System.IO.File]::ReadAllBytes($mongoBootstrapPath)
        $mongoBase64 = [Convert]::ToBase64String($mongoBytes)

        $mongoWrapper = @'
set -eu
tmp="/tmp/bootstrap_eye_clinic_mongo_$$.js"
cleanup() {
  rm -f "$tmp"
  docker exec '__MONGO_CONTAINER__' rm -f /tmp/bootstrap-eye-clinic-mongo.js >/dev/null 2>&1 || true
}
trap cleanup EXIT
tr -cd 'A-Za-z0-9+/=' | base64 -d > "$tmp"
docker cp "$tmp" '__MONGO_CONTAINER__:/tmp/bootstrap-eye-clinic-mongo.js'
docker exec '__MONGO_CONTAINER__' sh -eu -c '
  if [ -n "${MONGO_INITDB_ROOT_USERNAME:-}" ]; then
    mongosh --quiet --username "$MONGO_INITDB_ROOT_USERNAME" --password "$MONGO_INITDB_ROOT_PASSWORD" --authenticationDatabase admin "$1" --file /tmp/bootstrap-eye-clinic-mongo.js
  else
    mongosh --quiet "$1" --file /tmp/bootstrap-eye-clinic-mongo.js
  fi
' _ '__MONGO_DB__' < /dev/null
'@
        $mongoWrapper = $mongoWrapper.
            Replace('__MONGO_CONTAINER__', $MongoContainer).
            Replace('__MONGO_DB__', $MongoDatabase)

        Invoke-RemoteShellScript -ShellScript $mongoWrapper -StdinPayload $mongoBase64 -Label "MongoDB CMS bootstrap"
    }
    else {
        $containerMongoPath = "/tmp/bootstrap-eye-clinic-mongo.js"
        try {
            & docker cp $mongoBootstrapPath ("{0}:{1}" -f $MongoContainer, $containerMongoPath)
            if ($LASTEXITCODE -ne 0) {
                throw "Failed to copy MongoDB bootstrap into local container $MongoContainer."
            }

            $localMongoCmd = 'if [ -n "${MONGO_INITDB_ROOT_USERNAME:-}" ]; then mongosh --quiet --username "$MONGO_INITDB_ROOT_USERNAME" --password "$MONGO_INITDB_ROOT_PASSWORD" --authenticationDatabase admin "$1" --file /tmp/bootstrap-eye-clinic-mongo.js; else mongosh --quiet "$1" --file /tmp/bootstrap-eye-clinic-mongo.js; fi'
            & docker exec $MongoContainer sh -eu -c $localMongoCmd _ $MongoDatabase
            if ($LASTEXITCODE -ne 0) {
                throw "Local Docker MongoDB bootstrap failed."
            }
        }
        finally {
            & docker exec $MongoContainer rm -f $containerMongoPath 2>$null
        }
    }
}

# ---------------------------------------------------------------------------
# 4. Dọn cache Redis (FLUSHDB) để xóa ánh xạ tên miền/tenant cũ
# ---------------------------------------------------------------------------
if ($SkipRedisFlush) {
    Write-Host "Step 3/3: Skipping Redis FLUSHDB (-SkipRedisFlush set)."
}
else {
    Write-Host ("Step 3/3: Flushing Redis cache ({0} FLUSHDB)..." -f $RedisContainer)
    if (-not $DryRun) {
        if ($resolvedMode -eq "RemoteSsh") {
            $redisWrapper = @'
set -eu
docker exec '__REDIS_CONTAINER__' sh -eu -c '
  if [ -n "${REDIS_PASSWORD:-}" ]; then
    redis-cli -a "$REDIS_PASSWORD" --no-auth-warning FLUSHDB
  else
    redis-cli FLUSHDB
  fi
' < /dev/null
'@
            $redisWrapper = $redisWrapper.Replace('__REDIS_CONTAINER__', $RedisContainer)
            Invoke-RemoteShellScript -ShellScript $redisWrapper -Label "Redis FLUSHDB"
        }
        else {
            $redisRunning = & docker ps --filter ("name=^{0}$" -f $RedisContainer) --format "{{.Names}}" 2>$null
            if ($LASTEXITCODE -eq 0 -and (-not [string]::IsNullOrWhiteSpace($redisRunning))) {
                $localRedisCmd = 'if [ -n "${REDIS_PASSWORD:-}" ]; then redis-cli -a "$REDIS_PASSWORD" --no-auth-warning FLUSHDB; else redis-cli FLUSHDB; fi'
                & docker exec $RedisContainer sh -eu -c $localRedisCmd
                if ($LASTEXITCODE -ne 0) {
                    throw "Local Docker Redis FLUSHDB failed."
                }
            }
            else {
                Write-Host ("Warning: Local Redis container '{0}' is not running; skipped FLUSHDB." -f $RedisContainer)
            }
        }
    }
}

if ($DryRun) {
    Write-Host "DRY RUN COMPLETE: Eye Clinic PostgreSQL, MongoDB and Redis seed plan verified."
}
else {
    Write-Host "EYE CLINIC SEED COMPLETE: Phong Kham Chuyen Khoa Mat Anh Sang (e1e00001-2026-4000-8000-000000000001) ready."
}
