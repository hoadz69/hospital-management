param(
    [switch]$Strict,
    [switch]$SkipSsh,
    [switch]$ProbeSharedChallenge,
    [string]$TenantContainer,
    [string]$ReverseProxyContainer,
    [string]$ChallengeRootPath = "/var/www/acme-challenges",
    [string]$StoreRootPath = "/var/lib/clinic-saas/ssl-store"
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

if ([string]::IsNullOrWhiteSpace($TenantContainer)) {
    $TenantContainer = $env:ACME_TENANT_SERVICE_CONTAINER
}

if ([string]::IsNullOrWhiteSpace($ReverseProxyContainer)) {
    $ReverseProxyContainer = $env:ACME_REVERSE_PROXY_CONTAINER
}

function Write-Status {
    param(
        [string]$Name,
        [string]$Status
    )

    Write-Host ("{0}: {1}" -f $Name, $Status)
    return $Status -eq "PRESENT" -or $Status -eq "PASS" -or $Status -eq "SKIPPED"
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
        return "MISSING"
    }

    if ($Value -like "<*>") {
        return "PLACEHOLDER"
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

function Invoke-RemoteDockerCheck {
    param([string]$Command)

    & ssh -i $env:SSH_KEY_PATH -o BatchMode=yes -o StrictHostKeyChecking=accept-new "$($env:DEPLOY_USER)@$($env:DEPLOY_HOST)" $Command *> $null
    return $LASTEXITCODE -eq 0
}

Write-Host "ACME runtime mounts: REQUIRED"

$checks = [ordered]@{
    "DEPLOY_HOST" = Get-EnvStatus "DEPLOY_HOST"
    "DEPLOY_USER" = Get-EnvStatus "DEPLOY_USER"
    "SSH_KEY_PATH" = Get-EnvStatus "SSH_KEY_PATH"
    "ACME_TENANT_SERVICE_CONTAINER" = Get-ContainerNameStatus $TenantContainer
    "ACME_REVERSE_PROXY_CONTAINER" = Get-ContainerNameStatus $ReverseProxyContainer
    "ACME challenge root path" = Get-UnixPathStatus $ChallengeRootPath
    "ACME certificate store root path" = Get-UnixPathStatus $StoreRootPath
}

foreach ($entry in $checks.GetEnumerator()) {
    $ok = Write-Status $entry.Key $entry.Value
    if (-not $ok) {
        $hasFailure = $true
    }
}

if ($SkipSsh) {
    Write-Status "ACME runtime ssh checks" "SKIPPED" | Out-Null
}
elseif (-not $hasFailure) {
    $tenantChallengeWritable = Invoke-RemoteDockerCheck "docker exec $TenantContainer sh -lc 'mkdir -p $ChallengeRootPath/.well-known/acme-challenge && test -w $ChallengeRootPath/.well-known/acme-challenge'"
    if (-not (Write-Status "Tenant Service challenge writer mount" $(if ($tenantChallengeWritable) { "PASS" } else { "FAIL" }))) {
        $hasFailure = $true
    }

    $tenantStoreWritable = Invoke-RemoteDockerCheck "docker exec $TenantContainer sh -lc 'mkdir -p $StoreRootPath && test -w $StoreRootPath'"
    if (-not (Write-Status "Tenant Service certificate store writer mount" $(if ($tenantStoreWritable) { "PASS" } else { "FAIL" }))) {
        $hasFailure = $true
    }

    $proxyChallengeReadable = Invoke-RemoteDockerCheck "docker exec $ReverseProxyContainer sh -lc 'test -r $ChallengeRootPath || test -r $ChallengeRootPath/.well-known/acme-challenge'"
    if (-not (Write-Status "Reverse proxy challenge reader mount" $(if ($proxyChallengeReadable) { "PASS" } else { "FAIL" }))) {
        $hasFailure = $true
    }

    if ($ProbeSharedChallenge -and -not $hasFailure) {
        $probeName = "codex-acme-mount-probe-$([Guid]::NewGuid().ToString("N")).txt"
        $probePath = "$ChallengeRootPath/.well-known/acme-challenge/$probeName"
        $writeProbe = Invoke-RemoteDockerCheck "docker exec $TenantContainer sh -lc 'printf probe > $probePath'"
        $readProbe = Invoke-RemoteDockerCheck "docker exec $ReverseProxyContainer sh -lc 'test -r $probePath'"
        Invoke-RemoteDockerCheck "docker exec $TenantContainer sh -lc 'rm -f $probePath'" | Out-Null

        if (-not (Write-Status "Shared challenge read/write probe" $(if ($writeProbe -and $readProbe) { "PASS" } else { "FAIL" }))) {
            $hasFailure = $true
        }
    }
}

if ($Strict -and $hasFailure) {
    exit 1
}
