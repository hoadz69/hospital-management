param(
    [switch]$Strict,
    [string]$PublicHost = $env:ACME_HTTP01_PUBLIC_HOST,
    [string]$HostHeader = $env:ACME_HTTP01_HOST_HEADER,
    [string]$TenantContainer = $env:ACME_TENANT_SERVICE_CONTAINER,
    [string]$ChallengeRootPath = "/var/www/acme-challenges",
    [int]$TimeoutSeconds = 15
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

if ([string]::IsNullOrWhiteSpace($PublicHost)) {
    $PublicHost = $env:ACME_HTTP01_PUBLIC_HOST
}

if ([string]::IsNullOrWhiteSpace($HostHeader)) {
    $HostHeader = $env:ACME_HTTP01_HOST_HEADER
}

if ([string]::IsNullOrWhiteSpace($TenantContainer)) {
    $TenantContainer = $env:ACME_TENANT_SERVICE_CONTAINER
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

function Get-HostStatus {
    param([string]$Value)

    if ([string]::IsNullOrWhiteSpace($Value)) {
        return "MISSING"
    }

    if ($Value -like "<*>") {
        return "PLACEHOLDER"
    }

    if ($Value -match "[:/\\]") {
        return "INVALID"
    }

    if ($Value -notmatch "^[A-Za-z0-9][A-Za-z0-9.-]{0,252}$") {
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

function Invoke-RemoteDockerCommand {
    param([string]$Command)

    & ssh -i $env:SSH_KEY_PATH -o BatchMode=yes -o StrictHostKeyChecking=accept-new "$($env:DEPLOY_USER)@$($env:DEPLOY_HOST)" $Command *> $null
    return $LASTEXITCODE -eq 0
}

function Read-HttpChallenge {
    param(
        [string]$HostName,
        [string]$HeaderHost,
        [string]$TokenName
    )

    $uri = [Uri]::new(("http://{0}/.well-known/acme-challenge/{1}" -f $HostName, $TokenName))
    $request = [System.Net.HttpWebRequest]::CreateHttp($uri)
    $request.Method = "GET"
    $request.AllowAutoRedirect = $false
    $request.Timeout = [Math]::Max(1, $TimeoutSeconds) * 1000

    if (-not [string]::IsNullOrWhiteSpace($HeaderHost)) {
        $request.Host = $HeaderHost
    }

    try {
        $response = $request.GetResponse()
    }
    catch [System.Net.WebException] {
        if ($_.Exception.Response -eq $null) {
            return @{ StatusCode = 0; Body = "" }
        }

        $response = $_.Exception.Response
    }

    try {
        $reader = [System.IO.StreamReader]::new($response.GetResponseStream())
        $body = $reader.ReadToEnd()
        $reader.Dispose()
        return @{ StatusCode = [int]$response.StatusCode; Body = $body }
    }
    finally {
        $response.Dispose()
    }
}

Write-Host "ACME HTTP-01 public reachability: REQUIRED"

$checks = [ordered]@{
    "DEPLOY_HOST" = Get-EnvStatus "DEPLOY_HOST"
    "DEPLOY_USER" = Get-EnvStatus "DEPLOY_USER"
    "SSH_KEY_PATH" = Get-EnvStatus "SSH_KEY_PATH"
    "ACME_TENANT_SERVICE_CONTAINER" = Get-ContainerNameStatus $TenantContainer
    "ACME_HTTP01_PUBLIC_HOST" = Get-HostStatus $PublicHost
    "ACME challenge root path" = Get-UnixPathStatus $ChallengeRootPath
}

if (-not [string]::IsNullOrWhiteSpace($HostHeader)) {
    $checks["ACME_HTTP01_HOST_HEADER"] = Get-HostStatus $HostHeader
}

foreach ($entry in $checks.GetEnumerator()) {
    $ok = Write-Status $entry.Key $entry.Value
    if (-not $ok) {
        $hasFailure = $true
    }
}

if (-not $hasFailure) {
    $probeName = "codex-acme-public-probe-$([Guid]::NewGuid().ToString("N")).txt"
    $probeBody = "probe-$([Guid]::NewGuid().ToString("N"))"
    $remoteProbePath = "$ChallengeRootPath/.well-known/acme-challenge/$probeName"

    $writeCommand = "docker exec $TenantContainer sh -lc 'mkdir -p $ChallengeRootPath/.well-known/acme-challenge && printf $probeBody > $remoteProbePath'"
    $cleanupCommand = "docker exec $TenantContainer sh -lc 'rm -f $remoteProbePath'"

    $wroteProbe = Invoke-RemoteDockerCommand $writeCommand
    if (-not (Write-Status "ACME public probe write" $(if ($wroteProbe) { "PASS" } else { "FAIL" }))) {
        $hasFailure = $true
    }

    if ($wroteProbe) {
        try {
            $result = Read-HttpChallenge $PublicHost $HostHeader $probeName
            $statusOk = $result.StatusCode -eq 200
            $bodyOk = [string]::Equals($result.Body, $probeBody, [StringComparison]::Ordinal)

            if (-not (Write-Status "ACME public HTTP status" $(if ($statusOk) { "PASS" } else { "FAIL" }))) {
                $hasFailure = $true
            }

            if (-not (Write-Status "ACME public HTTP body" $(if ($bodyOk) { "PASS" } else { "FAIL" }))) {
                $hasFailure = $true
            }
        }
        finally {
            Invoke-RemoteDockerCommand $cleanupCommand | Out-Null
        }
    }
}

if ($Strict -and $hasFailure) {
    exit 1
}
