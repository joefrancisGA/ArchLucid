#Requires -Version 7.0
# Run: Invoke-Pester -Strict 'scripts/tests/Get-ArchLucidAwsPackage.Tests.ps1'
Set-StrictMode -Version Latest

Describe 'Get-ArchLucidAwsPackage.ps1' {

    BeforeAll {
        [string]$script:repoRoot = Split-Path -Parent $PSScriptRoot
        [string]$script:extractorScript = Join-Path $script:repoRoot 'Get-ArchLucidAwsPackage.ps1'
    }

    It 'writes a schema-version-1 ZIP with manifest.json and resources.json in DryRun mode' {
        [string]$zipPath = Join-Path $TestDrive 'aws-inventory.zip'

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
                [string]$manifestJson.cloudProvider | Should -Be 'Aws'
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

    Context 'Customer-owned AWS CLI collection' {
        BeforeEach {
            $global:Tb876AwsMode = 'normal'
            function global:aws {
                $global:LASTEXITCODE = 0
                if ($args[0] -eq '--version') { return 'aws-cli/2.test' }
                if ($args[0] -eq 'sts' -and $args[1] -eq 'get-caller-identity') {
                    return '{"Account":"123456789012"}'
                }
                if ($args[0] -ne 'resource-explorer-2' -or $args[1] -ne 'search') {
                    throw 'Unexpected AWS CLI command in fixture.'
                }
                if ($args -contains '--max-results' -or $args -notcontains '--page-size' -or
                    $args -notcontains 'accountid:123456789012') {
                    $global:LASTEXITCODE = 2
                    return
                }
                if ($global:Tb876AwsMode -eq 'region-error' -and $args -contains 'us-west-2') {
                    $global:LASTEXITCODE = 1
                    return
                }
                if ($global:Tb876AwsMode -eq 'empty') {
                    return '{"Count":{"Complete":true,"TotalResources":0},"Resources":[]}'
                }
                if ($global:Tb876AwsMode -eq 'incomplete') {
                    return '{"Count":{"Complete":false,"TotalResources":1000},"Resources":[]}'
                }
                return '{"Count":{"Complete":true,"TotalResources":1},"Resources":[{"Arn":"arn:aws:ec2:us-east-2:123456789012:instance/i-example","OwningAccountId":"123456789012","Region":"us-east-2","ResourceType":"ec2:instance"}]}'
            }
        }

        AfterEach {
            Remove-Item Function:global:aws -ErrorAction SilentlyContinue
            Remove-Variable -Name Tb876AwsMode -Scope Global -ErrorAction SilentlyContinue
        }

        It 'uses supported account-scoped search and packages valid empty inventory' {
            $global:Tb876AwsMode = 'empty'
            $zipPath = Join-Path $TestDrive 'empty-aws.zip'
            & $script:extractorScript -AccountId '123456789012' -OutputPath $zipPath

            $archive = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
            try {
                $reader = [System.IO.StreamReader]::new($archive.GetEntry('resources.json').Open())
                try { $reader.ReadToEnd() | Should -Be '[]' }
                finally { $reader.Dispose() }
            }
            finally { $archive.Dispose() }
        }

        It 'deduplicates the same resource across queried views and keeps its observed region' {
            $zipPath = Join-Path $TestDrive 'aws-multiple-views.zip'
            & $script:extractorScript -Regions 'us-east-1','us-west-2' -OutputPath $zipPath

            $archive = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
            try {
                $reader = [System.IO.StreamReader]::new($archive.GetEntry('resources.json').Open())
                try {
                    $rows = ConvertFrom-Json -InputObject $reader.ReadToEnd() -NoEnumerate
                    $rows.Count | Should -Be 1
                    $rows[0].location | Should -Be 'us-east-2'
                }
                finally { $reader.Dispose() }
            }
            finally { $archive.Dispose() }
        }

        It 'rejects an AWS account label that disagrees with caller identity' {
            $zipPath = Join-Path $TestDrive 'wrong-account.zip'
            { & $script:extractorScript -AccountId '234567890123' -OutputPath $zipPath } |
                Should -Throw '*caller account*'
            Test-Path -LiteralPath $zipPath | Should -BeFalse
        }

        It 'does not produce a partial package when a requested region fails' {
            $global:Tb876AwsMode = 'region-error'
            $zipPath = Join-Path $TestDrive 'partial-aws.zip'
            { & $script:extractorScript -Regions 'us-east-1','us-west-2' -OutputPath $zipPath } |
                Should -Throw '*us-west-2*'
            Test-Path -LiteralPath $zipPath | Should -BeFalse
        }

        It 'rejects incomplete Resource Explorer results rather than treating them as empty' {
            $global:Tb876AwsMode = 'incomplete'
            $zipPath = Join-Path $TestDrive 'incomplete-aws.zip'
            { & $script:extractorScript -OutputPath $zipPath } | Should -Throw '*incomplete*'
            Test-Path -LiteralPath $zipPath | Should -BeFalse
        }
    }
}
