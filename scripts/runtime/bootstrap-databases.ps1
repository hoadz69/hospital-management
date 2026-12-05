param(
    [ValidateSet("All", "Mongo", "Postgres")]
    [string]$Target = "All",
    [string]$NetworkName = "clinic-saas-network",
    [string]$MongoContainer = "clinic-saas-mongodb",
    [string]$MongoDatabase = "clinic_saas_cms_dev",
    [string]$MongoUser = "clinic_dev",
    [string]$MongoPasswordEnv = "CLINICSAAS_MONGO_PASSWORD",
    [string]$PostgresContainer = "clinic-saas-postgres",
    [string]$PostgresDatabase = "clinic_saas_dev",
    [string]$PostgresUser = "clinic_dev",
    [string]$PostgresPasswordEnv = "CLINICSAAS_POSTGRES_PASSWORD",
    [switch]$NoUpdateDeployLocal
)

$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$deployLocal = Join-Path $repoRoot "deploy.local.ps1"

if (Test-Path $deployLocal) {
    . $deployLocal
    Write-Host "deploy.local.ps1: LOADED"
}
else {
    throw "deploy.local.ps1 is required for server bootstrap."
}

$sshKey = [Environment]::GetEnvironmentVariable("SSH_KEY_PATH")
$deployHost = [Environment]::GetEnvironmentVariable("DEPLOY_HOST")
$deployUser = [Environment]::GetEnvironmentVariable("DEPLOY_USER")
$rawSshPort = [Environment]::GetEnvironmentVariable("SSH_PORT")
$sshPort = 22

if (-not [string]::IsNullOrWhiteSpace($rawSshPort)) {
    $parsedPort = 0
    if (-not [int]::TryParse($rawSshPort.Trim(), [ref]$parsedPort) -or $parsedPort -lt 1 -or $parsedPort -gt 65535) {
        throw "SSH_PORT must be a valid TCP port between 1 and 65535."
    }

    $sshPort = $parsedPort
}

if ([string]::IsNullOrWhiteSpace($sshKey) -or [string]::IsNullOrWhiteSpace($deployHost) -or [string]::IsNullOrWhiteSpace($deployUser)) {
    throw "DEPLOY_HOST, DEPLOY_USER and SSH_KEY_PATH must be set in deploy.local.ps1 or the current shell."
}

if (-not (Test-Path $sshKey)) {
    throw "SSH key path does not exist."
}

$sshTcpClient = [System.Net.Sockets.TcpClient]::new()
try {
    $connect = $sshTcpClient.BeginConnect($deployHost, $sshPort, $null, $null)
    if (-not $connect.AsyncWaitHandle.WaitOne(5000)) {
        throw ("TCP check failed for SSH port {0}." -f $sshPort)
    }

    $sshTcpClient.EndConnect($connect)
}
finally {
    $sshTcpClient.Close()
}

$postgresPassword = [Environment]::GetEnvironmentVariable($PostgresPasswordEnv)
if ([string]::IsNullOrWhiteSpace($postgresPassword)) {
    $postgresPassword = "clinic_dev_password"
}

$mongoPassword = [Environment]::GetEnvironmentVariable($MongoPasswordEnv)
if ([string]::IsNullOrWhiteSpace($mongoPassword)) {
    $mongoPassword = "clinic_dev_password"
}

$mongoUrl = "mongodb://${MongoUser}:${mongoPassword}@${MongoContainer}:27017/?authSource=admin"

$remoteScript = @'
set -eu

TARGET="__TARGET__"
NETWORK_NAME="__NETWORK_NAME__"
MONGO_CONTAINER="__MONGO_CONTAINER__"
MONGO_DATABASE="__MONGO_DATABASE__"
MONGO_USER="__MONGO_USER__"
MONGO_PASSWORD="__MONGO_PASSWORD__"
POSTGRES_CONTAINER="__POSTGRES_CONTAINER__"
POSTGRES_DATABASE="__POSTGRES_DATABASE__"
POSTGRES_USER="__POSTGRES_USER__"
POSTGRES_PASSWORD="__POSTGRES_PASSWORD__"

docker network inspect "$NETWORK_NAME" >/dev/null 2>&1 || docker network create "$NETWORK_NAME" >/dev/null

if [ "$TARGET" = "All" ] || [ "$TARGET" = "Mongo" ]; then
  if docker ps -a --format '{{.Names}}' | grep -Fx "$MONGO_CONTAINER" >/dev/null; then
    docker start "$MONGO_CONTAINER" >/dev/null
    EXISTING_MONGO_USER="$(docker exec "$MONGO_CONTAINER" sh -lc 'printenv MONGO_INITDB_ROOT_USERNAME 2>/dev/null || true')"
    EXISTING_MONGO_PASSWORD="$(docker exec "$MONGO_CONTAINER" sh -lc 'printenv MONGO_INITDB_ROOT_PASSWORD 2>/dev/null || true')"
    if [ -n "$EXISTING_MONGO_USER" ]; then MONGO_USER="$EXISTING_MONGO_USER"; fi
    if [ -n "$EXISTING_MONGO_PASSWORD" ]; then MONGO_PASSWORD="$EXISTING_MONGO_PASSWORD"; fi
  else
    docker volume create "${MONGO_CONTAINER}-data" >/dev/null
    docker run -d \
      --name "$MONGO_CONTAINER" \
      --network "$NETWORK_NAME" \
      --restart unless-stopped \
      -e MONGO_INITDB_ROOT_USERNAME="$MONGO_USER" \
      -e MONGO_INITDB_ROOT_PASSWORD="$MONGO_PASSWORD" \
      -e MONGO_INITDB_DATABASE="$MONGO_DATABASE" \
      -v "${MONGO_CONTAINER}-data:/data/db" \
      mongo:7 >/dev/null
  fi

  docker exec "$MONGO_CONTAINER" mongosh --quiet -u "$MONGO_USER" -p "$MONGO_PASSWORD" --authenticationDatabase admin --eval "const cms = db.getSiblingDB('$MONGO_DATABASE'); const ensure = (name) => { if (!cms.getCollectionNames().includes(name)) { cms.createCollection(name); } }; ensure('website_settings'); cms.website_settings.createIndex({ tenant_id: 1 }, { unique: true }); cms.website_settings.createIndex({ tenant_id: 1, updated_at_utc: -1 }); ensure('website_sliders'); cms.website_sliders.createIndex({ tenant_id: 1, order: 1 }); cms.website_sliders.createIndex({ tenant_id: 1, slide_id: 1 }, { unique: true }); ensure('website_pages'); cms.website_pages.createIndex({ tenant_id: 1, page_key: 1 }, { unique: true }); cms.website_pages.createIndex({ tenant_id: 1, last_modified_at_utc: -1 }); ensure('website_publish_history'); cms.website_publish_history.createIndex({ tenant_id: 1, published_at_utc: -1 }); cms.website_publish_history.createIndex({ tenant_id: 1, version: 1 }, { unique: true });" >/dev/null
fi

if [ "$TARGET" = "All" ] || [ "$TARGET" = "Postgres" ]; then
  if docker ps -a --format '{{.Names}}' | grep -Fx "$POSTGRES_CONTAINER" >/dev/null; then
    docker start "$POSTGRES_CONTAINER" >/dev/null
  else
    docker volume create "${POSTGRES_CONTAINER}-data" >/dev/null
    docker run -d \
      --name "$POSTGRES_CONTAINER" \
      --network "$NETWORK_NAME" \
      --restart unless-stopped \
      -e POSTGRES_DB="$POSTGRES_DATABASE" \
      -e POSTGRES_USER="$POSTGRES_USER" \
      -e POSTGRES_PASSWORD="$POSTGRES_PASSWORD" \
      -v "${POSTGRES_CONTAINER}-data:/var/lib/postgresql/data" \
      postgres:16-alpine >/dev/null
  fi

  for i in $(seq 1 30); do
    if docker exec "$POSTGRES_CONTAINER" pg_isready -U "$POSTGRES_USER" -d "$POSTGRES_DATABASE" >/dev/null 2>&1; then
      break
    fi
    sleep 1
  done
fi

docker ps --filter "name=$MONGO_CONTAINER" --filter "name=$POSTGRES_CONTAINER" --format '{{.Names}}={{.Status}}'
printf 'MONGO_URL=mongodb://%s:***@%s:27017/?authSource=admin\n' "$MONGO_USER" "$MONGO_CONTAINER"
printf 'MONGO_CONNECTION_B64='
printf 'mongodb://%s:%s@%s:27017/?authSource=admin' "$MONGO_USER" "$MONGO_PASSWORD" "$MONGO_CONTAINER" | base64 | tr -d '\n'
printf '\n'
printf 'MONGO_DATABASE=__MONGO_DATABASE__\n'
printf 'POSTGRES_HOST=__POSTGRES_CONTAINER__\n'
'@

$remoteScript = $remoteScript.TrimStart([char]0xFEFF, "`r", "`n")

$remoteScript = $remoteScript.
    Replace("__TARGET__", $Target).
    Replace("__NETWORK_NAME__", $NetworkName).
    Replace("__MONGO_CONTAINER__", $MongoContainer).
    Replace("__MONGO_DATABASE__", $MongoDatabase).
    Replace("__MONGO_USER__", $MongoUser).
    Replace("__MONGO_PASSWORD__", $mongoPassword).
    Replace("__POSTGRES_CONTAINER__", $PostgresContainer).
    Replace("__POSTGRES_DATABASE__", $PostgresDatabase).
    Replace("__POSTGRES_USER__", $PostgresUser).
    Replace("__POSTGRES_PASSWORD__", $postgresPassword).
    Replace("__MONGO_URL__", $mongoUrl)

$sshTarget = "${deployUser}@${deployHost}"
$encodedRemoteScript = [Convert]::ToBase64String([System.Text.Encoding]::UTF8.GetBytes($remoteScript))
$remoteOutput = & ssh -p $sshPort -i $sshKey -o BatchMode=yes -o ConnectTimeout=15 -o StrictHostKeyChecking=accept-new $sshTarget "printf '%s' '$encodedRemoteScript' | base64 -d | bash" 2>$null

if ($LASTEXITCODE -ne 0) {
    throw "Remote database bootstrap failed."
}

$mongoConnectionLine = $remoteOutput | Where-Object { $_ -like "MONGO_CONNECTION_B64=*" } | Select-Object -First 1
if (-not [string]::IsNullOrWhiteSpace($mongoConnectionLine)) {
    $encodedMongoUrl = $mongoConnectionLine.Substring("MONGO_CONNECTION_B64=".Length)
    $mongoUrl = [System.Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($encodedMongoUrl))
}

if (-not $NoUpdateDeployLocal) {
    $content = Get-Content $deployLocal -Raw
    $updates = [ordered]@{
        "CLINICSAAS_WEBSITE_CMS_MONGODB" = $mongoUrl
        "CLINICSAAS_WEBSITE_CMS_MONGODB_DATABASE" = $MongoDatabase
        "WEBSITE_CMS_URL" = "http://website-cms-service:5010"
        "CLINICSAAS_WEBSITE_CMS_SERVICE_BASE_URL" = "http://website-cms-service:5010"
        "CLINICSAAS_TENANT_SERVICE_BASE_URL" = "http://clinic-saas-tenant-service-smoke:8080"
        "DOMAIN_SERVICE_URL" = "http://domain-service:5020"
    }

    foreach ($entry in $updates.GetEnumerator()) {
        $escapedKey = [regex]::Escape($entry.Key)
        $pattern = "(?m)^\s*(?:if\s*\(-not\s*)?\`$env:${escapedKey}.*$"
        $line = ('$env:{0} = ''{1}''' -f $entry.Key, $entry.Value)
        if ($content -match "(?m)^\s*(?:if\s*\(-not\s*)?\`$env:${escapedKey}") {
            $content = [regex]::Replace($content, $pattern, $line)
        }
        else {
            $content += [Environment]::NewLine + $line
        }
    }

    Set-Content -Path $deployLocal -Value $content -NoNewline
}

$remoteOutput | ForEach-Object {
    if ($_ -match "POSTGRES_PASSWORD|Password=|MONGO_CONNECTION_B64") {
        return
    }
    Write-Host $_
}

Write-Host "deploy.local.ps1: UPDATED"
