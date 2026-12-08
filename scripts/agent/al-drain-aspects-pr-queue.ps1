#Requires -Version 5.1
<#
.SYNOPSIS
  Rebase open Aspects/Test Aspects PRs onto origin/master and merge when mergeable.

.DESCRIPTION
  Oldest PR first: fetch head, merge origin/master in a temp worktree, run ledger union resolver,
  push with lease, then gh pr merge --admin. Stops on hard failures unless -ContinueOnError.
#>
[CmdletBinding()]
param(
    [ValidateRange(1, 500)]
    [int] $Limit = 100,

    [ValidateRange(1, 200)]
    [int] $MaxPullRequests = 80,

    [switch] $ContinueOnError,

    [switch] $DryRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = (git rev-parse --show-toplevel).Trim()
$worktreeParent = Join-Path ([System.IO.Path]::GetTempPath()) 'al-aspects-drain-worktrees'
$resolver = Join-Path $repoRoot 'scripts/agent/al_aspects_resolve_merge_conflicts.py'

function Get-OpenPullRequests {
    param([int] $BatchLimit)

    $raw = gh pr list --state open --limit $BatchLimit --json number,title,mergeable,mergeStateStatus,headRefName
    $items = @($raw | ConvertFrom-Json)

    return @($items | Sort-Object { [int]$_.number })
}

function Merge-PullRequestAdmin {
    param([int] $Number)

    & gh pr merge $Number --merge --admin
    $exitCode = $LASTEXITCODE

    if ($exitCode -eq 0) {
        return $true
    }

    $sha = (gh pr view $Number --json headRefOid --jq .headRefOid).Trim()
    $payload = @{
        merge_method   = 'merge'
        merge_action   = 'direct_merge'
        bypass_rules   = $true
        sha            = $sha
    } | ConvertTo-Json -Compress

    $asyncRaw = $payload | gh api -X PUT "repos/{owner}/{repo}/pulls/$Number/merge-async" --input - 2>&1
    $asyncExit = $LASTEXITCODE

    if ($asyncExit -ne 0) {
        Write-Warning ("merge-async failed for PR #{0}: {1}" -f $Number, $asyncRaw)
        return $false
    }

    Write-Host ("  merge-async accepted for PR #{0}: {1}" -f $Number, $asyncRaw)
    Start-Sleep -Seconds 15

    $state = (gh pr view $Number --json state --jq .state).Trim()

    return ($state -eq 'MERGED')
}

function Integrate-And-PushPullRequest {
    param(
        [int] $Number,
        [string] $HeadRef
    )

    $wtPath = Join-Path $worktreeParent "pr-$Number"
    $localBranch = "al-drain/pr-$Number"

    if (Test-Path -LiteralPath $wtPath) {
        git worktree remove --force $wtPath 2>$null
    }

    New-Item -ItemType Directory -Force -Path $worktreeParent | Out-Null
    git fetch origin $HeadRef master 2>&1 | Write-Host
    git branch -D $localBranch 2>$null | Out-Null
    git worktree add -B $localBranch $wtPath "origin/$HeadRef" 2>&1 | Write-Host

    Push-Location $wtPath

    try {
        git merge origin/master --no-edit 2>&1 | Write-Host
        $mergeExit = $LASTEXITCODE

        if ($mergeExit -ne 0) {
            python3 $resolver --repo $wtPath
            $resolveExit = $LASTEXITCODE

            if ($resolveExit -ne 0) {
                throw "Conflict resolver failed for PR #$Number (exit $resolveExit)."
            }

            git rev-parse -q --verify MERGE_HEAD 2>$null | Out-Null

            if ($LASTEXITCODE -ne 0) {
                throw "Merge failed for PR #$Number and MERGE_HEAD is missing."
            }

            git commit --no-edit 2>&1 | Write-Host

            if ($LASTEXITCODE -ne 0) {
                git commit -m "Merge origin/master into $HeadRef (aspects queue drain)" 2>&1 | Write-Host
            }
        }

        git push origin "HEAD:$HeadRef" --force-with-lease 2>&1 | Write-Host

        if ($LASTEXITCODE -ne 0) {
            throw "git push failed for PR #$Number."
        }
    }
    finally {
        Pop-Location
        git worktree remove --force $wtPath 2>$null | Out-Null
        git branch -D $localBranch 2>$null | Out-Null
    }
}

$processed = 0
$integrated = New-Object System.Collections.Generic.List[int]
$merged = New-Object System.Collections.Generic.List[int]
$failed = New-Object System.Collections.Generic.List[string]

$open = Get-OpenPullRequests -BatchLimit $Limit

foreach ($pr in $open) {
    if ($processed -ge $MaxPullRequests) {
        break
    }

    $n = [int]$pr.number
    $processed++

    if ($DryRun) {
        Write-Host ("[dry-run] PR #{0} mergeable={1} head={2} — {3}" -f $n, $pr.mergeable, $pr.headRefName, $pr.title)
        continue
    }

    if ($pr.mergeable -eq 'MERGEABLE') {
        if (Merge-PullRequestAdmin -Number $n) {
            Write-Host ("  merged #{0} (already mergeable)" -f $n)
            $merged.Add($n) | Out-Null
            continue
        }
    }

    try {
        Integrate-And-PushPullRequest -Number $n -HeadRef $pr.headRefName
        $integrated.Add($n) | Out-Null
        Start-Sleep -Seconds 2
        if (-not (Merge-PullRequestAdmin -Number $n)) {
            throw "gh pr merge failed after integrate for #$n."
        }

        Write-Host ("  integrated + merged #{0} — {1}" -f $n, $pr.title)
        $merged.Add($n) | Out-Null
        Start-Sleep -Seconds 1
    }
    catch {
        $msg = $_.Exception.Message
        Write-Warning ("PR #{0} failed: {1}" -f $n, $msg)
        $failed.Add("PR #$n $msg") | Out-Null

        if (-not $ContinueOnError) {
            break
        }
    }
}

Write-Host ''
Write-Host ('Integrated: {0}  Merged: {1}  Failed: {2}' -f $integrated.Count, $merged.Count, $failed.Count)
$failed | ForEach-Object { Write-Host $_ }

$remaining = @(Get-OpenPullRequests -BatchLimit $Limit)
Write-Host ("Still open: {0}" -f $remaining.Count)

if ($remaining.Count -gt 0) {
    exit 4
}

exit 0