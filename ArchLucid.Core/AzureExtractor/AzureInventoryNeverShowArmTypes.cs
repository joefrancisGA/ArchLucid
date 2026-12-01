namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     ARM resource types omitted from inventory lists, resource counts, topology node materialization,
///     inventory diagram rendering, and drift comparison. Collectors may still read these rows to derive
///     companion association edges before filtering them out.
/// </summary>
public static class AzureInventoryNeverShowArmTypes
{
    public const string DiagramCollapseKind = "AlwaysDisposeArmType";

    public static readonly IReadOnlyList<string> CatalogArmTypes = Array.AsReadOnly<string>(
    [
        "Microsoft.Portal/dashboards",
        "Microsoft.OperationalInsights/workspaces",
        "Microsoft.Insights/activityLogAlerts",
        "Microsoft.Insights/metricAlerts",
        "Microsoft.Insights/workbooks",
        "Microsoft.Insights/scheduledQueryRules",
        "Microsoft.Insights/actionGroups",
        "Microsoft.Insights/dataCollectionRules",
        // Application Insights Failure Anomalies (FailureAnomaliesDetector) and other smart detectors.
        "Microsoft.AlertsManagement/smartDetectorAlertRules",
        "Microsoft.OperationsManagement/solutions",
        "Microsoft.Network/enterprisePolicies",
        "Microsoft.Network/dnszones",
        "Microsoft.Network/privateDnsZones",
        "Microsoft.Network/dnsResolvers",
        "Microsoft.Network/firewallPolicies",
        "Microsoft.Network/networkIntentPolicies",
        "Microsoft.Network/networkWatchers",
        "Microsoft.Network/networkWatchers/flowLogs",
        "Microsoft.ManagedIdentity/userAssignedIdentities",
        "Microsoft.Automation/automationAccounts",
        "Microsoft.Automation/automationAccounts/runbooks",
        "Microsoft.Compute/virtualMachines/extensions",
        "Microsoft.Compute/virtualMachineScaleSets/extensions",
        "Microsoft.Compute/disks",
        "Microsoft.Compute/sshPublicKeys",
        "Microsoft.HybridCompute/machines/extensions",
        "Microsoft.Maintenance/maintenanceConfigurations",
        "Microsoft.Maintenance/configurationAssignments",
        "Microsoft.Network/privateDnsZones/virtualNetworkLinks",
        "Microsoft.Network/dnsForwardingRulesets/virtualNetworkLinks",
        // Companion child used to emit PEERS_WITH; omit from inventory/diagram nodes.
        "Microsoft.Network/virtualNetworks/virtualNetworkPeerings",
        "Microsoft.Network/networkSecurityPerimeters/profiles",
        "Microsoft.Network/networkSecurityPerimeters/profiles/accessRules",
        "Microsoft.Network/networkSecurityPerimeters/resourceAssociations",
        "Microsoft.Insights/privateLinkScopes/scopedResources",
        "Microsoft.Web/serverFarms",
    ]);

    private static readonly string[] LastSegments =
    [
        "dashboards",
        "workspaces",
        "activitylogalerts",
        "metricalerts",
        "workbooks",
        "scheduledqueryrules",
        "actiongroups",
        "datacollectionrules",
        "smartdetectoralertrules",
        "solutions",
        "enterprisepolicies",
        "extensions",
        "disks",
        "sshpublickeys",
        "dnssettings",
        "dnszones",
        "privatednszones",
        "dnsresolvers",
        "firewallpolicies",
        "networkintentpolicies",
        "networkwatchers",
        "flowlogs",
        "userassignedidentities",
        "automationaccounts",
        "runbooks",
        "versions",
        "virtualnetworklinks",
        "virtualnetworkpeerings",
        "resourceassociations",
        "scopedresources",
        "accessrules",
        "maintenanceconfigurations",
        "configurationassignments",
        "serverfarms",
    ];

    public static readonly IReadOnlyList<string> ResourceTypeLastSegmentSuffixes = Array.AsReadOnly(LastSegments);

    public static bool ShouldOmitFromInventory(string? armType)
    {
        if (string.IsNullOrWhiteSpace(armType))
        {
            return false;
        }

        if (AzureInventoryDatabricksAccessConnector.IsWorkspaceType(armType))
        {
            return false;
        }

        if (CatalogArmTypes.Contains(armType, StringComparer.OrdinalIgnoreCase))
        {
            return true;
        }

        string lastSegment = armType
            .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .LastOrDefault() ?? string.Empty;

        return LastSegments.Contains(lastSegment, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     ARM ids are <c>.../{type}/{name}</c>. Drift Type uses the segment immediately before the name,
    ///     so omit checks must use that type last-segment when ResourceType is missing or not ARM-shaped.
    /// </summary>
    public static bool ShouldOmitAzureResourceId(string? azureResourceId)
    {
        if (string.IsNullOrWhiteSpace(azureResourceId))
        {
            return false;
        }

        string[] segments = azureResourceId.Split(
            '/',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (segments.Length < 2)
        {
            return false;
        }

        if (azureResourceId.Contains(
                "Microsoft.Databricks/workspaces/",
                StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string lastTypeSegment = segments[^2];
        return LastSegments.Contains(lastTypeSegment, StringComparer.OrdinalIgnoreCase);
    }

    public static bool ShouldOmitResource(
        string? resourceType,
        string? azureResourceId,
        IReadOnlySet<string>? privateLinkOnlyNicArmIds = null,
        bool retainIdentityDiagramArmTypes = false)
    {
        if (retainIdentityDiagramArmTypes && IsIdentityArmResourceType(resourceType))
        {
            return false;
        }

        if (ShouldOmitFromInventory(resourceType) || ShouldOmitAzureResourceId(azureResourceId))
        {
            return true;
        }

        if (AzureInventoryNeverShowSqlDatabaseNames.ShouldOmit(resourceType, azureResourceId))
        {
            return true;
        }

        if (!AzureInventoryPrivateLinkOnlyNicCatalog.IsNetworkInterface(resourceType, azureResourceId))
        {
            return false;
        }

        return AzureInventoryPrivateLinkOnlyNicCatalog.ShouldOmitNicArmId(azureResourceId, privateLinkOnlyNicArmIds);
    }

    internal static bool IsIdentityArmResourceType(string? resourceType)
    {
        if (string.IsNullOrWhiteSpace(resourceType))
        {
            return false;
        }

        return resourceType.Contains("managedidentity", StringComparison.OrdinalIgnoreCase)
            || resourceType.Contains("authorization", StringComparison.OrdinalIgnoreCase);
    }
}
