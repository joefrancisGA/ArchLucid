using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

using Azure.Core;

namespace ArchLucid.Integrations.AzureExtractor;

/// <summary>
///     Batch 26 association rows. Kept beside the builder so the long tail does not grow the original method list.
/// </summary>
internal static partial class HostedAzureInventoryNetworkAssociationBuilder
{
    private static void AddAssociationTailBatch26(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        AddFirewallPolicyKeyVaultAssociations(resource, rows, keys);
        AddFirewallPolicyBasePolicyAssociations(resource, rows, keys);
        AddSqlAuditingStorageAssociations(resource, rows, keys);
        AddSqlManagedInstanceFailoverPartnerAssociations(resource, rows, keys);
        AddCosmosRestoreSourceAssociations(resource, rows, keys);
        AddKustoDatabaseLeaderClusterAssociations(resource, rows, keys);
        AddBatchAccountKeyVaultAssociations(resource, rows, keys);
        AddNetAppVolumeSnapshotPolicyAssociations(resource, rows, keys);
        AddNetAppVolumeRemoteVolumeAssociations(resource, rows, keys);
        AddManagedClusterDiskEncryptionSetAssociations(resource, rows, keys);
        AddContainerAppContainerRegistryAssociations(resource, rows, keys);
        AddApimNamedValueKeyVaultAssociations(resource, rows, keys);
        AddApimLoggerDestinationAssociations(resource, rows, keys);
        AddMetricAlertActionGroupAssociations(resource, rows, keys);
        AddMetricAlertScopeAssociations(resource, rows, keys);
        AddAutoscaleSettingTargetAssociations(resource, rows, keys);
        AddLogAnalyticsLinkedStorageAssociations(resource, rows, keys);
        AddDataCollectionRuleAssociationAssociations(resource, rows, keys);
        AddBackupInstanceDataSourceAssociations(resource, rows, keys);
        AddImageTemplateSharedGalleryAssociations(resource, rows, keys);
    }

    private static void AddFirewallPolicyKeyVaultAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!IsFirewallPolicyResource(resource))
        {
            return;
        }

        string? transportSecurityJson = TryReadProperty(resource.Properties, "transportSecurity");

        if (string.IsNullOrWhiteSpace(transportSecurityJson))
        {
            return;
        }

        string? secretId = TryReadJsonPath(transportSecurityJson, "certificateAuthority", "keyVaultSecretId");
        string? keyVaultId = TryInferKeyVaultArmIdFromUri(resource.ResourceId, secretId);

        AddArmIdRow(rows, keys, resource.ResourceId, keyVaultId, AzureInventoryRelationshipAssociationTypes.FirewallPolicyToKeyVault);
    }

    private static void AddFirewallPolicyBasePolicyAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!IsFirewallPolicyResource(resource))
        {
            return;
        }

        string? basePolicyId = FirstArmId(TryReadProperty(resource.Properties, "basePolicy.id", "basePolicy"));

        AddArmIdRow(rows, keys, resource.ResourceId, basePolicyId, AzureInventoryRelationshipAssociationTypes.FirewallPolicyToBasePolicy);
    }

    private static void AddSqlAuditingStorageAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (resource.ResourceId.IndexOf("/auditingSettings/", StringComparison.OrdinalIgnoreCase) < 0
            && resource.ResourceId.IndexOf("/extendedAuditingSettings/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string? storageId = FirstArmId(TryReadProperty(resource.Properties, "storageAccountResourceId"));

        if (string.IsNullOrWhiteSpace(storageId))
        {
            storageId = TryInferStorageAccountArmIdFromUri(
                resource.ResourceId,
                TryReadProperty(resource.Properties, "storageEndpoint"));
        }

        string fromId = StripAtFirstMarker(
            resource.ResourceId,
            "/extendedAuditingSettings/",
            "/auditingSettings/");

        AddArmIdRow(rows, keys, fromId, storageId, AzureInventoryRelationshipAssociationTypes.SqlAuditingToStorage);
    }

    private static void AddSqlManagedInstanceFailoverPartnerAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (resource.ResourceId.IndexOf("/instanceFailoverGroups/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string? pairsJson = TryReadProperty(resource.Properties, "managedInstancePairs");

        if (string.IsNullOrWhiteSpace(pairsJson))
        {
            return;
        }

        foreach (string partnerId in ReadJsonArmIds(pairsJson, "partnerManagedInstanceId"))
        {
            AddArmIdRow(
                rows,
                keys,
                resource.ResourceId,
                partnerId,
                AzureInventoryRelationshipAssociationTypes.SqlManagedInstanceFailoverToPartner);
        }
    }

    private static void AddCosmosRestoreSourceAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("databaseAccounts", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? restoreJson = TryReadProperty(resource.Properties, "restoreParameters");
        string? restoreSource = FirstArmId(TryReadJsonPath(restoreJson, "restoreSource"));

        AddArmIdRow(
            rows,
            keys,
            resource.ResourceId,
            restoreSource,
            AzureInventoryRelationshipAssociationTypes.CosmosAccountToRestoreSource);
    }

    private static void AddKustoDatabaseLeaderClusterAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.Kusto/clusters/databases", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? leaderId = FirstArmId(TryReadProperty(resource.Properties, "leaderClusterResourceId"));

        AddArmIdRow(
            rows,
            keys,
            resource.ResourceId,
            leaderId,
            AzureInventoryRelationshipAssociationTypes.KustoDatabaseToLeaderCluster);
    }

    private static void AddBatchAccountKeyVaultAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Batch/batchAccounts", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? encryptionJson = TryReadProperty(resource.Properties, "encryption");
        string? keyUri = TryReadJsonPath(encryptionJson, "keyVaultProperties", "keyIdentifier");
        string? keyVaultId = TryInferKeyVaultArmIdFromUri(resource.ResourceId, keyUri);

        AddArmIdRow(rows, keys, resource.ResourceId, keyVaultId, AzureInventoryRelationshipAssociationTypes.BatchAccountToKeyVault);
    }

    private static void AddNetAppVolumeSnapshotPolicyAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!IsNetAppVolume(resource))
        {
            return;
        }

        string? dataProtectionJson = TryReadProperty(resource.Properties, "dataProtection");
        string? policyId = FirstArmId(TryReadJsonPath(dataProtectionJson, "snapshot", "snapshotPolicyId"));

        AddArmIdRow(
            rows,
            keys,
            resource.ResourceId,
            policyId,
            AzureInventoryRelationshipAssociationTypes.NetAppVolumeToSnapshotPolicy);
    }

    private static void AddNetAppVolumeRemoteVolumeAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!IsNetAppVolume(resource))
        {
            return;
        }

        string? dataProtectionJson = TryReadProperty(resource.Properties, "dataProtection");
        string? remoteVolumeId = FirstArmId(TryReadJsonPath(dataProtectionJson, "replication", "remoteVolumeResourceId"));

        AddArmIdRow(
            rows,
            keys,
            resource.ResourceId,
            remoteVolumeId,
            AzureInventoryRelationshipAssociationTypes.NetAppVolumeToRemoteVolume);
    }

    private static void AddManagedClusterDiskEncryptionSetAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("managedClusters", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? poolsJson = TryReadProperty(resource.Properties, "agentPoolProfiles");

        foreach (string diskEncryptionSetId in ReadJsonArmIds(poolsJson, "diskEncryptionSetID", "diskEncryptionSetId"))
        {
            AddArmIdRow(
                rows,
                keys,
                resource.ResourceId,
                diskEncryptionSetId,
                AzureInventoryRelationshipAssociationTypes.ManagedClusterToDiskEncryptionSet);
        }
    }

    private static void AddContainerAppContainerRegistryAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.App/containerApps", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? configurationJson = TryReadProperty(resource.Properties, "configuration");

        foreach (string server in ReadJsonStringValues(configurationJson, "registries", "server"))
        {
            string? registryId = TryInferContainerRegistryArmId(resource.ResourceId, server);

            AddArmIdRow(
                rows,
                keys,
                resource.ResourceId,
                registryId,
                AzureInventoryRelationshipAssociationTypes.ContainerAppToContainerRegistry);
        }
    }

    private static void AddApimNamedValueKeyVaultAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (resource.ResourceId.IndexOf("/namedValues/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string? keyVaultJson = TryReadProperty(resource.Properties, "keyVault");
        string? secretId = TryReadJsonPath(keyVaultJson, "secretIdentifier");
        string? keyVaultId = TryInferKeyVaultArmIdFromUri(resource.ResourceId, secretId);

        AddArmIdRow(rows, keys, resource.ResourceId, keyVaultId, AzureInventoryRelationshipAssociationTypes.ApimNamedValueToKeyVault);
    }

    private static void AddApimLoggerDestinationAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.ApiManagement", StringComparison.OrdinalIgnoreCase)
            || resource.ResourceId.IndexOf("/loggers/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string? destinationId = FirstArmId(TryReadProperty(resource.Properties, "resourceId"));

        if (string.IsNullOrWhiteSpace(destinationId))
        {
            destinationId = FirstArmId(TryReadJsonPath(TryReadProperty(resource.Properties, "credentials"), "resourceId"));
        }

        AddArmIdRow(rows, keys, resource.ResourceId, destinationId, AzureInventoryRelationshipAssociationTypes.ApimLoggerToDestination);
    }

    private static void AddMetricAlertActionGroupAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Insights/metricalerts", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string actionGroupId in ReadJsonArmIds(TryReadProperty(resource.Properties, "actions"), "actionGroupId"))
        {
            AddArmIdRow(
                rows,
                keys,
                resource.ResourceId,
                actionGroupId,
                AzureInventoryRelationshipAssociationTypes.MetricAlertToActionGroup);
        }
    }

    private static void AddMetricAlertScopeAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Insights/metricalerts", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string scopeId in ReadJsonArmIds(TryReadProperty(resource.Properties, "scopes")))
        {
            AddArmIdRow(rows, keys, resource.ResourceId, scopeId, AzureInventoryRelationshipAssociationTypes.MetricAlertToScope);
        }
    }

    private static void AddAutoscaleSettingTargetAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Insights/autoscalesettings", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? targetId = FirstArmId(TryReadProperty(resource.Properties, "targetResourceUri"));

        AddArmIdRow(rows, keys, resource.ResourceId, targetId, AzureInventoryRelationshipAssociationTypes.AutoscaleSettingToTarget);
    }

    private static void AddLogAnalyticsLinkedStorageAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (resource.ResourceId.IndexOf("/linkedStorageAccounts/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string workspaceId = StripAtFirstMarker(resource.ResourceId, "/linkedStorageAccounts/");

        foreach (string storageId in ReadJsonArmIds(TryReadProperty(resource.Properties, "storageAccountIds")))
        {
            AddArmIdRow(
                rows,
                keys,
                workspaceId,
                storageId,
                AzureInventoryRelationshipAssociationTypes.LogAnalyticsLinkedStorage);
        }
    }

    private static void AddDataCollectionRuleAssociationAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (resource.ResourceId.IndexOf("/dataCollectionRuleAssociations/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string? ruleId = FirstArmId(TryReadProperty(resource.Properties, "dataCollectionRuleId"));
        string scopedResourceId = StripAtFirstMarker(
            resource.ResourceId,
            "/providers/Microsoft.Insights/dataCollectionRuleAssociations/");

        AddArmIdRow(
            rows,
            keys,
            scopedResourceId,
            ruleId,
            AzureInventoryRelationshipAssociationTypes.DataCollectionRuleAssociationToRule);
    }

    private static void AddBackupInstanceDataSourceAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (resource.ResourceId.IndexOf("/backupInstances/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string? dataSourceJson = TryReadProperty(resource.Properties, "dataSource");
        string? dataSourceId = FirstArmId(TryReadJsonPath(dataSourceJson, "resourceId"));

        if (string.IsNullOrWhiteSpace(dataSourceId))
        {
            dataSourceId = FirstArmId(TryReadJsonPath(dataSourceJson, "resourceID"));
        }

        AddArmIdRow(
            rows,
            keys,
            resource.ResourceId,
            dataSourceId,
            AzureInventoryRelationshipAssociationTypes.BackupInstanceToDataSource);
    }

    private static void AddImageTemplateSharedGalleryAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.VirtualMachineImages/imageTemplates", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string galleryImageId in ReadJsonArmIds(TryReadProperty(resource.Properties, "distribute"), "galleryImageId"))
        {
            AddArmIdRow(
                rows,
                keys,
                resource.ResourceId,
                galleryImageId,
                AzureInventoryRelationshipAssociationTypes.ImageTemplateToSharedGallery);
        }
    }

    private static bool IsFirewallPolicyResource(HostedAzureArmResourceRecord resource)
    {
        return resource.ResourceType.Contains("firewallPolicies", StringComparison.OrdinalIgnoreCase)
            && !resource.ResourceType.Contains("/ruleCollectionGroups", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsNetAppVolume(HostedAzureArmResourceRecord resource)
    {
        return resource.ResourceType.Contains("Microsoft.NetApp", StringComparison.OrdinalIgnoreCase)
            && resource.ResourceType.Contains("/volumes", StringComparison.OrdinalIgnoreCase);
    }

    private static void AddArmIdRow(
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys,
        string fromResourceId,
        string? toResourceId,
        string associationType)
    {
        if (string.IsNullOrWhiteSpace(fromResourceId) || string.IsNullOrWhiteSpace(toResourceId))
        {
            return;
        }

        string target = toResourceId.Trim();

        if (!target.StartsWith("/", StringComparison.Ordinal))
        {
            return;
        }

        AddRow(rows, keys, fromResourceId.Trim(), target, associationType);
    }

    private static string? FirstArmId(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string trimmed = value.Trim();

        if (!trimmed.StartsWith("/", StringComparison.Ordinal))
        {
            return null;
        }

        return trimmed;
    }

    private static string StripAtFirstMarker(string resourceId, params string[] markers)
    {
        foreach (string marker in markers)
        {
            int index = resourceId.IndexOf(marker, StringComparison.OrdinalIgnoreCase);

            if (index > 0)
            {
                return resourceId[..index];
            }
        }

        return resourceId;
    }

    private static string? TryReadJsonPath(string? json, params string[] propertyNames)
    {
        if (string.IsNullOrWhiteSpace(json) || propertyNames.Length == 0)
        {
            return null;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);

            return TryReadNestedArmId(document.RootElement, propertyNames);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static IEnumerable<string> ReadJsonArmIds(string? json, params string[] propertyNames)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            yield break;
        }

        JsonDocument? document = null;

        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            yield break;
        }

        using (document)
        {
            foreach (string armId in EnumerateArmIds(document.RootElement, propertyNames))
            {
                yield return armId;
            }
        }
    }

    private static IEnumerable<string> EnumerateArmIds(JsonElement element, string[] propertyNames)
    {
        if (element.ValueKind is JsonValueKind.String)
        {
            string? direct = FirstArmId(element.GetString());

            if (!string.IsNullOrWhiteSpace(direct))
            {
                yield return direct;
            }

            yield break;
        }

        if (element.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement item in element.EnumerateArray())
            {
                foreach (string armId in EnumerateArmIds(item, propertyNames))
                {
                    yield return armId;
                }
            }

            yield break;
        }

        if (element.ValueKind is not JsonValueKind.Object)
        {
            yield break;
        }

        if (propertyNames.Length == 0)
        {
            string? id = FirstArmId(TryReadNestedArmId(element, "id"));

            if (!string.IsNullOrWhiteSpace(id))
            {
                yield return id;
            }

            yield break;
        }

        foreach (string propertyName in propertyNames)
        {
            if (!element.TryGetProperty(propertyName, out JsonElement property))
            {
                continue;
            }

            if (property.ValueKind is JsonValueKind.String)
            {
                string? armId = FirstArmId(property.GetString());

                if (!string.IsNullOrWhiteSpace(armId))
                {
                    yield return armId;
                }
            }
        }
    }

    private static IEnumerable<string> ReadJsonStringValues(string? json, string arrayPropertyName, string valuePropertyName)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            yield break;
        }

        JsonDocument? document = null;

        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            yield break;
        }

        using (document)
        {
            if (!document.RootElement.TryGetProperty(arrayPropertyName, out JsonElement array)
                || array.ValueKind is not JsonValueKind.Array)
            {
                yield break;
            }

            foreach (JsonElement item in array.EnumerateArray())
            {
                string? value = TryReadNestedArmId(item, valuePropertyName);

                if (!string.IsNullOrWhiteSpace(value))
                {
                    yield return value.Trim();
                }
            }
        }
    }

    /// <summary>
    ///     Maps <c>name.azurecr.io</c> onto a registry in the source resource's subscription and resource group.
    /// </summary>
    private static string? TryInferContainerRegistryArmId(string anchorResourceId, string? server)
    {
        if (string.IsNullOrWhiteSpace(server))
        {
            return null;
        }

        string trimmed = server.Trim();

        if (trimmed.StartsWith("/", StringComparison.Ordinal)
            && trimmed.Contains("/Microsoft.ContainerRegistry/registries/", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        string host = trimmed;
        int scheme = host.IndexOf("://", StringComparison.Ordinal);

        if (scheme >= 0)
        {
            host = AzureInventoryAppSettingHostRedactor.TryParseHttpsHost(trimmed, out _) ?? string.Empty;
        }

        int slash = host.IndexOf('/');

        if (slash > 0)
        {
            host = host[..slash];
        }

        const string suffix = ".azurecr.io";

        if (!host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        string registryName = host[..^suffix.Length];

        if (string.IsNullOrWhiteSpace(registryName)
            || !ResourceIdentifier.TryParse(anchorResourceId.Trim(), out ResourceIdentifier? identifier)
            || identifier is null
            || string.IsNullOrWhiteSpace(identifier.SubscriptionId)
            || string.IsNullOrWhiteSpace(identifier.ResourceGroupName))
        {
            return null;
        }

        return
            $"/subscriptions/{identifier.SubscriptionId}/resourceGroups/{identifier.ResourceGroupName}/providers/Microsoft.ContainerRegistry/registries/{registryName}";
    }
}
