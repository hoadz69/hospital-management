param(
    [switch]$Strict,
    [switch]$SkipPorts,
    [switch]$SkipSsh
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

    if ([string]::IsNullOrWhiteSpace($sshKey) -or [string]::IsNullOrWhiteSpace($deployHost) -or [string]::IsNullOrWhiteSpace($deployUser)) {
        Write-Host "SSH: MISSING_ENV"
        $hasFailure = $true
    }
    elseif (-not (Test-Path $sshKey)) {
        Write-Host "SSH: KEY_MISSING"
        $hasFailure = $true
    }
    else {
        $sshTarget = "${deployUser}@${deployHost}"
        $output = & ssh -i $sshKey -o BatchMode=yes -o ConnectTimeout=10 -o StrictHostKeyChecking=accept-new $sshTarget "printf SSH_OK" 2>$null
        if ($LASTEXITCODE -eq 0 -and $output -eq "SSH_OK") {
            Write-Host "SSH: PASS"
        }
        else {
            Write-Host "SSH: FAIL"
            $hasFailure = $true
        }
    }
}

if ($Strict -and $hasFailure) {
    exit 1
}
