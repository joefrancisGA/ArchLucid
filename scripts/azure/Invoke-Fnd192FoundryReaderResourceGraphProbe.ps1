#Requires -Version 7.0
<#
.SYNOPSIS
  Read-only Resource Graph probe for Cognitive Services / Foundry child ARM types (FND-192 lab capture).

.DESCRIPTION
  Lists Microsoft.CognitiveServices account child types visible to the current principal.
  Use the same login as production-parity Reader collection. Does not mutate Azure.

.PARAMETER SubscriptionId
  Target subscription id (GUID).

.EXAMPLE
  ./scripts/azure/Invoke-Fnd192FoundryReaderResourceGraphProbe.ps1 -SubscriptionId '00000000-0000-0000-0000-000000000000'
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $SubscriptionId
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not (Get-Module -ListAvailable -Name Az.ResourceGraph))
{
    throw 'Az.ResourceGraph module is required. Install: Install-Module Az -Scope CurrentUser'
}

Import-Module Az.Accounts -ErrorAction Stop
Import-Module Az.ResourceGraph -ErrorAction Stop

$null = Get-AzContext -ErrorAction SilentlyContinue
if (-not (Get-AzContext))
{
    throw 'Run Connect-AzAccount (or use the same federated context as hosted collection) before probing.'
}

$query = @"
Resources
| where type startswith 'Microsoft.CognitiveServices/accounts/'
| project id, type, resourceGroup
| order by type asc, id asc
"@

# Resource Graph can paginate results via SkipToken; ensure we retrieve all rows.
$data = @()
$skipToken = $null

do
{
    if ([string]::IsNullOrWhiteSpace($skipToken))
    {
        $page = Search-AzGraph -Query $query -Subscription $SubscriptionId -First 1000
    }
    else
    {
        $page = Search-AzGraph -Query $query -Subscription $SubscriptionId -First 1000 -SkipToken $skipToken
    }

    if ($null -ne $page.Data)
    {
        $data += @($page.Data)
    }

    $skipToken = $page.SkipToken
}
while (-not [string]::IsNullOrWhiteSpace($skipToken))

[pscustomobject]@{
    capturedUtc    = (Get-Date).ToUniversalTime().ToString('o')
    subscriptionId = $SubscriptionId
    query          = $query.Trim()
    childTypeCount = $data.Count
    rows           = $data
} | ConvertTo-Json -Depth 8