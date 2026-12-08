#Requires -Version 5.1
<#
.SYNOPSIS
  Creates or updates the GitHub ruleset that requires cohort-real-llm-gate and the
  master/main push corset (gitleaks, dotnet push corset, UI typecheck, beta-readiness
  wiring guards) plus PR corset name `.NET: fast core (corset)` on master/main.

.DESCRIPTION
  TB-138 operator helper. Requires authenticated `gh` with admin on the repository.
  Idempotent: if a ruleset named "Golden cohort real-LLM gate" already exists, PATCHes it;
  otherwise POSTs a new ruleset from .github/rulesets/golden-cohort-gate-required-check.json.

  Run after at least one green golden-cohort-nightly workflow on the default branch so the
  check name appears in GitHub autocomplete. If push is blocked before the first green run,
  temporarily set ruleset enforcement to "evaluate" in GitHub Settings -> Rules -> Rulesets.

  After ui-typecheck-on-push adds a new required job (for example jwt-bearer production build),
  re-run this script so the ruleset JSON and live GitHub ruleset stay aligned.

  RC34 SHA f37771635f (2026-09-21 run 35552946125) already produced a green
  "CI: beta-readiness wiring guards" check. Apply the five-check JSON after the
  same job is green on master/main. Do not apply the private-beta addon payload
  until ci.yml ui-e2e-live-beta-access is green on a manual full CI run on master.

  Do NOT add Operator UI: private-beta access-path (JwtBearer) until manual full CI private-beta
  has at least one green master run (see .github/BRANCH_PROTECTION.md).

  After the first green private-beta smoke on master, apply the sixth check using
  .github/rulesets/golden-cohort-gate-private-beta-addon.json (or merge its required_status_checks
  into golden-cohort-gate-required-check.json) via this script with -PayloadPath.
#>
[CmdletBinding()]
param(
    [string]$Repo = 'joefrancisGA/ArchLucid',
    [string]$PayloadPath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$payloadPath = if ([string]::IsNullOrWhiteSpace($PayloadPath)) {
    Join-Path $root '.github/rulesets/golden-cohort-gate-required-check.json'
} else {
    $PayloadPath
}

if (-not (Test-Path -LiteralPath $payloadPath)) {
    throw "Missing ruleset payload: $payloadPath"
}

$payload = Get-Content -LiteralPath $payloadPath -Raw -Encoding UTF8 | ConvertFrom-Json
$rulesetName = [string]$payload.name

$rulesetsJson = gh api "repos/$Repo/rulesets" 2>$null
$existingId = $null

if (-not [string]::IsNullOrWhiteSpace($rulesetsJson)) {
    $rulesets = $rulesetsJson | ConvertFrom-Json
    $match = $rulesets | Where-Object { $_.name -eq $rulesetName } | Select-Object -First 1

    if ($null -ne $match) {
        $existingId = [string]$match.id
    }
}

if ([string]::IsNullOrWhiteSpace($existingId)) {
    Write-Host "Creating ruleset '$rulesetName' on $Repo..."
    gh api --method POST "repos/$Repo/rulesets" --input $payloadPath | Out-Null
}
else {
    Write-Host "Updating ruleset '$rulesetName' (id=$existingId) on $Repo..."
    gh api --method PUT "repos/$Repo/rulesets/$existingId" --input $payloadPath | Out-Null
}

Write-Host "Done. Confirm in GitHub: Settings -> Rules -> Rulesets -> $rulesetName"
