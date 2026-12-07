#Requires -Version 7.0
# Run: Invoke-Pester -Strict -EnableExit -Path 'scripts/tests/BlockBaselineDirtyEditHook.Tests.ps1'
Set-StrictMode -Version Latest

Describe 'block-baseline-dirty-edit hook fail-closed' {
    BeforeAll {
        [string]$script:repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
        [string]$script:cursorHook = Join-Path $script:repoRoot '.cursor/hooks/block-baseline-dirty-edit.ps1'
        [string]$script:codexHook = Join-Path $script:repoRoot '.codex/hooks/block-baseline-dirty-edit.ps1'

        function script:Invoke-BlockBaselineDirtyEditHook {
            param(
                [Parameter(Mandatory = $true)]
                [string] $HookScriptPath,

                [Parameter(Mandatory = $true)]
                [string] $ToolInputJson,

                [string] $WorkingDirectory = (Get-Location).Path
            )

            $previousLocation = Get-Location
            try {
                Set-Location -LiteralPath $WorkingDirectory
                $output = $ToolInputJson | & pwsh -NoProfile -ExecutionPolicy Bypass -File $HookScriptPath
                return ($output | ConvertFrom-Json)
            }
            finally {
                Set-Location -LiteralPath $previousLocation.Path
            }
        }

        function script:New-WriteToolPayload {
            param([string] $Path)
            return (@{
                    tool_name  = 'Write'
                    tool_input = @{ path = $Path }
                } | ConvertTo-Json -Compress)
        }
    }

    It 'denies edits when git repository root cannot be resolved' {
        $payload = New-WriteToolPayload -Path 'README.md'
        $result = Invoke-BlockBaselineDirtyEditHook -HookScriptPath $script:cursorHook -ToolInputJson $payload -WorkingDirectory $TestDrive

        $result.permission | Should -Be 'deny'
    }

    It 'denies edits when check-working-tree-path.ps1 is missing' {
        [string]$miniRepo = Join-Path $TestDrive 'mini-repo-missing-check'
        New-Item -ItemType Directory -Path $miniRepo -Force | Out-Null
        Push-Location $miniRepo
        try {
            git init -q | Out-Null
            git config user.email 'test@example.com'
            git config user.name 'Test'
            'readme' | Out-File -FilePath 'README.md' -Encoding utf8
            git add README.md | Out-Null
            git commit -m 'init' -q | Out-Null

            $payload = New-WriteToolPayload -Path 'README.md'
            $result = Invoke-BlockBaselineDirtyEditHook -HookScriptPath $script:cursorHook -ToolInputJson $payload -WorkingDirectory $miniRepo

            $result.permission | Should -Be 'deny'
        }
        finally {
            Pop-Location
        }
    }

    It 'denies edits when check-working-tree-path.ps1 exits non-zero' {
        [string]$miniRepo = Join-Path $TestDrive 'mini-repo-check-error'
        [string]$checkDir = Join-Path $miniRepo 'scripts/agent'
        New-Item -ItemType Directory -Path $checkDir -Force | Out-Null
        @'
exit 1
'@ | Set-Content -LiteralPath (Join-Path $checkDir 'check-working-tree-path.ps1') -Encoding utf8

        Push-Location $miniRepo
        try {
            git init -q | Out-Null
            git config user.email 'test@example.com'
            git config user.name 'Test'
            'readme' | Out-File -FilePath 'README.md' -Encoding utf8
            git add README.md | Out-Null
            git commit -m 'init' -q | Out-Null

            $payload = New-WriteToolPayload -Path 'README.md'
            $result = Invoke-BlockBaselineDirtyEditHook -HookScriptPath $script:cursorHook -ToolInputJson $payload -WorkingDirectory $miniRepo

            $result.permission | Should -Be 'deny'
        }
        finally {
            Pop-Location
        }
    }

    It 'allows edits when check-working-tree-path.ps1 exits zero' {
        [string]$miniRepo = Join-Path $TestDrive 'mini-repo-check-ok'
        [string]$checkDir = Join-Path $miniRepo 'scripts/agent'
        New-Item -ItemType Directory -Path $checkDir -Force | Out-Null
        @'
exit 0
'@ | Set-Content -LiteralPath (Join-Path $checkDir 'check-working-tree-path.ps1') -Encoding utf8

        Push-Location $miniRepo
        try {
            git init -q | Out-Null
            git config user.email 'test@example.com'
            git config user.name 'Test'
            'readme' | Out-File -FilePath 'README.md' -Encoding utf8
            git add README.md | Out-Null
            git commit -m 'init' -q | Out-Null

            $payload = New-WriteToolPayload -Path 'README.md'
            $result = Invoke-BlockBaselineDirtyEditHook -HookScriptPath $script:cursorHook -ToolInputJson $payload -WorkingDirectory $miniRepo

            $result.permission | Should -Be 'allow'
        }
        finally {
            Pop-Location
        }
    }

    It 'Codex hook copy matches cursor fail-closed behavior on check error' {
        [string]$miniRepo = Join-Path $TestDrive 'mini-repo-codex'
        [string]$checkDir = Join-Path $miniRepo 'scripts/agent'
        New-Item -ItemType Directory -Path $checkDir -Force | Out-Null
        'exit 1' | Set-Content -LiteralPath (Join-Path $checkDir 'check-working-tree-path.ps1') -Encoding utf8

        Push-Location $miniRepo
        try {
            git init -q | Out-Null
            git config user.email 'test@example.com'
            git config user.name 'Test'
            'x' | Out-File -FilePath 'a.txt' -Encoding utf8
            git add a.txt | Out-Null
            git commit -m 'init' -q | Out-Null

            $payload = New-WriteToolPayload -Path 'a.txt'
            $result = Invoke-BlockBaselineDirtyEditHook -HookScriptPath $script:codexHook -ToolInputJson $payload -WorkingDirectory $miniRepo

            $result.permission | Should -Be 'deny'
        }
        finally {
            Pop-Location
        }
    }
}