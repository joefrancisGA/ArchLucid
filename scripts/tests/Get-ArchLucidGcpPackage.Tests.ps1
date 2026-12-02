#Requires -Version 7.0
# Run: Invoke-Pester -Strict 'scripts/tests/Get-ArchLucidGcpPackage.Tests.ps1'
Set-StrictMode -Version Latest

Describe 'Get-ArchLucidGcpPackage.ps1' {

    BeforeAll {
        [string]$script:repoRoot = Split-Path -Parent $PSScriptRoot
        [string]$script:extractorScript = Join-Path $script:repoRoot 'Get-ArchLucidGcpPackage.ps1'
    }

    It 'writes a schema-version-1 ZIP with manifest.json and resources.json in DryRun mode' {
        [string]$zipPath = Join-Path $TestDrive 'gcp-inventory.zip'

        & $script:extractorScript -OutputPath $zipPath -DryRun

        Test-Path -LiteralPath $zipPath | Should -Be $true

        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $archive = [System.IO.Compression.ZipFile]::OpenRead($zipPath)

        try {
            $entryNames = @($archive.Entries | ForEach-Object { $_.Name })
            $entryNames | Should -Contain 'manifest.json'
            $entryNames | Should -Contain 'resources.json'
            $entryNames | Should -Contain 'README.txt'

            $resourcesReader = [System.IO.StreamReader]::new($archive.GetEntry('resources.json').Open())
            try {
                $resources = [System.Text.Json.JsonDocument]::Parse($resourcesReader.ReadToEnd())
                try {
                    $resources.RootElement.ValueKind | Should -Be ([System.Text.Json.JsonValueKind]::Array)
                    $resources.RootElement.GetArrayLength() | Should -Be 1
                }
                finally {
                    $resources.Dispose()
                }
            }
            finally {
                $resourcesReader.Dispose()
            }


            $manifestEntry = $archive.GetEntry('manifest.json')
            $manifestStream = $manifestEntry.Open()
            $reader = New-Object System.IO.StreamReader($manifestStream)

            try {
                $manifestJson = $reader.ReadToEnd() | ConvertFrom-Json
                [int]$manifestJson.schemaVersion | Should -Be 1
                [string]$manifestJson.cloudProvider | Should -Be 'Gcp'
            }
            finally {
                $reader.Dispose()
                $manifestStream.Dispose()
            }
        }
        finally {
            $archive.Dispose()
        }
    }

    Context 'Customer-owned GCP CLI collection' {
        BeforeEach {
            $global:Tb876GcpMode = 'empty'
            function global:gcloud {
                $global:LASTEXITCODE = 0
                if ($args[0] -eq '--version') { return 'Google Cloud SDK test' }
                if ($args[0] -eq 'config' -and $args[1] -eq 'get-value') { return 'fixture-project' }
                if ($args[0] -ne 'asset' -or $args[1] -ne 'search-all-resources' -or
                    $args -notcontains '--scope=projects/fixture-project') {
                    $global:LASTEXITCODE = 2
                    return
                }
                if ($global:Tb876GcpMode -eq 'over-limit') {
                    return '[' + ((1..1001 | ForEach-Object {
                        '{"name":"//compute.googleapis.com/projects/fixture-project/zones/us-central1-a/instances/sample","assetType":"compute.googleapis.com/Instance"}'
                    }) -join ',') + ']'
                }
                if ($global:Tb876GcpMode -eq 'single') {
                    return '[{"name":"//compute.googleapis.com/projects/fixture-project/zones/us-central1-a/instances/sample","assetType":"compute.googleapis.com/Instance"}]'
                }
                return '[]'
            }
        }

        AfterEach {
            Remove-Item Function:global:gcloud -ErrorAction SilentlyContinue
            Remove-Variable -Name Tb876GcpMode -Scope Global -ErrorAction SilentlyContinue
        }

        It 'uses an explicit project scope and packages valid empty inventory' {
            $zipPath = Join-Path $TestDrive 'empty-gcp.zip'
            & $script:extractorScript -OutputPath $zipPath

            $archive = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
            try {
                $reader = [System.IO.StreamReader]::new($archive.GetEntry('resources.json').Open())
                try { $reader.ReadToEnd() | Should -Be '[]' }
                finally { $reader.Dispose() }
            }
            finally { $archive.Dispose() }
        }

        It 'packages a real-shaped singleton without inventing its missing location' {
            $global:Tb876GcpMode = 'single'
            $zipPath = Join-Path $TestDrive 'nested/single-gcp.zip'
            & $script:extractorScript -ProjectId 'fixture-project' -OutputPath $zipPath

            $archive = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
            try {
                $reader = [System.IO.StreamReader]::new($archive.GetEntry('resources.json').Open())
                try {
                    $rows = ConvertFrom-Json -InputObject $reader.ReadToEnd() -NoEnumerate
                    $rows.Count | Should -Be 1
                    $rows[0].resourceType | Should -Be 'compute.googleapis.com/Instance'
                    $rows[0].location | Should -Be ''
                }
                finally { $reader.Dispose() }
            }
            finally { $archive.Dispose() }
        }

        It 'rejects over-limit results rather than writing an incomplete ZIP' {
            $global:Tb876GcpMode = 'over-limit'
            $zipPath = Join-Path $TestDrive 'over-limit-gcp.zip'
            { & $script:extractorScript -ProjectId 'fixture-project' -OutputPath $zipPath } |
                Should -Throw '*1,000*'
            Test-Path -LiteralPath $zipPath | Should -BeFalse
        }
    }
}
