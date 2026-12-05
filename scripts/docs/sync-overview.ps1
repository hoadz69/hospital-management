<#
.SYNOPSIS
Đồng bộ dashboard toàn cảnh dự án từ nguồn duy nhất docs/overview sang Owner Admin public.

.DESCRIPTION
Nguồn sự thật: docs/overview/hospital_management_overview.html.
Bản copy phục vụ route /overview của Owner Admin: frontend/apps/owner-admin/public/hospital_management_overview.html.
Dùng -Check để chỉ kiểm tra hai bản có giống nhau (exit 1 nếu lệch), phù hợp chạy trước khi commit.
#>
param(
    [switch]$Check
)

$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$source = Join-Path $repoRoot "docs\overview\hospital_management_overview.html"
$target = Join-Path $repoRoot "frontend\apps\owner-admin\public\hospital_management_overview.html"

if (-not (Test-Path $source)) {
    throw "Overview source not found: $source"
}

$sourceHash = (Get-FileHash -Path $source -Algorithm SHA256).Hash
$targetHash = if (Test-Path $target) { (Get-FileHash -Path $target -Algorithm SHA256).Hash } else { "" }

if ($Check) {
    if ($sourceHash -ne $targetHash) {
        Write-Host "OVERVIEW OUT OF SYNC: run .\scripts\docs\sync-overview.ps1"
        exit 1
    }

    Write-Host ("OVERVIEW IN SYNC ({0})" -f $sourceHash.Substring(0, 12))
    exit 0
}

New-Item -ItemType Directory -Force -Path (Split-Path $target) | Out-Null
Copy-Item -Path $source -Destination $target -Force
Write-Host ("OVERVIEW SYNCED ({0}) -> frontend/apps/owner-admin/public" -f $sourceHash.Substring(0, 12))
