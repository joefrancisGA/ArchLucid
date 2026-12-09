using ArchLucid.Core.AzureExtractor;

namespace ArchLucid.Integrations.AzureExtractor;

internal static partial class HostedAzureInventoryNetworkAssociationBuilder
{
    public static IReadOnlyList<HostedAzureArmNetworkAssociationRecord> BuildPolicyAssignmentScopeAssociations(
        IReadOnlyList<HostedAzureArmPolicyAssignmentRecord> policyAssignments)
    {
        ArgumentNullException.ThrowIfNull(policyAssignments);

        List<HostedAzureArmNetworkAssociationRecord> rows = [];
        HashSet<string> keys = new(StringComparer.OrdinalIgnoreCase);

        foreach (HostedAzureArmPolicyAssignmentRecord assignment in policyAssignments)
        {
            if (string.IsNullOrWhiteSpace(assignment.AssignmentId))
            {
                continue;
            }

            AddArmIdRow(
                rows,
                keys,
                assignment.AssignmentId,
                FirstArmId(assignment.Scope),
                AzureInventoryRelationshipAssociationTypes.PolicyAssignmentToScope);
        }

        return rows;
    }

    private static void AddAssociationTailBatch29(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        AddApimCertificateKeyVaultAssociations(resource, rows, keys);
        AddActionGroupArmReceiverAssociations(resource, rows, keys);
        AddActivityLogAlertActionGroupAssociations(resource, rows, keys);
        AddActivityLogAlertScopeAssociations(resource, rows, keys);
        AddScheduledQueryRuleActionGroupAssociations(resource, rows, keys);
        AddScheduledQueryRuleWorkspaceAssociations(resource, rows, keys);
        AddDataCollectionRuleEndpointAssociations(resource, rows, keys);
        AddLogAnalyticsDataExportAssociations(resource, rows, keys);
        AddAlertProcessingRuleScopeAssociations(resource, rows, keys);
        AddMaintenanceAssignmentConfigurationAssociations(resource, rows, keys);
        AddBackupInstancePolicyAssociations(resource, rows, keys);
        AddStorageSyncCloudEndpointAssociations(resource, rows, keys);
        AddSqlVulnerabilityAssessmentStorageAssociations(resource, rows, keys);
        AddPolicyAssignmentScopeAssociations(resource, rows, keys);
        AddAppConfigurationReplicaStoreAssociations(resource, rows, keys);
        AddDigitalTwinsEventHubAssociations(resource, rows, keys);
        AddBotServiceApplicationInsightsAssociations(resource, rows, keys);
    }

    private static void AddApimCertificateKeyVaultAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.ApiManagement/", StringComparison.OrdinalIgnoreCase)
            || resource.ResourceId.IndexOf("/certificates/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string? secretId = TryReadJsonPath(TryReadProperty(resource.Properties, "keyVault"), "secretIdentifier");
        string? keyVaultId = TryInferKeyVaultArmIdFromUri(resource.ResourceId, secretId);

        AddArmIdRow(rows, keys, resource.ResourceId, keyVaultId, AzureInventoryRelationshipAssociationTypes.ApimCertificateToKeyVault);
    }

    private static void AddActionGroupArmReceiverAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Insights/actionGroups", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AddNamedArmTargets(
            resource,
            rows,
            keys,
            TryReadProperty(resource.Properties, "logicAppReceivers"),
            AzureInventoryRelationshipAssociationTypes.ActionGroupToArmReceiver,
            "resourceId");
        AddNamedArmTargets(
            resource,
            rows,
            keys,
            TryReadProperty(resource.Properties, "azureFunctionReceivers"),
            AzureInventoryRelationshipAssociationTypes.ActionGroupToArmReceiver,
            "functionAppResourceId",
            "resourceId");
        AddNamedArmTargets(
            resource,
            rows,
            keys,
            TryReadProperty(resource.Properties, "automationRunbookReceivers"),
            AzureInventoryRelationshipAssociationTypes.ActionGroupToArmReceiver,
            "automationAccountId",
            "webhookResourceId");
    }

    private static void AddActivityLogAlertActionGroupAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Insights/activityLogAlerts", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AddNamedArmTargets(
            resource,
            rows,
            keys,
            TryReadProperty(resource.Properties, "actions"),
            AzureInventoryRelationshipAssociationTypes.ActivityLogAlertToActionGroup,
            "actionGroupId");
    }

    private static void AddActivityLogAlertScopeAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Insights/activityLogAlerts", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string scopeId in ReadJsonArmIds(TryReadProperty(resource.Properties, "scopes")))
        {
            AddArmIdRow(rows, keys, resource.ResourceId, scopeId, AzureInventoryRelationshipAssociationTypes.ActivityLogAlertToScope);
        }
    }

    private static void AddScheduledQueryRuleActionGroupAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Insights/scheduledQueryRules", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AddNamedArmTargets(
            resource,
            rows,
            keys,
            TryReadProperty(resource.Properties, "actions"),
            AzureInventoryRelationshipAssociationTypes.ScheduledQueryRuleToActionGroup,
            "actionGroupId",
            "actionGroups");
        AddNamedArmTargets(
            resource,
            rows,
            keys,
            TryReadProperty(resource.Properties, "action"),
            AzureInventoryRelationshipAssociationTypes.ScheduledQueryRuleToActionGroup,
            "actionGroup",
            "actionGroupId");
    }

    private static void AddScheduledQueryRuleWorkspaceAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Insights/scheduledQueryRules", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? dataSourceId = FirstArmId(TryReadJsonPath(TryReadProperty(resource.Properties, "source"), "dataSourceId"));

        if (IsLogAnalyticsWorkspaceId(dataSourceId))
        {
            AddArmIdRow(rows, keys, resource.ResourceId, dataSourceId, AzureInventoryRelationshipAssociationTypes.ScheduledQueryRuleToWorkspace);
        }

        foreach (string scopeId in ReadJsonArmIds(TryReadProperty(resource.Properties, "scopes")))
        {
            if (!IsLogAnalyticsWorkspaceId(scopeId))
            {
                continue;
            }

            AddArmIdRow(rows, keys, resource.ResourceId, scopeId, AzureInventoryRelationshipAssociationTypes.ScheduledQueryRuleToWorkspace);
        }
    }

    private static void AddDataCollectionRuleEndpointAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Insights/dataCollectionRules", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? endpointId = FirstArmId(TryReadProperty(resource.Properties, "dataCollectionEndpointId"));

        AddArmIdRow(rows, keys, resource.ResourceId, endpointId, AzureInventoryRelationshipAssociationTypes.DataCollectionRuleToEndpoint);
    }

    private static void AddLogAnalyticsDataExportAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (resource.ResourceId.IndexOf("/dataExports/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string workspaceId = StripAtFirstMarker(resource.ResourceId, "/dataExports/");

        foreach (string destinationId in ReadNamedArmIds(TryReadProperty(resource.Properties, "destination"), "resourceId"))
        {
            AddArmIdRow(rows, keys, workspaceId, destinationId, AzureInventoryRelationshipAssociationTypes.LogAnalyticsDataExportToDestination);
        }
    }

    private static void AddAlertProcessingRuleScopeAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.AlertsManagement/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (!resource.ResourceType.Contains("alertProcessingRules", StringComparison.OrdinalIgnoreCase)
            && !resource.ResourceType.Contains("actionRules", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string scopeId in ReadJsonArmIds(TryReadProperty(resource.Properties, "scopes")))
        {
            AddArmIdRow(rows, keys, resource.ResourceId, scopeId, AzureInventoryRelationshipAssociationTypes.AlertProcessingRuleToScope);
        }
    }

    private static void AddMaintenanceAssignmentConfigurationAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (resource.ResourceId.IndexOf("/configurationAssignments/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string assignedResourceId = StripAtFirstMarker(
            resource.ResourceId,
            "/providers/Microsoft.Maintenance/configurationAssignments/");
        string? configurationId = FirstArmId(TryReadProperty(resource.Properties, "maintenanceConfigurationId"));

        AddArmIdRow(
            rows,
            keys,
            assignedResourceId,
            configurationId,
            AzureInventoryRelationshipAssociationTypes.MaintenanceAssignmentToConfiguration);
    }

    private static void AddBackupInstancePolicyAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (resource.ResourceId.IndexOf("/backupInstances/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string? policyId = FirstArmId(TryReadJsonPath(TryReadProperty(resource.Properties, "policyInfo"), "policyId"));

        AddArmIdRow(rows, keys, resource.ResourceId, policyId, AzureInventoryRelationshipAssociationTypes.BackupInstanceToPolicy);
    }

    private static void AddStorageSyncCloudEndpointAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.StorageSync/", StringComparison.OrdinalIgnoreCase)
            || resource.ResourceId.IndexOf("/cloudEndpoints/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string? storageId = FirstArmId(TryReadProperty(resource.Properties, "storageAccountResourceId", "storageAccountId"));

        AddArmIdRow(rows, keys, resource.ResourceId, storageId, AzureInventoryRelationshipAssociationTypes.StorageSyncCloudEndpointToStorage);
    }

    private static void AddSqlVulnerabilityAssessmentStorageAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.Sql/", StringComparison.OrdinalIgnoreCase)
            || !resource.ResourceType.Contains("vulnerabilityAssessments", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? storageId = TryInferStorageAccountArmIdFromUri(
            resource.ResourceId,
            TryReadProperty(resource.Properties, "storageContainerPath"));

        AddArmIdRow(rows, keys, resource.ResourceId, storageId, AzureInventoryRelationshipAssociationTypes.SqlVulnerabilityAssessmentToStorage);
    }

    private static void AddPolicyAssignmentScopeAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.Authorization/policyAssignments", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? scopeId = FirstArmId(TryReadProperty(resource.Properties, "scope"));

        AddArmIdRow(rows, keys, resource.ResourceId, scopeId, AzureInventoryRelationshipAssociationTypes.PolicyAssignmentToScope);
    }

    private static void AddAppConfigurationReplicaStoreAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.AppConfiguration/", StringComparison.OrdinalIgnoreCase)
            || resource.ResourceId.IndexOf("/replicas/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string storeId = StripAtFirstMarker(resource.ResourceId, "/replicas/");

        if (storeId.Equals(resource.ResourceId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AddArmIdRow(rows, keys, resource.ResourceId, storeId, AzureInventoryRelationshipAssociationTypes.AppConfigurationReplicaToStore);
    }

    private static void AddDigitalTwinsEventHubAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.DigitalTwins/", StringComparison.OrdinalIgnoreCase)
            || resource.ResourceId.IndexOf("/endpoints/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string? eventHubId = FirstArmId(TryReadProperty(resource.Properties, "eventHubResourceId", "resourceId"));

        AddArmIdRow(rows, keys, resource.ResourceId, eventHubId, AzureInventoryRelationshipAssociationTypes.DigitalTwinsToEventHub);
    }

    private static void AddBotServiceApplicationInsightsAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.BotService/botServices", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? insightsId = FirstArmId(TryReadProperty(
            resource.Properties,
            "applicationInsightsResourceId",
            "appInsightsResourceId",
            "developerAppInsightsResourceId"));

        AddArmIdRow(rows, keys, resource.ResourceId, insightsId, AzureInventoryRelationshipAssociationTypes.BotServiceToApplicationInsights);
    }

    private static void AddNamedArmTargets(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys,
        string? json,
        string associationType,
        params string[] propertyNames)
    {
        foreach (string targetId in ReadNamedArmIds(json, propertyNames))
        {
            AddArmIdRow(rows, keys, resource.ResourceId, targetId, associationType);
        }
    }

    private static bool IsLogAnalyticsWorkspaceId(string? resourceId)
    {
        return !string.IsNullOrWhiteSpace(resourceId)
            && resourceId.Contains("/Microsoft.OperationalInsights/workspaces/", StringComparison.OrdinalIgnoreCase);
    }
}
