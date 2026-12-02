<#
.SYNOPSIS
    Collects read-only AWS inventory for ArchLucid ingestion (schema-versioned ZIP).

.NOTES
    - No ArchLucid credentials run in your AWS account. Output is uploaded by you to ArchLucid.
    - Read-only collection via AWS CLI v2 (STS caller identity and Resource Explorer search).
    - Upload the resulting ZIP to POST /v1/extractor/aws/upload.
#>
#Requires -Version 7.0

[CmdletBinding()]
param(
    [Parameter(Mandatory = $false)]
    [string] $AccountId = "",

    [Parameter(Mandatory = $true)]
    [string] $OutputPath,

    [Parameter(Mandatory = $false)]
    [string[]] $Regions = @(),

    [Parameter(Mandatory = $false)]
    [switch] $DryRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function Write-Utf8NoBom([string] $Path, [string] $Content)
{
    [System.IO.File]::WriteAllText($Path, $Content, [System.Text.UTF8Encoding]::new($false))
}

function Get-AwsCliVersion
{
    try {
        $raw = aws --version 2>&1
        return [string]$raw
    }
    catch {
        return "unknown"
    }
}

$resolvedAccountId = $AccountId.Trim()
$searchRegions = @()
$resources = @()
$collectorVersion = "dry-run"

if ($DryRun) {
    if ([string]::IsNullOrWhiteSpace($resolvedAccountId)) {
        $resolvedAccountId = "000000000000"
    }

    $resources = @(
        [pscustomobject]@{
            name         = "sample-web"
            resourceType = "AWS::EC2::Instance"
            location     = "us-east-1"
            sku          = "t3.micro"
        }
    )
}
else {
    if (-not (Get-Command aws -ErrorAction SilentlyContinue)) {
        throw "AWS CLI (aws) is required. Install AWS CLI v2 and configure read-only credentials."
    }

    $identityJson = aws sts get-caller-identity --output json --no-cli-pager
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace(($identityJson -join "`n"))) {
        throw "AWS STS caller identity could not be verified. No inventory ZIP was written."
    }

    $identity = ConvertFrom-Json -InputObject ($identityJson -join "`n") -AsHashtable
    $callerAccountId = [string]$identity["Account"]
    if ($callerAccountId -notmatch '^[0-9]{12}$') {
        throw "AWS STS did not return a valid caller account. No inventory ZIP was written."
    }

    if ($resolvedAccountId -and $resolvedAccountId -ne $callerAccountId) {
        throw "The requested AccountId does not match the AWS CLI caller account. Switch the CLI identity and retry."
    }

    $resolvedAccountId = $callerAccountId
    $collectorVersion = Get-AwsCliVersion
    $searchRegions = @($Regions)
    if ($searchRegions.Count -eq 0) {
        $searchRegions = @("us-east-1")
    }

    $inventory = [System.Collections.Generic.List[object]]::new()
    $seenResourceArns = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($region in $searchRegions) {
        $queryJson = aws resource-explorer-2 search `
            --region $region `
            --query-string "accountid:$resolvedAccountId" `
            --page-size 50 `
            --output json --no-cli-pager

        if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace(($queryJson -join "`n"))) {
            throw "AWS Resource Explorer search failed in region '$region'. No inventory ZIP was written."
        }

        $parsed = ConvertFrom-Json -InputObject ($queryJson -join "`n") -AsHashtable
        $count = $parsed["Count"]
        if ($count -isnot [System.Collections.IDictionary] -or $count["Complete"] -isnot [bool] -or
            -not $count["Complete"] -or $parsed["NextToken"] -or $parsed["Resources"] -isnot [array]) {
            throw "AWS Resource Explorer returned incomplete inventory in region '$region'. No inventory ZIP was written."
        }

        foreach ($item in $parsed["Resources"]) {
            if ($item["OwningAccountId"] -cne $resolvedAccountId -or
                [string]::IsNullOrWhiteSpace([string]$item["Arn"]) -or
                [string]::IsNullOrWhiteSpace([string]$item["ResourceType"])) {
                throw "AWS Resource Explorer returned a resource with missing or mismatched account evidence. No inventory ZIP was written."
            }

            if ($seenResourceArns.Add([string]$item["Arn"])) {
                $inventory.Add([pscustomobject]@{
                    name         = [string]$item["Arn"]
                    resourceType = [string]$item["ResourceType"]
                    location     = [string]$item["Region"]
                    sku          = $null
                })
            }
        }
    }

    $resources = $inventory.ToArray()
}

$collectionTimestamp = (Get-Date).ToUniversalTime().ToString("o")
$scriptVersion = "1.0.1"

$stagingDir = Join-Path ([System.IO.Path]::GetTempPath()) ("archlucid-aws-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $stagingDir -Force | Out-Null

try {
    $manifest = [ordered]@{
        schemaVersion       = 1
        scriptVersion       = $scriptVersion
        collectionTimestamp = $collectionTimestamp
        cloudProvider       = "Aws"
        accountId           = $resolvedAccountId
        scope               = "account"
        switchesUsed        = @(if ($DryRun) { "DryRun" } else { $searchRegions | ForEach-Object { "Region=$_" } })
        collectorVersion    = $collectorVersion
    }

    $manifestPath = Join-Path $stagingDir "manifest.json"
    $resourcesPath = Join-Path $stagingDir "resources.json"
    $readmePath = Join-Path $stagingDir "README.txt"

    Write-Utf8NoBom $manifestPath (($manifest | ConvertTo-Json -Depth 6 -Compress))
    Write-Utf8NoBom $resourcesPath (ConvertTo-Json -InputObject $resources -Depth 6 -Compress)
    Write-Utf8NoBom $readmePath @"
ArchLucid AWS inventory package (read-only).
Covers resources visible through AWS Resource Explorer views in the requested query regions. It is not proof of coverage outside those views.
Upload this ZIP to POST /v1/extractor/aws/upload
Do not share outside your change-management policy.
"@

    $resolvedOutputPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputPath)
    $zipPath = if ($resolvedOutputPath.EndsWith(".zip", [StringComparison]::OrdinalIgnoreCase)) {
        $resolvedOutputPath
    }
    else {
        Join-Path $resolvedOutputPath "archlucid-aws-inventory.zip"
    }

    if (Test-Path -LiteralPath $zipPath -PathType Container) {
        throw "The requested ZIP destination is a directory: '$zipPath'."
    }
    [System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($zipPath)) | Out-Null

    Compress-Archive -Path (Join-Path $stagingDir "*") -DestinationPath $zipPath -Force
    Write-Host "Wrote AWS inventory ZIP: $zipPath"
}
finally {
    if (Test-Path -LiteralPath $stagingDir) {
        Remove-Item -LiteralPath $stagingDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}
