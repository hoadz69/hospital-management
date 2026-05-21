param(
    [switch]$Apply,
    [switch]$Strict,
    [string]$TenantContainer = "clinic-saas-tenant-service-smoke",
    [string]$ReverseProxyContainer = "clinic-saas-acme-reverse-proxy-smoke",
    [string]$DockerNetwork = "clinic-saas-network",
    [string]$ChallengeVolume = "acme-challenges",
    [string]$ChallengeHostPath,
    [string]$StoreVolume = "ssl-store",
    [string]$ChallengeRootPath = "/var/www/acme-challenges",
    [string]$StoreRootPath = "/var/lib/clinic-saas/ssl-store",
    [string]$NginxImage = "nginx:1.27-alpine"
)

$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$deployLocal = Join-Path $repoRoot "deploy.local.ps1"
$hasFailure = $false

if (Test-Path $deployLocal) {
    . $deployLocal
    Write-Host "deploy.local.ps1: LOADED"
}
else {
    Write-Host "deploy.local.ps1: MISSING"
}

if ([string]::IsNullOrWhiteSpace($ChallengeHostPath)) {
    $ChallengeHostPath = $env:ACME_CHALLENGE_HOST_PATH
}

function Write-Status {
    param(
        [string]$Name,
        [string]$Status
    )

    Write-Host ("{0}: {1}" -f $Name, $Status)
    return $Status -in @("PRESENT", "PASS", "SKIPPED", "DRY_RUN")
}

function Get-EnvStatus {
    param([string]$Name)

    $value = [Environment]::GetEnvironmentVariable($Name)
    if ([string]::IsNullOrWhiteSpace($value)) {
        return "MISSING"
    }

    if ($value -like "<*>") {
        return "PLACEHOLDER"
    }

    return "PRESENT"
}

function Get-NameStatus {
    param([string]$Value)

    if ([string]::IsNullOrWhiteSpace($Value)) {
        return "MISSING"
    }

    if ($Value -notmatch "^[A-Za-z0-9][A-Za-z0-9_.-]{0,127}$") {
        return "INVALID"
    }

    return "PRESENT"
}

function Get-UnixPathStatus {
    param([string]$Value)

    if ([string]::IsNullOrWhiteSpace($Value)) {
        return "MISSING"
    }

    if ($Value -notmatch "^/[A-Za-z0-9._/-]+$") {
        return "INVALID"
    }

    return "PRESENT"
}

function ConvertTo-SingleQuotedShell {
    param([string]$Value)
    return "'" + $Value.Replace("'", "'\''") + "'"
}

$localChecks = [ordered]@{
    "DEPLOY_HOST" = Get-EnvStatus "DEPLOY_HOST"
    "DEPLOY_USER" = Get-EnvStatus "DEPLOY_USER"
    "SSH_KEY_PATH" = Get-EnvStatus "SSH_KEY_PATH"
    "Tenant container name" = Get-NameStatus $TenantContainer
    "Reverse proxy container name" = Get-NameStatus $ReverseProxyContainer
    "Docker network name" = Get-NameStatus $DockerNetwork
    "Challenge volume name" = Get-NameStatus $ChallengeVolume
    "Store volume name" = Get-NameStatus $StoreVolume
    "Challenge root path" = Get-UnixPathStatus $ChallengeRootPath
    "Store root path" = Get-UnixPathStatus $StoreRootPath
}

if (-not [string]::IsNullOrWhiteSpace($ChallengeHostPath)) {
    $localChecks["Challenge host path"] = Get-UnixPathStatus $ChallengeHostPath
}

foreach ($entry in $localChecks.GetEnumerator()) {
    if (-not (Write-Status $entry.Key $entry.Value)) {
        $hasFailure = $true
    }
}

if ($hasFailure) {
    if ($Strict) {
        exit 1
    }

    exit 0
}

$remoteScript = @'
set -euo pipefail

has_failure=0

status() {
  printf '%s: %s\n' "$1" "$2"
}

mark() {
  local label="$1"
  local value="$2"
  status "$label" "$value"
  case "$value" in
    PRESENT|PASS|SKIPPED|DRY_RUN) ;;
    *) has_failure=1 ;;
  esac
}

container_exists() {
  docker inspect "$1" >/dev/null 2>&1
}

mount_present() {
  local container="$1"
  local destination="$2"
  local rw="$3"
  docker inspect --format '{{range .Mounts}}{{.Destination}} {{.RW}}{{println}}{{end}}' "$container" 2>/dev/null | awk -v dest="$destination" -v rw="$rw" '$1 == dest && $2 == rw { found = 1 } END { exit found ? 0 : 1 }'
}

network_exists() {
  docker network inspect "$1" >/dev/null 2>&1
}

volume_exists() {
  docker volume inspect "$1" >/dev/null 2>&1
}

get_app_source() {
  docker inspect --format '{{range .Mounts}}{{if eq .Destination "/app"}}{{.Source}}{{end}}{{end}}' "$TENANT_CONTAINER"
}

get_host_binding() {
  docker inspect --format '{{with index .NetworkSettings.Ports "8080/tcp"}}{{with index . 0}}{{.HostIp}}:{{.HostPort}}{{end}}{{end}}' "$TENANT_CONTAINER"
}

write_reverse_proxy_config() {
  local config_dir="/tmp/clinic-saas-acme-nginx"
  mkdir -p "$config_dir"
  cat > "$config_dir/default.conf" <<'NGINX'
server {
  listen 80;
  server_name _;

  location = /healthz {
    access_log off;
    return 200 "ok\n";
    add_header Content-Type text/plain;
  }

  location ^~ /.well-known/acme-challenge/ {
    default_type text/plain;
    root /var/www/acme-challenges;
    try_files $uri =404;
  }
}
NGINX
  printf '%s/default.conf' "$config_dir"
}

apply_mounts() {
  local image
  local app_source
  local host_binding
  local env_file
  local backup
  local port_arg=()

  image="$(docker inspect --format '{{.Config.Image}}' "$TENANT_CONTAINER")"
  app_source="$(get_app_source)"
  host_binding="$(get_host_binding)"
  env_file="$(mktemp)"
  backup="${TENANT_CONTAINER}-pre-acme-$(date +%Y%m%d%H%M%S)"

  if [ -z "$app_source" ]; then
    mark "Tenant Service /app source" "MISSING"
    return 1
  fi

  docker inspect --format '{{range .Config.Env}}{{println .}}{{end}}' "$TENANT_CONTAINER" > "$env_file"
  chmod 600 "$env_file"

  if [ -z "$CHALLENGE_HOST_PATH" ]; then
    docker volume create "$CHALLENGE_VOLUME" >/dev/null
  else
    mkdir -p "$CHALLENGE_HOST_PATH"
  fi
  docker volume create "$STORE_VOLUME" >/dev/null

  if [ -n "$host_binding" ]; then
    port_arg=(-p "${host_binding}:8080")
  fi

  docker stop "$TENANT_CONTAINER" >/dev/null
  docker rename "$TENANT_CONTAINER" "$backup"

  if ! docker run -d \
      --name "$TENANT_CONTAINER" \
      --network "$DOCKER_NETWORK" \
      --env-file "$env_file" \
      --mount "type=bind,source=$app_source,target=/app,readonly" \
      --mount "$CHALLENGE_MOUNT" \
      --mount "type=volume,source=$STORE_VOLUME,target=$STORE_ROOT_PATH" \
      "${port_arg[@]}" \
      -w /app \
      "$image" \
      dotnet TenantService.Api.dll >/dev/null; then
    docker rm -f "$TENANT_CONTAINER" >/dev/null 2>&1 || true
    docker rename "$backup" "$TENANT_CONTAINER" >/dev/null
    docker start "$TENANT_CONTAINER" >/dev/null
    rm -f "$env_file"
    mark "Tenant Service recreate" "FAIL"
    return 1
  fi

  sleep 3
  if [ "$(docker inspect --format '{{.State.Running}}' "$TENANT_CONTAINER" 2>/dev/null || echo false)" != "true" ]; then
    docker rm -f "$TENANT_CONTAINER" >/dev/null 2>&1 || true
    docker rename "$backup" "$TENANT_CONTAINER" >/dev/null
    docker start "$TENANT_CONTAINER" >/dev/null
    rm -f "$env_file"
    mark "Tenant Service running after recreate" "FAIL"
    return 1
  fi

  docker rm -f "$backup" >/dev/null
  rm -f "$env_file"
  mark "Tenant Service recreate" "PASS"
}

apply_reverse_proxy() {
  local config_path

  config_path="$(write_reverse_proxy_config)"
  if [ -z "$CHALLENGE_HOST_PATH" ]; then
    docker volume create "$CHALLENGE_VOLUME" >/dev/null
  else
    mkdir -p "$CHALLENGE_HOST_PATH"
  fi

  if container_exists "$REVERSE_PROXY_CONTAINER"; then
    docker rm -f "$REVERSE_PROXY_CONTAINER" >/dev/null
  fi

  if docker run -d \
      --name "$REVERSE_PROXY_CONTAINER" \
      --network "$DOCKER_NETWORK" \
      --mount "type=bind,source=$config_path,target=/etc/nginx/conf.d/default.conf,readonly" \
      --mount "$CHALLENGE_READER_MOUNT" \
      "$NGINX_IMAGE" >/dev/null; then
    mark "Reverse proxy recreate" "PASS"
  else
    mark "Reverse proxy recreate" "FAIL"
    return 1
  fi
}

if [ -n "$CHALLENGE_HOST_PATH" ]; then
  CHALLENGE_MOUNT="type=bind,source=$CHALLENGE_HOST_PATH,target=$CHALLENGE_ROOT_PATH"
  CHALLENGE_READER_MOUNT="type=bind,source=$CHALLENGE_HOST_PATH,target=$CHALLENGE_ROOT_PATH,readonly"
else
  CHALLENGE_MOUNT="type=volume,source=$CHALLENGE_VOLUME,target=$CHALLENGE_ROOT_PATH"
  CHALLENGE_READER_MOUNT="type=volume,source=$CHALLENGE_VOLUME,target=$CHALLENGE_ROOT_PATH,readonly"
fi

audit_state() {
mark "Docker network" "$(network_exists "$DOCKER_NETWORK" && echo PRESENT || echo MISSING)"
  mark "Tenant Service container" "$(container_exists "$TENANT_CONTAINER" && echo PRESENT || echo MISSING)"

  if container_exists "$TENANT_CONTAINER"; then
    mark "Tenant Service /app mount" "$(mount_present "$TENANT_CONTAINER" "/app" "false" && echo PRESENT || echo MISSING)"
    mark "Tenant Service challenge writer mount" "$(mount_present "$TENANT_CONTAINER" "$CHALLENGE_ROOT_PATH" "true" && echo PRESENT || echo MISSING)"
    mark "Tenant Service certificate store writer mount" "$(mount_present "$TENANT_CONTAINER" "$STORE_ROOT_PATH" "true" && echo PRESENT || echo MISSING)"
  fi

  mark "Reverse proxy container" "$(container_exists "$REVERSE_PROXY_CONTAINER" && echo PRESENT || echo MISSING)"
  if container_exists "$REVERSE_PROXY_CONTAINER"; then
    mark "Reverse proxy challenge reader mount" "$(mount_present "$REVERSE_PROXY_CONTAINER" "$CHALLENGE_ROOT_PATH" "false" && echo PRESENT || echo MISSING)"
  fi
}

audit_state

if [ "$APPLY" != "1" ]; then
  mark "Apply mode" "DRY_RUN"
else
  if [ "$has_failure" -eq 0 ] || container_exists "$TENANT_CONTAINER"; then
    apply_mounts || true
    apply_reverse_proxy || true
    has_failure=0
    audit_state
  fi
fi

if [ "$STRICT" = "1" ] && [ "$has_failure" -ne 0 ]; then
  exit 1
fi
'@

$encodedRemoteScript = [Convert]::ToBase64String([System.Text.Encoding]::UTF8.GetBytes($remoteScript))
$sshTarget = "{0}@{1}" -f $env:DEPLOY_USER, $env:DEPLOY_HOST
$remoteEnv = @(
    "TENANT_CONTAINER=$(ConvertTo-SingleQuotedShell $TenantContainer)",
    "REVERSE_PROXY_CONTAINER=$(ConvertTo-SingleQuotedShell $ReverseProxyContainer)",
    "DOCKER_NETWORK=$(ConvertTo-SingleQuotedShell $DockerNetwork)",
    "CHALLENGE_VOLUME=$(ConvertTo-SingleQuotedShell $ChallengeVolume)",
    "CHALLENGE_HOST_PATH=$(ConvertTo-SingleQuotedShell $ChallengeHostPath)",
    "STORE_VOLUME=$(ConvertTo-SingleQuotedShell $StoreVolume)",
    "CHALLENGE_ROOT_PATH=$(ConvertTo-SingleQuotedShell $ChallengeRootPath)",
    "STORE_ROOT_PATH=$(ConvertTo-SingleQuotedShell $StoreRootPath)",
    "NGINX_IMAGE=$(ConvertTo-SingleQuotedShell $NginxImage)",
    "APPLY=$(if ($Apply) { "'1'" } else { "'0'" })",
    "STRICT=$(if ($Strict) { "'1'" } else { "'0'" })"
) -join " "

$remoteCommand = "$remoteEnv bash -lc 'printf %s $encodedRemoteScript | base64 -d | bash'"
& ssh -i $env:SSH_KEY_PATH -o BatchMode=yes -o StrictHostKeyChecking=accept-new $sshTarget $remoteCommand
exit $LASTEXITCODE
