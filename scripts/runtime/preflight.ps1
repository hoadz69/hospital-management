param(
    [switch]$Strict,
    [switch]$SkipPorts,
    [switch]$SkipSsh,
    [switch]$RequireAcmeHttp01
)

$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$deployLocal = Join-Path $repoRoot "deploy.local.ps1"

if (Test-Path $deployLocal) {
    . $deployLocal
    Write-Host "deploy.local.ps1: LOADED"
}
else {
    Write-Host "deploy.local.ps1: MISSING"
}

$required = @(
    "DEPLOY_HOST",
    "DEPLOY_USER",
    "SSH_KEY_PATH",
    "API_GATEWAY_URL",
    "VITE_API_BASE_URL",
    "CLINICSAAS_TENANT_SERVICE_BASE_URL",
    "DOMAIN_SERVICE_URL",
    "CATALOG_SERVICE_URL",
    "BOOKING_SERVICE_URL",
    "CUSTOMER_SERVICE_URL",
    "WEBSITE_CMS_URL",
    "CLINICSAAS_WEBSITE_CMS_SERVICE_BASE_URL",
    "CLINICSAAS_WEBSITE_CMS_MONGODB",
    "CLINICSAAS_WEBSITE_CMS_MONGODB_DATABASE",
    "VITE_CLINIC_TENANT_ID"
)

$hasFailure = $false

function Get-EnvStatus {
    param([string]$Name)

    $value = [Environment]::GetEnvironmentVariable($Name)
    if ([string]::IsNullOrWhiteSpace($value)) {
        return "MISSING"
    }

    if ($value -like "<*>" -or $value -match "tenant-demo") {
        return "PLACEHOLDER"
    }

    return "PRESENT"
}

function Get-ExpectedEnvStatus {
    param(
        [string]$Name,
        [string]$ExpectedValue
    )

    $value = [Environment]::GetEnvironmentVariable($Name)
    if ([string]::IsNullOrWhiteSpace($value)) {
        return "MISSING"
    }

    if ($value -like "<*>") {
        return "PLACEHOLDER"
    }

    if (-not [string]::Equals($value, $ExpectedValue, [StringComparison]::OrdinalIgnoreCase)) {
        return "UNEXPECTED"
    }

    return "PRESENT"
}

function Get-UriEnvStatus {
    param([string]$Name)

    $value = [Environment]::GetEnvironmentVariable($Name)
    if ([string]::IsNullOrWhiteSpace($value)) {
        return "MISSING"
    }

    if ($value -like "<*>") {
        return "PLACEHOLDER"
    }

    $uri = $null
    if (-not [Uri]::TryCreate($value, [UriKind]::Absolute, [ref]$uri)) {
        return "INVALID"
    }

    if ($uri.Scheme -ne [Uri]::UriSchemeHttp -and $uri.Scheme -ne [Uri]::UriSchemeHttps) {
        return "INVALID"
    }

    return "PRESENT"
}

function Get-RootedPathEnvStatus {
    param([string]$Name)

    $value = [Environment]::GetEnvironmentVariable($Name)
    if ([string]::IsNullOrWhiteSpace($value)) {
        return "MISSING"
    }

    if ($value -like "<*>") {
        return "PLACEHOLDER"
    }

    if (-not [System.IO.Path]::IsPathRooted($value)) {
        return "PATH_NOT_ROOTED"
    }

    return "PRESENT"
}

function Write-Status {
    param(
        [string]$Name,
        [string]$Status
    )

    Write-Host ("{0}: {1}" -f $Name, $Status)
    return $Status -eq "PRESENT"
}

function Get-FilePatternStatus {
    param(
        [string]$Path,
        [string]$Pattern
    )

    if (-not (Test-Path $Path)) {
        return "MISSING"
    }

    $content = Get-Content -Raw $Path
    if ($content -match $Pattern) {
        return "PRESENT"
    }

    return "MISSING"
}

function Get-RelativePathCompat {
    param(
        [string]$BasePath,
        [string]$TargetPath
    )

    $baseFullPath = [System.IO.Path]::GetFullPath($BasePath)
    if (-not $baseFullPath.EndsWith([System.IO.Path]::DirectorySeparatorChar.ToString(), [StringComparison]::Ordinal)) {
        $baseFullPath += [System.IO.Path]::DirectorySeparatorChar
    }

    $targetFullPath = [System.IO.Path]::GetFullPath($TargetPath)
    $baseUri = [Uri]::new($baseFullPath)
    $targetUri = [Uri]::new($targetFullPath)
    if ($baseUri.Scheme -ne $targetUri.Scheme) {
        return $targetFullPath
    }

    $relativeUri = $baseUri.MakeRelativeUri($targetUri)
    return [Uri]::UnescapeDataString($relativeUri.ToString()).Replace("/", [System.IO.Path]::DirectorySeparatorChar)
}

function Get-RepoMaterialPathGuardStatus {
    param([string]$Name)

    $value = [Environment]::GetEnvironmentVariable($Name)
    if ([string]::IsNullOrWhiteSpace($value)) {
        return "MISSING"
    }

    if ($value -like "<*>") {
        return "PLACEHOLDER"
    }

    if (-not [System.IO.Path]::IsPathRooted($value)) {
        return "PATH_NOT_ROOTED"
    }

    $repoRootPath = [System.IO.Path]::GetFullPath($repoRoot.ToString())
    $materialPath = [System.IO.Path]::GetFullPath($value)
    $relativePath = Get-RelativePathCompat $repoRootPath $materialPath

    if ($relativePath -eq ".." -or
        $relativePath.StartsWith(".." + [System.IO.Path]::DirectorySeparatorChar, [StringComparison]::Ordinal) -or
        [System.IO.Path]::IsPathRooted($relativePath)) {
        return "PRESENT"
    }

    $gitPath = $relativePath.Replace("\", "/")
    & git -C $repoRootPath check-ignore -q -- $gitPath 2>$null
    if ($LASTEXITCODE -eq 0) {
        return "PRESENT"
    }

    return "NOT_IGNORED"
}

foreach ($name in $required) {
    $status = Get-EnvStatus $name
    Write-Host ("{0}: {1}" -f $name, $status)
    if ($status -ne "PRESENT") {
        $hasFailure = $true
    }
}

if (-not $SkipPorts) {
    $ports = [ordered]@{
        "API Gateway" = 5018
        "Tenant Service" = 5006
        "Website CMS Service" = 5010
        "Domain Service" = 5020
        "Catalog Service" = 5030
        "Booking Service" = 5031
        "Customer Service" = 5032
    }

    foreach ($entry in $ports.GetEnumerator()) {
        $client = [System.Net.Sockets.TcpClient]::new()
        try {
            $connect = $client.BeginConnect("127.0.0.1", $entry.Value, $null, $null)
            $open = $connect.AsyncWaitHandle.WaitOne(500)
            if ($open) {
                $client.EndConnect($connect)
                Write-Host ("PORT {0} {1}: OPEN" -f $entry.Value, $entry.Key)
            }
            else {
                Write-Host ("PORT {0} {1}: CLOSED" -f $entry.Value, $entry.Key)
                $hasFailure = $true
            }
        }
        catch {
            Write-Host ("PORT {0} {1}: CLOSED" -f $entry.Value, $entry.Key)
            $hasFailure = $true
        }
        finally {
            $client.Close()
        }
    }
}

if (-not $SkipSsh) {
    $sshKey = [Environment]::GetEnvironmentVariable("SSH_KEY_PATH")
    $deployHost = [Environment]::GetEnvironmentVariable("DEPLOY_HOST")
    $deployUser = [Environment]::GetEnvironmentVariable("DEPLOY_USER")
    $rawSshPort = [Environment]::GetEnvironmentVariable("SSH_PORT")
    $sshPort = 22
    $sshPortValid = $true

    if (-not [string]::IsNullOrWhiteSpace($rawSshPort)) {
        $parsedPort = 0
        if ([int]::TryParse($rawSshPort.Trim(), [ref]$parsedPort) -and $parsedPort -ge 1 -and $parsedPort -le 65535) {
            $sshPort = $parsedPort
        }
        else {
            $sshPortValid = $false
        }
    }

    if ([string]::IsNullOrWhiteSpace($sshKey) -or [string]::IsNullOrWhiteSpace($deployHost) -or [string]::IsNullOrWhiteSpace($deployUser)) {
        Write-Host "SSH: MISSING_ENV"
        $hasFailure = $true
    }
    elseif (-not $sshPortValid) {
        Write-Host "SSH: INVALID_PORT"
        $hasFailure = $true
    }
    elseif (-not (Test-Path $sshKey)) {
        Write-Host "SSH: KEY_MISSING"
        $hasFailure = $true
    }
    else {
        $sshTcpOpen = $false
        $sshTcpClient = [System.Net.Sockets.TcpClient]::new()
        try {
            $connect = $sshTcpClient.BeginConnect($deployHost, $sshPort, $null, $null)
            if ($connect.AsyncWaitHandle.WaitOne(5000)) {
                $sshTcpClient.EndConnect($connect)
                $sshTcpOpen = $true
            }
        }
        catch {
            $sshTcpOpen = $false
        }
        finally {
            $sshTcpClient.Close()
        }

        if (-not $sshTcpOpen) {
            Write-Host ("SSH PORT {0}: CLOSED" -f $sshPort)
            Write-Host "SSH: FAIL"
            $hasFailure = $true
        }
        else {
            Write-Host ("SSH PORT {0}: OPEN" -f $sshPort)
            $sshTarget = "${deployUser}@${deployHost}"
            $output = & ssh -p $sshPort -i $sshKey -o BatchMode=yes -o ConnectTimeout=10 -o StrictHostKeyChecking=accept-new $sshTarget "printf SSH_OK" 2>$null
            if ($LASTEXITCODE -eq 0 -and $output -eq "SSH_OK") {
                Write-Host "SSH: PASS"
            }
            else {
                Write-Host "SSH: FAIL"
                $hasFailure = $true
            }
        }
    }
}

if ($RequireAcmeHttp01) {
    Write-Host "ACME HTTP-01: REQUIRED"

    $nginxConfigPath = Join-Path $repoRoot "infrastructure\docker\nginx\default.conf"
    $prodComposePath = Join-Path $repoRoot "infrastructure\docker\docker-compose.prod.yml"

    $edgeChecks = [ordered]@{
        "ACME HTTP-01 nginx route" = Get-FilePatternStatus $nginxConfigPath "location\s+\^~\s+/\.well-known/acme-challenge/"
        "ACME HTTP-01 nginx webroot" = Get-FilePatternStatus $nginxConfigPath "root\s+/var/www/acme-challenges;"
        "ACME HTTP-01 compose mount" = Get-FilePatternStatus $prodComposePath "acme-challenges:/var/www/acme-challenges:ro"
        "ACME HTTP-01 tenant writer mount" = Get-FilePatternStatus $prodComposePath "acme-challenges:/var/www/acme-challenges:rw"
        "ACME HTTP-01 tenant challenge env path" = Get-FilePatternStatus $prodComposePath "SslCertificateIssuer__AcmeHttpChallengeRootPath:\s*/var/www/acme-challenges"
        "ACME HTTP-01 certificate store mount" = Get-FilePatternStatus $prodComposePath "ssl-store:/var/lib/clinic-saas/ssl-store:rw"
        "ACME HTTP-01 certificate store env path" = Get-FilePatternStatus $prodComposePath "SslCertificateStore__RootPath:\s*/var/lib/clinic-saas/ssl-store"
        "ACME HTTP-01 certificate store volume" = Get-FilePatternStatus $prodComposePath "(?m)^\s{2}ssl-store:"
    }

    foreach ($entry in $edgeChecks.GetEnumerator()) {
        $isPresent = Write-Status $entry.Key $entry.Value
        if (-not $isPresent) {
            $hasFailure = $true
        }
    }

    $acmeChecks = [ordered]@{
        "SslCertificateIssuer__Provider" = Get-ExpectedEnvStatus "SslCertificateIssuer__Provider" "AcmeHttp01"
        "SslCertificateIssuer__AcmeDirectoryUrl" = Get-UriEnvStatus "SslCertificateIssuer__AcmeDirectoryUrl"
        "SslCertificateIssuer__AcmeAccountEmail" = Get-EnvStatus "SslCertificateIssuer__AcmeAccountEmail"
        "SslCertificateIssuer__AcmeAccountKeyPath" = Get-RootedPathEnvStatus "SslCertificateIssuer__AcmeAccountKeyPath"
        "SslCertificateIssuer__AcmeAccountKeyPath gitignore" = Get-RepoMaterialPathGuardStatus "SslCertificateIssuer__AcmeAccountKeyPath"
        "SslCertificateIssuer__AcmeHttpChallengeRootPath" = Get-RootedPathEnvStatus "SslCertificateIssuer__AcmeHttpChallengeRootPath"
        "SslCertificateIssuer__AcmeHttpChallengeRootPath gitignore" = Get-RepoMaterialPathGuardStatus "SslCertificateIssuer__AcmeHttpChallengeRootPath"
        "SslCertificateStore__Provider" = Get-ExpectedEnvStatus "SslCertificateStore__Provider" "FileSystem"
        "SslCertificateStore__RootPath" = Get-RootedPathEnvStatus "SslCertificateStore__RootPath"
        "SslCertificateStore__RootPath gitignore" = Get-RepoMaterialPathGuardStatus "SslCertificateStore__RootPath"
        "SslCertificateStore__ReferencePrefix" = Get-EnvStatus "SslCertificateStore__ReferencePrefix"
    }

    foreach ($entry in $acmeChecks.GetEnumerator()) {
        $isPresent = Write-Status $entry.Key $entry.Value
        if (-not $isPresent) {
            $hasFailure = $true
        }
    }
}

if ($Strict -and $hasFailure) {
    exit 1
}
