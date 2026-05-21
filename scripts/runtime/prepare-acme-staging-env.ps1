param(
    [switch]$Apply,
    [switch]$Strict,
    [string]$AcmeAccountEmail = $env:SslCertificateIssuer__AcmeAccountEmail,
    [string]$TenantId = $env:VITE_CLINIC_TENANT_ID,
    [string]$PublicHost = $env:ACME_HTTP01_PUBLIC_HOST,
    [string]$HostHeader = $env:ACME_HTTP01_HOST_HEADER,
    [string]$AcmeDirectoryUrl = "https://acme-staging-v02.api.letsencrypt.org/directory",
    [string]$AcmeAccountKeyPath = "/var/lib/clinic-saas/ssl-store/acme/account-staging.key",
    [string]$ChallengeRootPath = "/var/www/acme-challenges",
    [string]$StoreRootPath = "/var/lib/clinic-saas/ssl-store",
    [string]$ReferencePrefix = "tenant-domains/ssl",
    [string]$DeployLocalPath
)

$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..")
if ([string]::IsNullOrWhiteSpace($DeployLocalPath)) {
    $DeployLocalPath = Join-Path $repoRoot "deploy.local.ps1"
}

if (Test-Path $DeployLocalPath) {
    . $DeployLocalPath
    Write-Host "deploy.local.ps1: LOADED"
}
else {
    Write-Host "deploy.local.ps1: MISSING"
}

if ([string]::IsNullOrWhiteSpace($AcmeAccountEmail)) {
    $AcmeAccountEmail = $env:SslCertificateIssuer__AcmeAccountEmail
}

if ([string]::IsNullOrWhiteSpace($TenantId)) {
    $TenantId = $env:VITE_CLINIC_TENANT_ID
}

if ([string]::IsNullOrWhiteSpace($PublicHost)) {
    $PublicHost = $env:ACME_HTTP01_PUBLIC_HOST
}

if ([string]::IsNullOrWhiteSpace($HostHeader)) {
    $HostHeader = $env:ACME_HTTP01_HOST_HEADER
}

$hasFailure = $false

function Write-Status {
    param(
        [string]$Name,
        [string]$Status
    )

    Write-Host ("{0}: {1}" -f $Name, $Status)
    return $Status -eq "PRESENT" -or $Status -eq "VALID" -or $Status -eq "SKIPPED"
}

function Get-RequiredTextStatus {
    param([string]$Value)

    if ([string]::IsNullOrWhiteSpace($Value)) {
        return "MISSING"
    }

    if ($Value -like "<*>" -or $Value -match "tenant-demo") {
        return "PLACEHOLDER"
    }

    return "PRESENT"
}

function Get-EmailStatus {
    param([string]$Value)

    $status = Get-RequiredTextStatus $Value
    if ($status -ne "PRESENT") {
        return $status
    }

    if ($Value -notmatch "^[^@\s]+@[^@\s]+\.[^@\s]+$") {
        return "INVALID"
    }

    return "PRESENT"
}

function Get-GuidStatus {
    param([string]$Value)

    $status = Get-RequiredTextStatus $Value
    if ($status -ne "PRESENT") {
        return $status
    }

    $parsed = [Guid]::Empty
    if (-not [Guid]::TryParse($Value, [ref]$parsed) -or $parsed -eq [Guid]::Empty) {
        return "INVALID"
    }

    return "PRESENT"
}

function Get-UriStatus {
    param([string]$Value)

    $status = Get-RequiredTextStatus $Value
    if ($status -ne "PRESENT") {
        return $status
    }

    $uri = $null
    if (-not [Uri]::TryCreate($Value, [UriKind]::Absolute, [ref]$uri)) {
        return "INVALID"
    }

    if ($uri.Scheme -ne [Uri]::UriSchemeHttp -and $uri.Scheme -ne [Uri]::UriSchemeHttps) {
        return "INVALID"
    }

    return "PRESENT"
}

function Get-HostStatus {
    param([string]$Value)

    $status = Get-RequiredTextStatus $Value
    if ($status -ne "PRESENT") {
        return $status
    }

    if ($Value -match "[:/\\]") {
        return "INVALID"
    }

    if ($Value -notmatch "^[A-Za-z0-9][A-Za-z0-9.-]{0,252}$") {
        return "INVALID"
    }

    return "PRESENT"
}

function Get-OptionalHostStatus {
    param([string]$Value)

    if ([string]::IsNullOrWhiteSpace($Value)) {
        return "SKIPPED"
    }

    return Get-HostStatus $Value
}

function Get-UnixPathStatus {
    param([string]$Value)

    $status = Get-RequiredTextStatus $Value
    if ($status -ne "PRESENT") {
        return $status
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

function ConvertTo-PowerShellLiteral {
    param([string]$Value)

    return "'" + $Value.Replace("'", "''") + "'"
}

function Set-EnvLine {
    param(
        [System.Collections.Generic.List[string]]$Lines,
        [string]$Name,
        [string]$Value
    )

    $Lines.Add(('$env:{0}={1}' -f $Name, (ConvertTo-PowerShellLiteral $Value)))
}

Write-Host "ACME staging env preparation: REQUIRED"
Write-Host "ACME staging env apply: $(if ($Apply) { "REQUESTED" } else { "DRY_RUN" })"
Write-Host "ACME staging env secret output: SKIPPED"

$checks = [ordered]@{
    "SslCertificateIssuer__Provider" = "PRESENT"
    "SslCertificateIssuer__AcmeDirectoryUrl" = Get-UriStatus $AcmeDirectoryUrl
    "SslCertificateIssuer__AcmeAccountEmail" = Get-EmailStatus $AcmeAccountEmail
    "SslCertificateIssuer__AcmeAccountKeyPath" = Get-UnixPathStatus $AcmeAccountKeyPath
    "SslCertificateIssuer__AcmeHttpChallengeRootPath" = Get-UnixPathStatus $ChallengeRootPath
    "SslCertificateStore__Provider" = "PRESENT"
    "SslCertificateStore__RootPath" = Get-UnixPathStatus $StoreRootPath
    "SslCertificateStore__ReferencePrefix" = Get-RequiredTextStatus $ReferencePrefix
    "VITE_CLINIC_TENANT_ID" = Get-GuidStatus $TenantId
    "ACME_HTTP01_PUBLIC_HOST" = Get-HostStatus $PublicHost
    "ACME_HTTP01_HOST_HEADER" = Get-OptionalHostStatus $HostHeader
}

foreach ($entry in $checks.GetEnumerator()) {
    if (-not (Write-Status $entry.Key $entry.Value)) {
        $hasFailure = $true
    }
}

if ($Apply -and -not $hasFailure) {
    $existingLines = [System.Collections.Generic.List[string]]::new()
    if (Test-Path $DeployLocalPath) {
        foreach ($line in Get-Content -Path $DeployLocalPath) {
            if ($line -notmatch '^\s*\$env:(SslCertificateIssuer__Provider|SslCertificateIssuer__AcmeDirectoryUrl|SslCertificateIssuer__AcmeAccountEmail|SslCertificateIssuer__AcmeAccountKeyPath|SslCertificateIssuer__AcmeHttpChallengeRootPath|SslCertificateStore__Provider|SslCertificateStore__RootPath|SslCertificateStore__ReferencePrefix|VITE_CLINIC_TENANT_ID|ACME_HTTP01_PUBLIC_HOST|ACME_HTTP01_HOST_HEADER)\s*=') {
                $existingLines.Add($line)
            }
        }
    }

    if ($existingLines.Count -gt 0 -and -not [string]::IsNullOrWhiteSpace($existingLines[$existingLines.Count - 1])) {
        $existingLines.Add("")
    }

    $existingLines.Add("# ACME HTTP-01 staging env; generated by scripts/runtime/prepare-acme-staging-env.ps1.")
    Set-EnvLine $existingLines "SslCertificateIssuer__Provider" "AcmeHttp01"
    Set-EnvLine $existingLines "SslCertificateIssuer__AcmeDirectoryUrl" $AcmeDirectoryUrl
    Set-EnvLine $existingLines "SslCertificateIssuer__AcmeAccountEmail" $AcmeAccountEmail
    Set-EnvLine $existingLines "SslCertificateIssuer__AcmeAccountKeyPath" $AcmeAccountKeyPath
    Set-EnvLine $existingLines "SslCertificateIssuer__AcmeHttpChallengeRootPath" $ChallengeRootPath
    Set-EnvLine $existingLines "SslCertificateStore__Provider" "FileSystem"
    Set-EnvLine $existingLines "SslCertificateStore__RootPath" $StoreRootPath
    Set-EnvLine $existingLines "SslCertificateStore__ReferencePrefix" $ReferencePrefix
    Set-EnvLine $existingLines "VITE_CLINIC_TENANT_ID" $TenantId
    Set-EnvLine $existingLines "ACME_HTTP01_PUBLIC_HOST" $PublicHost

    if (-not [string]::IsNullOrWhiteSpace($HostHeader)) {
        Set-EnvLine $existingLines "ACME_HTTP01_HOST_HEADER" $HostHeader
    }

    $parent = Split-Path -Parent $DeployLocalPath
    if (-not [string]::IsNullOrWhiteSpace($parent) -and -not (Test-Path $parent)) {
        New-Item -ItemType Directory -Path $parent | Out-Null
    }

    Set-Content -Path $DeployLocalPath -Value $existingLines -Encoding UTF8
    Write-Host "ACME staging env write: PASS"
}
elseif ($Apply) {
    Write-Host "ACME staging env write: SKIPPED"
}
else {
    Write-Host "ACME staging env write: DRY_RUN"
}

if ($Strict -and $hasFailure) {
    exit 1
}
