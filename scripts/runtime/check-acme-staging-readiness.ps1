param(
    [switch]$Strict,
    [switch]$SkipSsh,
    [switch]$SkipReachability,
    [switch]$SkipAccountKeyPath,
    [switch]$SkipSharedChallengeProbe,
    [string]$TenantContainer = $env:ACME_TENANT_SERVICE_CONTAINER,
    [string]$ReverseProxyContainer = $env:ACME_REVERSE_PROXY_CONTAINER,
    [string]$PublicHost = $env:ACME_HTTP01_PUBLIC_HOST,
    [string]$HostHeader = $env:ACME_HTTP01_HOST_HEADER,
    [string]$AccountKeyPath = $env:SslCertificateIssuer__AcmeAccountKeyPath,
    [string]$ChallengeRootPath = "/var/www/acme-challenges",
    [string]$StoreRootPath = "/var/lib/clinic-saas/ssl-store"
)

$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$preflightScript = Join-Path $PSScriptRoot "preflight.ps1"
$mountScript = Join-Path $PSScriptRoot "check-acme-runtime-mounts.ps1"
$accountKeyPathScript = Join-Path $PSScriptRoot "check-acme-account-key-path.ps1"
$reachabilityScript = Join-Path $PSScriptRoot "check-acme-http01-reachability.ps1"
$hasFailure = $false

function Invoke-ReadinessStep {
    param(
        [string]$Name,
        [string]$ScriptPath,
        [string[]]$Arguments
    )

    Write-Host ("ACME staging readiness {0}: REQUIRED" -f $Name)
    $stepOutput = & powershell -NoProfile -ExecutionPolicy Bypass -File $ScriptPath @Arguments 2>&1
    $stepExitCode = $LASTEXITCODE
    foreach ($line in $stepOutput) {
        Write-Host $line
    }

    if ($stepExitCode -ne 0) {
        Write-Host ("ACME staging readiness {0}: FAIL" -f $Name)
        return $false
    }

    Write-Host ("ACME staging readiness {0}: PASS" -f $Name)
    return $true
}

function Add-OptionalArgument {
    param(
        [System.Collections.Generic.List[string]]$Arguments,
        [string]$Name,
        [string]$Value
    )

    if (-not [string]::IsNullOrWhiteSpace($Value)) {
        $Arguments.Add($Name)
        $Arguments.Add($Value)
    }
}

Write-Host "ACME staging readiness: REQUIRED"
Write-Host "ACME staging readiness ACME call: SKIPPED"
Write-Host "ACME staging readiness certificate material generation: SKIPPED"

$preflightArgs = [System.Collections.Generic.List[string]]::new()
$preflightArgs.Add("-SkipPorts")
$preflightArgs.Add("-SkipSsh")
$preflightArgs.Add("-RequireAcmeHttp01")
$preflightArgs.Add("-Strict")

if (-not (Invoke-ReadinessStep "preflight" $preflightScript $preflightArgs.ToArray())) {
    $hasFailure = $true
}

$mountArgs = [System.Collections.Generic.List[string]]::new()
$mountArgs.Add("-Strict")
Add-OptionalArgument $mountArgs "-TenantContainer" $TenantContainer
Add-OptionalArgument $mountArgs "-ReverseProxyContainer" $ReverseProxyContainer
Add-OptionalArgument $mountArgs "-ChallengeRootPath" $ChallengeRootPath
Add-OptionalArgument $mountArgs "-StoreRootPath" $StoreRootPath

if ($SkipSsh) {
    $mountArgs.Add("-SkipSsh")
}
elseif (-not $SkipSharedChallengeProbe) {
    $mountArgs.Add("-ProbeSharedChallenge")
}

if (-not (Invoke-ReadinessStep "runtime mounts" $mountScript $mountArgs.ToArray())) {
    $hasFailure = $true
}

if ($SkipAccountKeyPath) {
    Write-Host "ACME staging readiness account key path: SKIPPED"
}
else {
    $accountKeyArgs = [System.Collections.Generic.List[string]]::new()
    $accountKeyArgs.Add("-Strict")
    Add-OptionalArgument $accountKeyArgs "-TenantContainer" $TenantContainer
    Add-OptionalArgument $accountKeyArgs "-AccountKeyPath" $AccountKeyPath
    Add-OptionalArgument $accountKeyArgs "-StoreRootPath" $StoreRootPath

    if ($SkipSsh) {
        $accountKeyArgs.Add("-SkipSsh")
    }

    if (-not (Invoke-ReadinessStep "account key path" $accountKeyPathScript $accountKeyArgs.ToArray())) {
        $hasFailure = $true
    }
}

if ($SkipReachability) {
    Write-Host "ACME staging readiness public reachability: SKIPPED"
}
else {
    $reachabilityArgs = [System.Collections.Generic.List[string]]::new()
    $reachabilityArgs.Add("-Strict")
    Add-OptionalArgument $reachabilityArgs "-TenantContainer" $TenantContainer
    Add-OptionalArgument $reachabilityArgs "-PublicHost" $PublicHost
    Add-OptionalArgument $reachabilityArgs "-HostHeader" $HostHeader
    Add-OptionalArgument $reachabilityArgs "-ChallengeRootPath" $ChallengeRootPath

    if (-not (Invoke-ReadinessStep "public reachability" $reachabilityScript $reachabilityArgs.ToArray())) {
        $hasFailure = $true
    }
}

if ($hasFailure) {
    Write-Host "ACME staging readiness: FAIL"
}
else {
    Write-Host "ACME staging readiness: PASS"
}

if ($Strict -and $hasFailure) {
    exit 1
}
