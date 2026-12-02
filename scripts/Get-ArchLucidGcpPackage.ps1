<#
.SYNOPSIS
    Collects read-only GCP inventory for ArchLucid ingestion (schema-versioned ZIP).

.NOTES
    - No ArchLucid credentials run in your GCP project. Output is uploaded by you to ArchLucid.
    - Read-only collection via gcloud asset search-all-resources at an explicit project scope.
    - Upload the resulting ZIP to POST /v1/extractor/gcp/upload.
#>
#Requires -Version 7.0

[CmdletBinding()]
param(
    [Parameter(Mandatory = $false)]
    [string] $ProjectId = "",

    [Parameter(Mandatory = $true)]
    [string] $OutputPath,

    [Parameter(Mandatory = $false)]
    [switch] $DryRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function Write-Utf8NoBom([string] $Path, [string] $Content)
{
    [System.IO.File]::WriteAllText($Path, $Content, [System.Text.UTF8Encoding]::new($false))
}

function Get-GcloudVersion
{
    try {
        $raw = gcloud --version 2>&1 | Select-Object -First 1
        return [string]$raw
    }
    catch {
        return "unknown"
    }
}

$resolvedProjectId = $ProjectId.Trim()
$resources = @()
$collectorVersion = "dry-run"

if ($DryRun) {
    if ([string]::IsNullOrWhiteSpace($resolvedProjectId)) {
        $resolvedProjectId = "archlucid-sample-project"
    }

    $resources = @(
        [pscustomobject]@{
            name         = "//compute.googleapis.com/projects/$resolvedProjectId/zones/us-central1-a/instances/sample-vm"
            resourceType = "compute.googleapis.com/Instance"
            location     = "us-central1"
            sku          = "e2-medium"
        }
    )
}
else {
    if (-not (Get-Command gcloud -ErrorAction SilentlyContinue)) {
        throw "Google Cloud SDK (gcloud) is required. Install gcloud and configure read-only credentials."
    }

    if ([string]::IsNullOrWhiteSpace($resolvedProjectId)) {
        $defaultProject = gcloud config get-value project 2>$null
        if ($LASTEXITCODE -ne 0) {
            throw "Unable to resolve the gcloud default project. Supply ProjectId and retry."
        }
        $resolvedProjectId = ($defaultProject -join "").Trim()
    }

    if ([string]::IsNullOrWhiteSpace($resolvedProjectId) -or $resolvedProjectId -eq "(unset)" -or
        $resolvedProjectId -match '[/\\]') {
        throw "A project ID or project number is required for GCP inventory."
    }

    $collectorVersion = Get-GcloudVersion
    $maxResourceCount = 1000
    # Request one extra row to distinguish a full result at the limit from a truncated report.
    $assetJson = gcloud asset search-all-resources `
        --project=$resolvedProjectId `
        --scope=projects/$resolvedProjectId `
        --limit=$($maxResourceCount + 1) `
        --format=json

    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace(($assetJson -join "`n"))) {
        throw "gcloud asset search-all-resources failed for project '$resolvedProjectId'. No inventory ZIP was written."
    }

    $parsed = ConvertFrom-Json -InputObject ($assetJson -join "`n") -AsHashtable -NoEnumerate
    if ($parsed -isnot [array]) {
        throw "gcloud did not return a resource array. No inventory ZIP was written."
    }
    if ($parsed.Count -gt $maxResourceCount) {
        throw "Project inventory exceeds the Tier 1 limit of 1,000 resources. No incomplete ZIP was written."
    }

    $resources = @(foreach ($item in $parsed) {
        if ([string]::IsNullOrWhiteSpace([string]$item["name"]) -or
            [string]::IsNullOrWhiteSpace([string]$item["assetType"])) {
            throw "gcloud returned a resource with missing identity evidence. No inventory ZIP was written."
        }

        [pscustomobject]@{
            name         = [string]$item["name"]
            resourceType = [string]$item["assetType"]
            location     = [string]$item["location"]
            sku          = $null
        }
    })
}

$collectionTimestamp = (Get-Date).ToUniversalTime().ToString("o")
$scriptVersion = "1.0.1"

$stagingDir = Join-Path ([System.IO.Path]::GetTempPath()) ("archlucid-gcp-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $stagingDir -Force | Out-Null

try {
    $manifest = [ordered]@{
        schemaVersion       = 1
        scriptVersion       = $scriptVersion
        collectionTimestamp = $collectionTimestamp
        cloudProvider       = "Gcp"
        projectId           = $resolvedProjectId
        scope               = "project"
        switchesUsed        = @(if ($DryRun) { "DryRun" })
        collectorVersion    = $collectorVersion
    }

    $manifestPath = Join-Path $stagingDir "manifest.json"
    $resourcesPath = Join-Path $stagingDir "resources.json"
    $readmePath = Join-Path $stagingDir "README.txt"

    Write-Utf8NoBom $manifestPath (($manifest | ConvertTo-Json -Depth 6 -Compress))
    Write-Utf8NoBom $resourcesPath (ConvertTo-Json -InputObject $resources -Depth 6 -Compress)
    Write-Utf8NoBom $readmePath @"
ArchLucid GCP inventory package (read-only).
Covers resources visible to Cloud Asset Inventory in the selected project, up to the 1,000-resource Tier 1 limit.
Upload this ZIP to POST /v1/extractor/gcp/upload
Do not share outside your change-management policy.
"@

    $resolvedOutputPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputPath)
    $zipPath = if ($resolvedOutputPath.EndsWith(".zip", [StringComparison]::OrdinalIgnoreCase)) {
        $resolvedOutputPath
    }
    else {
        Join-Path $resolvedOutputPath "archlucid-gcp-inventory.zip"
    }

    if (Test-Path -LiteralPath $zipPath -PathType Container) {
        throw "The requested ZIP destination is a directory: '$zipPath'."
    }
    [System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($zipPath)) | Out-Null

    Compress-Archive -Path (Join-Path $stagingDir "*") -DestinationPath $zipPath -Force
    Write-Host "Wrote GCP inventory ZIP: $zipPath"
}
finally {
    if (Test-Path -LiteralPath $stagingDir) {
        Remove-Item -LiteralPath $stagingDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}
