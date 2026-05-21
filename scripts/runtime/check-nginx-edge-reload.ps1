param(
    [switch]$Apply,
    [switch]$Strict,
    [string]$Mode = $env:ACME_NGINX_RELOAD_MODE,
    [string]$NginxContainer = $env:ACME_NGINX_CONTAINER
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

if ([string]::IsNullOrWhiteSpace($Mode)) {
    $Mode = "auto"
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

function Get-ContainerNameStatus {
    param([string]$Value)

    if ([string]::IsNullOrWhiteSpace($Value)) {
        return "SKIPPED"
    }

    if ($Value -like "<*>") {
        return "PLACEHOLDER"
    }

    if ($Value -notmatch "^[A-Za-z0-9][A-Za-z0-9_.-]{0,127}$") {
        return "INVALID"
    }

    return "PRESENT"
}

function Get-ModeStatus {
    param([string]$Value)

    if ($Value -in @("auto", "system", "docker")) {
        return "PRESENT"
    }

    return "INVALID"
}

function ConvertTo-SingleQuotedShell {
    param([string]$Value)
    if ($null -eq $Value) {
        return "''"
    }

    return "'" + $Value.Replace("'", "'\''") + "'"
}

Write-Host "Nginx edge reload readiness: REQUIRED"
Write-Host ("Nginx edge reload apply: {0}" -f $(if ($Apply) { "REQUESTED" } else { "DRY_RUN" }))

$checks = [ordered]@{
    "DEPLOY_HOST" = Get-EnvStatus "DEPLOY_HOST"
    "DEPLOY_USER" = Get-EnvStatus "DEPLOY_USER"
    "SSH_KEY_PATH" = Get-EnvStatus "SSH_KEY_PATH"
    "Nginx reload mode" = Get-ModeStatus $Mode
    "Nginx container name" = Get-ContainerNameStatus $NginxContainer
}

foreach ($entry in $checks.GetEnumerator()) {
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
selected_mode=""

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
  [ -n "$NGINX_CONTAINER" ] && docker inspect "$NGINX_CONTAINER" >/dev/null 2>&1
}

system_nginx_present() {
  command -v nginx >/dev/null 2>&1
}

select_mode() {
  if [ "$MODE" = "docker" ]; then
    selected_mode="docker"
    return
  fi

  if [ "$MODE" = "system" ]; then
    selected_mode="system"
    return
  fi

  if container_exists; then
    selected_mode="docker"
    return
  fi

  if system_nginx_present; then
    selected_mode="system"
    return
  fi

  selected_mode="missing"
}

run_system_nginx_test() {
  if nginx -t >/dev/null 2>&1; then
    return 0
  fi

  if command -v sudo >/dev/null 2>&1 && sudo -n nginx -t >/dev/null 2>&1; then
    return 0
  fi

  return 1
}

reload_system_nginx() {
  if command -v systemctl >/dev/null 2>&1 && systemctl reload nginx >/dev/null 2>&1; then
    return 0
  fi

  if command -v sudo >/dev/null 2>&1 && sudo -n systemctl reload nginx >/dev/null 2>&1; then
    return 0
  fi

  if nginx -s reload >/dev/null 2>&1; then
    return 0
  fi

  if command -v sudo >/dev/null 2>&1 && sudo -n nginx -s reload >/dev/null 2>&1; then
    return 0
  fi

  return 1
}

select_mode

case "$selected_mode" in
  docker)
    mark "Nginx edge mode selected" "PRESENT"
    mark "Nginx docker container" "$(container_exists && echo PRESENT || echo MISSING)"
    if container_exists; then
      mark "Nginx docker config test" "$(docker exec "$NGINX_CONTAINER" nginx -t >/dev/null 2>&1 && echo PASS || echo FAIL)"
      if [ "$APPLY" = "1" ] && [ "$has_failure" -eq 0 ]; then
        mark "Nginx docker reload" "$(docker exec "$NGINX_CONTAINER" nginx -s reload >/dev/null 2>&1 && echo PASS || echo FAIL)"
      else
        mark "Nginx docker reload" "DRY_RUN"
      fi
    fi
    ;;
  system)
    mark "Nginx edge mode selected" "PRESENT"
    mark "Nginx system binary" "$(system_nginx_present && echo PRESENT || echo MISSING)"
    if system_nginx_present; then
      mark "Nginx system config test" "$(run_system_nginx_test && echo PASS || echo FAIL)"
      if [ "$APPLY" = "1" ] && [ "$has_failure" -eq 0 ]; then
        mark "Nginx system reload" "$(reload_system_nginx && echo PASS || echo FAIL)"
      else
        mark "Nginx system reload" "DRY_RUN"
      fi
    fi
    ;;
  *)
    mark "Nginx edge mode selected" "MISSING"
    ;;
esac

if [ "$STRICT" = "1" ] && [ "$has_failure" -ne 0 ]; then
  exit 1
fi
'@

$encodedRemoteScript = [Convert]::ToBase64String([System.Text.Encoding]::UTF8.GetBytes($remoteScript))
$sshTarget = "{0}@{1}" -f $env:DEPLOY_USER, $env:DEPLOY_HOST
$remoteEnv = @(
    "MODE=$(ConvertTo-SingleQuotedShell $Mode)",
    "NGINX_CONTAINER=$(ConvertTo-SingleQuotedShell $NginxContainer)",
    "APPLY=$(if ($Apply) { "'1'" } else { "'0'" })",
    "STRICT=$(if ($Strict) { "'1'" } else { "'0'" })"
) -join " "

$remoteCommand = "$remoteEnv bash -lc 'printf %s $encodedRemoteScript | base64 -d | bash'"
& ssh -i $env:SSH_KEY_PATH -o BatchMode=yes -o StrictHostKeyChecking=accept-new $sshTarget $remoteCommand
exit $LASTEXITCODE
