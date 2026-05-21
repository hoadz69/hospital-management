param(
    [switch]$Strict,
    [switch]$SkipSsh,
    [string]$TenantContainer = $env:ACME_TENANT_SERVICE_CONTAINER,
    [string]$AccountKeyPath = $env:SslCertificateIssuer__AcmeAccountKeyPath,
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

if ([string]::IsNullOrWhiteSpace($AccountKeyPath)) {
    $AccountKeyPath = $env:SslCertificateIssuer__AcmeAccountKeyPath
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

    if ($Value -like "<*>") {
        return "PLACEHOLDER"
    }

    if ($Value -notmatch "^/[A-Za-z0-9._/-]+$") {
        return "INVALID"
    }

    $segments = $Value.Split("/", [System.StringSplitOptions]::RemoveEmptyEntries)
    foreach ($segment in $segments) {
        if ($segment -eq "." -or $segment -eq "..") {
            return "INVALID"
        }
    }

    return "PRESENT"
}

function Test-PathUnderRoot {
    param(
        [string]$Path,
        [string]$Root
    )

    $normalizedRoot = $Root.TrimEnd("/")
    return $Path -eq $normalizedRoot -or $Path.StartsWith($normalizedRoot + "/", [StringComparison]::Ordinal)
}

function Get-ParentPath {
    param([string]$Path)

    $lastSlash = $Path.LastIndexOf("/")
    if ($lastSlash -le 0) {
        return ""
    }

    return $Path.Substring(0, $lastSlash)
}

function Invoke-RemoteDockerCheck {
    param([string]$Command)

    & ssh -i $env:SSH_KEY_PATH -o BatchMode=yes -o StrictHostKeyChecking=accept-new "$($env:DEPLOY_USER)@$($env:DEPLOY_HOST)" $Command *> $null
    return $LASTEXITCODE -eq 0
}

Write-Host "ACME account key path readiness: REQUIRED"
Write-Host "ACME account key material generation: SKIPPED"

$checks = [ordered]@{
    "DEPLOY_HOST" = Get-EnvStatus "DEPLOY_HOST"
    "DEPLOY_USER" = Get-EnvStatus "DEPLOY_USER"
    "SSH_KEY_PATH" = Get-EnvStatus "SSH_KEY_PATH"
    "ACME_TENANT_SERVICE_CONTAINER" = Get-ContainerNameStatus $TenantContainer
    "ACME account key path" = Get-UnixPathStatus $AccountKeyPath
    "ACME certificate store root path" = Get-UnixPathStatus $StoreRootPath
}

foreach ($entry in $checks.GetEnumerator()) {
    if (-not (Write-Status $entry.Key $entry.Value)) {
        $hasFailure = $true
    }
}

if (-not $hasFailure) {
    $isUnderStoreRoot = Test-PathUnderRoot $AccountKeyPath $StoreRootPath
    if (-not (Write-Status "ACME account key path under store root" $(if ($isUnderStoreRoot) { "PASS" } else { "FAIL" }))) {
        $hasFailure = $true
    }
}

if ($SkipSsh) {
    Write-Status "ACME account key path ssh checks" "SKIPPED" | Out-Null
}
elseif (-not $hasFailure) {
    $accountKeyParent = Get-ParentPath $AccountKeyPath
    $probeName = "codex-acme-account-key-probe-$([Guid]::NewGuid().ToString("N")).tmp"
    $probePath = "$accountKeyParent/$probeName"
    $probeCommand = "docker exec $TenantContainer sh -lc 'mkdir -p $accountKeyParent && test -w $accountKeyParent && printf probe > $probePath && rm -f $probePath'"
    $probeOk = Invoke-RemoteDockerCheck $probeCommand

    if (-not (Write-Status "ACME account key parent writable probe" $(if ($probeOk) { "PASS" } else { "FAIL" }))) {
        $hasFailure = $true
    }
}

if ($Strict -and $hasFailure) {
    exit 1
}
