using System.Text.Json;

using ArchLucid.Core.Findings;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.Analysis;

/// <summary>
///     Reads normalized security property values from inventory <c>resources.json</c> row properties.
/// </summary>
internal static class DeclarationInventorySecurityPropertyInventoryReader
{
    internal static bool TryReadInventoryValue(
        InventoryTopologyCloudProvider cloudProvider,
        JsonElement properties,
        JsonElement inventoryRow,
        string logicalName,
        out string? value)
    {
        if (logicalName == DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureCosmosAccount(inventoryRow)
            && TryReadCosmosEffectivePublicNetworkAccess(properties, out string? cosmosPublicAccess))
        {
            value = cosmosPublicAccess;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureMessagingNamespace(inventoryRow)
            && TryReadProperty(properties, "publicNetworkAccess", out string? messagingPublicAccess))
        {
            value = messagingPublicAccess;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && (IsAzureManagedDisk(inventoryRow) || IsAzureManagedSnapshot(inventoryRow))
            && TryReadManagedDiskEffectivePublicNetworkAccess(properties, out string? managedDiskPublicAccess))
        {
            value = managedDiskPublicAccess;
            return true;
        }

        foreach (string key in ResolveInventoryPropertyKeys(cloudProvider, logicalName))
        {
            if (TryReadProperty(properties, key, out string? candidate))
            {
                value = candidate;
                return true;
            }
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureStorageAccount(inventoryRow)
            && TryReadAzureStorageNetworkAclRuleDefaultAction(properties, out string? storageRuleDefaultAction))
        {
            value = storageRuleDefaultAction;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction
            && TryReadNestedNetworkAclDefaultAction(properties, out string? nestedDefaultAction))
        {
            value = nestedDefaultAction;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.MinimumTlsVersion
            && TryReadNestedSiteConfigMinTlsVersion(properties, out string? nestedMinTlsVersion))
        {
            value = nestedMinTlsVersion;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.HttpsOnly
            && cloudProvider is InventoryTopologyCloudProvider.Gcp
            && TryReadNestedGcpIpConfigurationField(properties, "requireSsl", out string? nestedRequireSsl))
        {
            value = nestedRequireSsl;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess
            && cloudProvider is InventoryTopologyCloudProvider.Gcp
            && TryReadNestedGcpIpConfigurationField(properties, "ipv4Enabled", out string? nestedIpv4Enabled))
        {
            value = nestedIpv4Enabled;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess
            && cloudProvider is InventoryTopologyCloudProvider.Gcp
            && TryReadNestedGcpIpConfigurationField(properties, "enablePublicAccess", out string? nestedEnablePublicAccess))
        {
            value = nestedEnablePublicAccess;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess
            && cloudProvider is InventoryTopologyCloudProvider.Aws
            && TryReadNestedAwsDbInstanceField(properties, "publiclyAccessible", out string? nestedPubliclyAccessible))
        {
            value = nestedPubliclyAccessible;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.StorageEncrypted
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && TryReadNestedAzureEncryptionServiceEnabled(properties, "blob", out string? nestedBlobEncryptionEnabled))
        {
            value = nestedBlobEncryptionEnabled;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.StorageEncrypted
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && TryReadNestedAzureEncryptionServiceEnabled(properties, "file", out string? nestedFileEncryptionEnabled))
        {
            value = nestedFileEncryptionEnabled;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureStorageAccount(inventoryRow)
            && TryReadAzureStorageEffectivePublicNetworkAccess(properties, out string? storageEffectivePublicAccess))
        {
            value = storageEffectivePublicAccess;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureStorageAccount(inventoryRow))
        {
            // Book ch. 6 defines this default for storage accounts, not for other ARM resource types.
            value = "Enabled";
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureKeyVaultResource(inventoryRow)
            && TryReadAzureKeyVaultEffectivePublicNetworkAccess(properties, out string? keyVaultPublicAccess))
        {
            value = keyVaultPublicAccess;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureKeyVaultResource(inventoryRow))
        {
            value = "Enabled";
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && (IsAzureSqlServer(inventoryRow)
                || IsAzureStorageAccount(inventoryRow)
                || IsAzureKeyVaultResource(inventoryRow)
                || IsAzureFlexibleDatabase(inventoryRow)
                || IsAzureSingleServerDatabase(inventoryRow)
                || IsAzureRedisCache(inventoryRow)
                || IsAzureRedisEnterprise(inventoryRow)
                || IsAzureSearchService(inventoryRow)
                || IsAzureMachineLearningWorkspace(inventoryRow)
                || IsAzureSqlManagedInstance(inventoryRow)
                || IsAzureContainerRegistry(inventoryRow)
                || IsAzureAppConfiguration(inventoryRow)
                || IsAzureContainerApp(inventoryRow))
            && AzureInventoryPublicNetworkAccessResolver.ResolvePrivateEndpointApproval(ToStringDictionary(properties))
                == AzureInventoryPublicNetworkAccessResolver.PrivateEndpointApproval.Approved)
        {
            value = "Disabled";
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureManagedCluster(inventoryRow)
            && TryReadAksApiServerPublicNetworkAccess(properties, out string? aksPublicAccess))
        {
            value = aksPublicAccess;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureContainerApp(inventoryRow)
            && TryReadContainerAppIngressPublicNetworkAccess(properties, out string? containerAppPublicAccess))
        {
            value = containerAppPublicAccess;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureApiManagementService(inventoryRow)
            && TryReadApiManagementVirtualNetworkTypePublicNetworkAccess(properties, out string? apiManagementPublicAccess))
        {
            value = apiManagementPublicAccess;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureSqlManagedInstance(inventoryRow)
            && TryReadSqlManagedInstancePublicNetworkAccess(properties, out string? sqlMiPublicAccess))
        {
            value = sqlMiPublicAccess;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureCosmosAccount(inventoryRow)
            && TryReadCosmosNetworkAclDefaultAction(properties, out string? cosmosDefaultAction))
        {
            value = cosmosDefaultAction;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureMessagingNamespace(inventoryRow)
            && TryReadMessagingNetworkRuleSetDefaultAction(properties, out string? messagingDefaultAction))
        {
            value = messagingDefaultAction;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureSqlServer(inventoryRow)
            && TryReadSqlServerRestrictOutboundNetworkAccess(properties, out string? sqlOutboundAction))
        {
            value = sqlOutboundAction;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureSqlServer(inventoryRow)
            && TryReadSqlServerNetworkAclDefaultAction(properties, out string? sqlDefaultAction))
        {
            value = sqlDefaultAction;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureRedisCache(inventoryRow)
            && TryReadRedisFirewallRulesDefaultAction(properties, out string? redisFirewallAction))
        {
            value = redisFirewallAction;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && (IsAzureFlexibleDatabase(inventoryRow) || IsAzureSingleServerDatabase(inventoryRow))
            && TryReadFlexibleServerFirewallRulesDefaultAction(properties, out string? flexibleFirewallAction))
        {
            value = flexibleFirewallAction;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureCognitiveServicesAccount(inventoryRow)
            && TryReadCognitiveServicesNetworkAclDefaultAction(properties, out string? cognitiveDefaultAction))
        {
            value = cognitiveDefaultAction;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureAppService(inventoryRow)
            && TryReadAppServiceIpSecurityRestrictionsDefaultAction(properties, out string? appServiceDefaultAction))
        {
            value = appServiceDefaultAction;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureContainerRegistry(inventoryRow)
            && TryReadContainerRegistryNetworkRuleSetDefaultAction(properties, out string? registryDefaultAction))
        {
            value = registryDefaultAction;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureKeyVaultResource(inventoryRow)
            && TryReadNestedNetworkAclDefaultAction(properties, out string? keyVaultDefaultAction))
        {
            value = keyVaultDefaultAction;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureSearchService(inventoryRow)
            && TryReadNestedObjectDefaultAction(properties, "networkRuleSet", out string? searchDefaultAction))
        {
            value = searchDefaultAction;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && (IsAzureSignalR(inventoryRow) || IsAzureWebPubSub(inventoryRow))
            && TryReadNestedObjectDefaultAction(properties, "networkACLs", out string? signalRDefaultAction))
        {
            value = signalRDefaultAction;
            return true;
        }

        if (logicalName == DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction
            && cloudProvider is InventoryTopologyCloudProvider.Azure
            && IsAzureIotHub(inventoryRow)
            && TryReadIotHubNetworkAclDefaultAction(properties, out string? iotDefaultAction))
        {
            value = iotDefaultAction;
            return true;
        }

        value = null;
        return false;
    }

    private static Dictionary<string, string> ToStringDictionary(JsonElement properties)
    {
        if (properties.ValueKind is not JsonValueKind.Object)
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        Dictionary<string, string> values = new(StringComparer.OrdinalIgnoreCase);

        foreach (JsonProperty property in properties.EnumerateObject())
        {
            if (property.Value.ValueKind is JsonValueKind.String)
            {
                string? text = property.Value.GetString();

                if (!string.IsNullOrWhiteSpace(text))
                {
                    values[property.Name] = text;
                }

                continue;
            }

            if (property.Value.ValueKind is JsonValueKind.Array or JsonValueKind.Object)
            {
                values[property.Name] = property.Value.GetRawText();
            }
        }

        return values;
    }

    private static bool IsAzureStorageAccount(JsonElement inventoryRow)
    {
        if (!TryReadPropertyIgnoreCase(inventoryRow, "resourceType", out string? resourceType))
            TryReadPropertyIgnoreCase(inventoryRow, "type", out resourceType);

        return string.Equals(resourceType, "Microsoft.Storage/storageAccounts", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsAzureKeyVault(JsonElement inventoryRow)
    {
        if (!TryReadPropertyIgnoreCase(inventoryRow, "resourceType", out string? resourceType))
            TryReadPropertyIgnoreCase(inventoryRow, "type", out resourceType);

        return string.Equals(resourceType, "Microsoft.KeyVault/vaults", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsAzureKeyVaultResource(JsonElement inventoryRow) =>
        IsAzureKeyVault(inventoryRow)
        || ResourceTypeEquals(inventoryRow, "Microsoft.KeyVault/managedHSMs");

    private static bool IsAzureSqlServer(JsonElement inventoryRow)
    {
        if (!TryReadPropertyIgnoreCase(inventoryRow, "resourceType", out string? resourceType))
            TryReadPropertyIgnoreCase(inventoryRow, "type", out resourceType);

        return string.Equals(resourceType, "Microsoft.Sql/servers", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsAzureCosmosAccount(JsonElement inventoryRow)
    {
        if (!TryReadPropertyIgnoreCase(inventoryRow, "resourceType", out string? resourceType))
            TryReadPropertyIgnoreCase(inventoryRow, "type", out resourceType);

        return string.Equals(resourceType, "Microsoft.DocumentDB/databaseAccounts", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsAzureFlexibleDatabase(JsonElement inventoryRow)
    {
        if (!TryReadPropertyIgnoreCase(inventoryRow, "resourceType", out string? resourceType))
            TryReadPropertyIgnoreCase(inventoryRow, "type", out resourceType);

        return string.Equals(resourceType, "Microsoft.DBforPostgreSQL/flexibleServers", StringComparison.OrdinalIgnoreCase)
            || string.Equals(resourceType, "Microsoft.DBforMySQL/flexibleServers", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsAzureSingleServerDatabase(JsonElement inventoryRow)
    {
        if (!TryReadPropertyIgnoreCase(inventoryRow, "resourceType", out string? resourceType))
            TryReadPropertyIgnoreCase(inventoryRow, "type", out resourceType);

        return string.Equals(resourceType, "Microsoft.DBforPostgreSQL/servers", StringComparison.OrdinalIgnoreCase)
            || string.Equals(resourceType, "Microsoft.DBforMySQL/servers", StringComparison.OrdinalIgnoreCase)
            || string.Equals(resourceType, "Microsoft.DBforMariaDB/servers", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsAzureApiManagementService(JsonElement inventoryRow) =>
        ResourceTypeEquals(inventoryRow, "Microsoft.ApiManagement/service");

    private static bool IsAzureManagedCluster(JsonElement inventoryRow)
    {
        if (!TryReadPropertyIgnoreCase(inventoryRow, "resourceType", out string? resourceType))
            TryReadPropertyIgnoreCase(inventoryRow, "type", out resourceType);

        return string.Equals(resourceType, "Microsoft.ContainerService/managedClusters", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsAzureMessagingNamespace(JsonElement inventoryRow)
    {
        if (!TryReadPropertyIgnoreCase(inventoryRow, "resourceType", out string? resourceType))
            TryReadPropertyIgnoreCase(inventoryRow, "type", out resourceType);

        return string.Equals(resourceType, "Microsoft.ServiceBus/namespaces", StringComparison.OrdinalIgnoreCase)
            || string.Equals(resourceType, "Microsoft.EventHub/namespaces", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsAzureRedisCache(JsonElement inventoryRow) =>
        ResourceTypeEquals(inventoryRow, "Microsoft.Cache/redis");

    private static bool IsAzureRedisEnterprise(JsonElement inventoryRow) =>
        ResourceTypeEquals(inventoryRow, "Microsoft.Cache/redisEnterprise")
        || ResourceTypeEquals(inventoryRow, "Microsoft.Cache/redisEnterprise/databases");

    private static bool IsAzureSearchService(JsonElement inventoryRow) =>
        ResourceTypeEquals(inventoryRow, "Microsoft.Search/searchServices");

    private static bool IsAzureMachineLearningWorkspace(JsonElement inventoryRow) =>
        ResourceTypeEquals(inventoryRow, "Microsoft.MachineLearningServices/workspaces");

    private static bool IsAzureIotHub(JsonElement inventoryRow) =>
        ResourceTypeEquals(inventoryRow, "Microsoft.Devices/IotHubs");

    private static bool IsAzureSignalR(JsonElement inventoryRow) =>
        ResourceTypeEquals(inventoryRow, "Microsoft.SignalRService/SignalR");

    private static bool IsAzureWebPubSub(JsonElement inventoryRow) =>
        ResourceTypeEquals(inventoryRow, "Microsoft.SignalRService/WebPubSub");

    private static bool IsAzureSqlManagedInstance(JsonElement inventoryRow) =>
        ResourceTypeEquals(inventoryRow, "Microsoft.Sql/managedInstances");

    private static bool IsAzureAppService(JsonElement inventoryRow) =>
        ResourceTypeContains(inventoryRow, "Microsoft.Web/sites");

    private static bool IsAzureContainerRegistry(JsonElement inventoryRow) =>
        ResourceTypeEquals(inventoryRow, "Microsoft.ContainerRegistry/registries");

    private static bool IsAzureAppConfiguration(JsonElement inventoryRow) =>
        ResourceTypeEquals(inventoryRow, "Microsoft.AppConfiguration/configurationStores");

    private static bool IsAzureManagedDisk(JsonElement inventoryRow) =>
        ResourceTypeEquals(inventoryRow, "Microsoft.Compute/disks");

    private static bool IsAzureManagedSnapshot(JsonElement inventoryRow) =>
        ResourceTypeEquals(inventoryRow, "Microsoft.Compute/snapshots");

    private static bool IsAzureCognitiveServicesAccount(JsonElement inventoryRow) =>
        ResourceTypeEquals(inventoryRow, "Microsoft.CognitiveServices/accounts");

    private static bool IsAzureContainerApp(JsonElement inventoryRow) =>
        ResourceTypeEquals(inventoryRow, "Microsoft.App/containerApps");

    private static bool TryReadApiManagementVirtualNetworkTypePublicNetworkAccess(JsonElement properties, out string? value)
    {
        value = null;

        if (TryReadProperty(properties, "publicNetworkAccess", out string? explicitAccess))
        {
            return false;
        }

        if (!TryReadProperty(properties, "virtualNetworkType", out string? virtualNetworkType)
            || string.IsNullOrWhiteSpace(virtualNetworkType))
        {
            return false;
        }

        if (virtualNetworkType.Equals("Internal", StringComparison.OrdinalIgnoreCase))
        {
            value = "Disabled";
            return true;
        }

        if (virtualNetworkType.Equals("External", StringComparison.OrdinalIgnoreCase)
            || virtualNetworkType.Equals("None", StringComparison.OrdinalIgnoreCase))
        {
            value = "Enabled";
            return true;
        }

        return false;
    }

    private static bool TryReadContainerAppIngressPublicNetworkAccess(JsonElement properties, out string? value)
    {
        value = null;

        if (TryReadPropertyIgnoreCase(properties, "configuration.ingress.external", out string? externalText)
            && bool.TryParse(externalText, out bool external))
        {
            value = external ? "Enabled" : "Disabled";

            return true;
        }

        if (TryGetPropertyIgnoreCase(properties, "configuration.ingress.external", out JsonElement externalElement)
            && externalElement.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            value = externalElement.GetBoolean() ? "Enabled" : "Disabled";

            return true;
        }

        return false;
    }

    private static bool ResourceTypeEquals(JsonElement inventoryRow, string expected)
    {
        if (!TryReadPropertyIgnoreCase(inventoryRow, "resourceType", out string? resourceType))
        {
            TryReadPropertyIgnoreCase(inventoryRow, "type", out resourceType);
        }

        return string.Equals(resourceType, expected, StringComparison.OrdinalIgnoreCase);
    }

    private static bool ResourceTypeContains(JsonElement inventoryRow, string expectedSubstring)
    {
        if (!TryReadPropertyIgnoreCase(inventoryRow, "resourceType", out string? resourceType))
        {
            TryReadPropertyIgnoreCase(inventoryRow, "type", out resourceType);
        }

        return !string.IsNullOrWhiteSpace(resourceType)
            && resourceType.Contains(expectedSubstring, StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryReadAksApiServerPublicNetworkAccess(JsonElement properties, out string? value)
    {
        value = null;

        if (TryReadPropertyIgnoreCase(properties, "apiServerAccessProfile.enablePrivateCluster", out string? enablePrivateCluster)
            && string.Equals(enablePrivateCluster, "true", StringComparison.OrdinalIgnoreCase))
        {
            value = "Disabled";
            return true;
        }

        if (TryGetPropertyIgnoreCase(properties, "apiServerAccessProfile", out JsonElement profile)
            && profile.ValueKind is JsonValueKind.Object
            && TryReadPropertyIgnoreCase(profile, "enablePrivateCluster", out enablePrivateCluster)
            && string.Equals(enablePrivateCluster, "true", StringComparison.OrdinalIgnoreCase))
        {
            value = "Disabled";
            return true;
        }

        if (TryReadNonEmptyAuthorizedIpRangeCount(properties, out int authorizedIpRangeCount)
            && authorizedIpRangeCount > 0)
        {
            value = "Restricted";
            return true;
        }

        value = "Enabled";
        return true;
    }

    private static bool TryReadNonEmptyAuthorizedIpRangeCount(JsonElement properties, out int count)
    {
        count = 0;

        if (TryGetPropertyIgnoreCase(properties, "apiServerAccessProfile.authorizedIPRanges", out JsonElement rangesElement)
            && rangesElement.ValueKind is JsonValueKind.Array)
        {
            count = rangesElement.GetArrayLength();

            return true;
        }

        if (TryGetPropertyIgnoreCase(properties, "apiServerAccessProfile", out JsonElement profile)
            && profile.ValueKind is JsonValueKind.Object
            && TryGetPropertyIgnoreCase(profile, "authorizedIPRanges", out rangesElement)
            && rangesElement.ValueKind is JsonValueKind.Array)
        {
            count = rangesElement.GetArrayLength();

            return true;
        }

        return false;
    }

    private static bool TryReadAzureStorageEffectivePublicNetworkAccess(JsonElement properties, out string? value)
    {
        value = null;

        AzureInventoryPublicNetworkAccessResolver.PrivateEndpointApproval privateEndpointApproval =
            AzureInventoryPublicNetworkAccessResolver.ResolvePrivateEndpointApproval(ToStringDictionary(properties));

        if (privateEndpointApproval == AzureInventoryPublicNetworkAccessResolver.PrivateEndpointApproval.Approved)
        {
            value = "Disabled";
            return true;
        }

        if (StorageAccountHasHnsWithRestrictedNetwork(properties)
            && !TryReadProperty(properties, "publicNetworkAccess", out _))
        {
            value = "Disabled";
            return true;
        }

        if (TryReadNestedNetworkAclDefaultAction(properties, out string? defaultAction)
            && string.Equals(defaultAction, "Deny", StringComparison.OrdinalIgnoreCase)
            && !TryReadProperty(properties, "publicNetworkAccess", out _))
        {
            value = "Disabled";
            return true;
        }

        if (TryReadAzureStorageNetworkAclRuleDefaultAction(properties, out _)
            && !TryReadProperty(properties, "publicNetworkAccess", out _))
        {
            value = "Disabled";
            return true;
        }

        return false;
    }

    private static bool StorageAccountHasHnsWithRestrictedNetwork(JsonElement properties)
    {
        if (!TryGetPropertyIgnoreCase(properties, "isHnsEnabled", out JsonElement isHnsEnabled))
        {
            return false;
        }

        bool hnsEnabled = isHnsEnabled.ValueKind is JsonValueKind.True
            || (isHnsEnabled.ValueKind is JsonValueKind.String
                && string.Equals(isHnsEnabled.GetString(), "true", StringComparison.OrdinalIgnoreCase));

        if (!hnsEnabled)
        {
            return false;
        }

        if (TryReadNestedNetworkAclDefaultAction(properties, out string? defaultAction)
            && string.Equals(defaultAction, "Deny", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return TryReadAzureStorageNetworkAclRuleDefaultAction(properties, out _);
    }

    private static bool TryReadAzureKeyVaultEffectivePublicNetworkAccess(JsonElement properties, out string? value)
    {
        value = null;

        if (TryReadProperty(properties, "publicNetworkAccess", out string? explicitAccess))
        {
            value = explicitAccess;
            return true;
        }

        if (TryReadNestedNetworkAclDefaultAction(properties, out string? defaultAction)
            && string.Equals(defaultAction, "Deny", StringComparison.OrdinalIgnoreCase))
        {
            value = "Disabled";
            return true;
        }

        return false;
    }

    private static bool TryReadSqlServerNetworkAclDefaultAction(JsonElement properties, out string? value)
    {
        value = null;

        if (TryReadTopLevelOrRawJsonArrayLength(properties, "virtualNetworkRules", out int vnetRuleCount)
            && vnetRuleCount > 0)
        {
            value = "Deny";
            return true;
        }

        if (TryReadTopLevelOrRawJsonArrayLength(properties, "firewallRules", out int firewallRuleCount)
            && firewallRuleCount > 0)
        {
            value = "Deny";
            return true;
        }

        return false;
    }

    private static bool TryReadAzureStorageNetworkAclRuleDefaultAction(JsonElement properties, out string? value)
    {
        value = null;

        if (!TryGetPropertyIgnoreCase(properties, "networkAcls", out JsonElement networkAcls))
        {
            return false;
        }

        if (networkAcls.ValueKind is JsonValueKind.String
            && TryParseJsonElement(networkAcls.GetString(), out JsonElement parsed))
        {
            networkAcls = parsed;
        }

        if (networkAcls.ValueKind is not JsonValueKind.Object)
        {
            return false;
        }

        if (TryGetPropertyIgnoreCase(networkAcls, "virtualNetworkRules", out JsonElement virtualNetworkRules)
            && virtualNetworkRules.ValueKind is JsonValueKind.Array
            && virtualNetworkRules.GetArrayLength() > 0)
        {
            value = "Deny";
            return true;
        }

        if (TryGetPropertyIgnoreCase(networkAcls, "ipRules", out JsonElement ipRules)
            && ipRules.ValueKind is JsonValueKind.Array
            && ipRules.GetArrayLength() > 0)
        {
            value = "Deny";
            return true;
        }

        return false;
    }

    private static bool TryReadTopLevelOrRawJsonArrayLength(
        JsonElement properties,
        string propertyName,
        out int length)
    {
        length = 0;

        if (TryGetPropertyIgnoreCase(properties, propertyName, out JsonElement element))
        {
            if (element.ValueKind is JsonValueKind.Array)
            {
                length = element.GetArrayLength();
                return true;
            }

            if (element.ValueKind is JsonValueKind.String
                && TryParseJsonElement(element.GetString(), out JsonElement parsed)
                && parsed.ValueKind is JsonValueKind.Array)
            {
                length = parsed.GetArrayLength();
                return true;
            }
        }

        return false;
    }

    private static bool TryParseJsonElement(string? json, out JsonElement element)
    {
        element = default;

        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            element = document.RootElement.Clone();
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool TryReadAppServiceIpSecurityRestrictionsDefaultAction(JsonElement properties, out string? value)
    {
        value = null;

        if (TryGetPropertyIgnoreCase(properties, "ipSecurityRestrictions", out JsonElement restrictions))
        {
            if (restrictions.ValueKind is JsonValueKind.Array
                && restrictions.GetArrayLength() > 0)
            {
                value = "Deny";
                return true;
            }

            if (restrictions.ValueKind is JsonValueKind.String
                && TryParseJsonElement(restrictions.GetString(), out JsonElement parsed)
                && parsed.ValueKind is JsonValueKind.Array
                && parsed.GetArrayLength() > 0)
            {
                value = "Deny";
                return true;
            }
        }

        if (TryGetPropertyIgnoreCase(properties, "siteConfig.ipSecurityRestrictions", out JsonElement siteConfigRestrictions)
            && siteConfigRestrictions.ValueKind is JsonValueKind.String
            && TryParseJsonElement(siteConfigRestrictions.GetString(), out JsonElement parsedSiteConfig)
            && parsedSiteConfig.ValueKind is JsonValueKind.Array
            && parsedSiteConfig.GetArrayLength() > 0)
        {
            value = "Deny";
            return true;
        }

        if (TryGetPropertyIgnoreCase(properties, "scmIpSecurityRestrictions", out JsonElement scmRestrictions))
        {
            if (scmRestrictions.ValueKind is JsonValueKind.Array
                && scmRestrictions.GetArrayLength() > 0)
            {
                value = "Deny";
                return true;
            }

            if (scmRestrictions.ValueKind is JsonValueKind.String
                && TryParseJsonElement(scmRestrictions.GetString(), out JsonElement parsedScm)
                && parsedScm.ValueKind is JsonValueKind.Array
                && parsedScm.GetArrayLength() > 0)
            {
                value = "Deny";
                return true;
            }
        }

        if (TryGetPropertyIgnoreCase(properties, "siteConfig.scmIpSecurityRestrictions", out JsonElement siteConfigScmRestrictions)
            && siteConfigScmRestrictions.ValueKind is JsonValueKind.String
            && TryParseJsonElement(siteConfigScmRestrictions.GetString(), out JsonElement parsedSiteConfigScm)
            && parsedSiteConfigScm.ValueKind is JsonValueKind.Array
            && parsedSiteConfigScm.GetArrayLength() > 0)
        {
            value = "Deny";
            return true;
        }

        return false;
    }

    private static bool TryReadContainerRegistryNetworkRuleSetDefaultAction(JsonElement properties, out string? value)
    {
        value = null;

        if (!TryGetPropertyIgnoreCase(properties, "networkRuleSet", out JsonElement networkRuleSet))
        {
            return false;
        }

        if (networkRuleSet.ValueKind is JsonValueKind.String
            && TryParseJsonElement(networkRuleSet.GetString(), out JsonElement parsedRuleSet))
        {
            networkRuleSet = parsedRuleSet;
        }

        if (networkRuleSet.ValueKind is not JsonValueKind.Object)
        {
            return false;
        }

        if (TryGetPropertyIgnoreCase(networkRuleSet, "ipRules", out JsonElement ipRules)
            && ipRules.ValueKind is JsonValueKind.Array
            && ipRules.GetArrayLength() > 0)
        {
            value = "Deny";
            return true;
        }

        if (TryReadPropertyIgnoreCase(networkRuleSet, "defaultAction", out value))
        {
            return true;
        }

        return false;
    }

    private static bool TryReadManagedDiskEffectivePublicNetworkAccess(JsonElement properties, out string? value)
    {
        value = null;

        if (TryReadPropertyIgnoreCase(properties, "networkAccessPolicy", out string? networkAccessPolicy))
        {
            if (string.Equals(networkAccessPolicy, "DenyAll", StringComparison.OrdinalIgnoreCase))
            {
                value = "Disabled";
                return true;
            }

            if (string.Equals(networkAccessPolicy, "AllowPrivate", StringComparison.OrdinalIgnoreCase)
                && AzureInventoryPublicNetworkAccessResolver.ResolvePrivateEndpointApproval(ToStringDictionary(properties))
                    == AzureInventoryPublicNetworkAccessResolver.PrivateEndpointApproval.Approved)
            {
                value = "Disabled";
                return true;
            }
        }

        if (TryReadProperty(properties, "publicNetworkAccess", out string? explicitAccess))
        {
            value = explicitAccess;
            return true;
        }

        return false;
    }

    private static bool TryReadSqlServerRestrictOutboundNetworkAccess(JsonElement properties, out string? value)
    {
        value = null;

        if (TryReadPropertyIgnoreCase(properties, "restrictOutboundNetworkAccess", out string? restrictOutbound)
            && string.Equals(restrictOutbound, "Enabled", StringComparison.OrdinalIgnoreCase))
        {
            value = "Deny";
            return true;
        }

        return false;
    }

    private static bool TryReadFlexibleServerFirewallRulesDefaultAction(JsonElement properties, out string? value)
    {
        return TryReadRedisFirewallRulesDefaultAction(properties, out value);
    }

    private static bool TryReadCognitiveServicesNetworkAclDefaultAction(JsonElement properties, out string? value)
    {
        value = null;

        if (TryReadNestedNetworkAclDefaultAction(properties, out string? defaultAction))
        {
            value = defaultAction;
            return true;
        }

        if (!TryGetPropertyIgnoreCase(properties, "networkAcls", out JsonElement networkAcls))
        {
            return false;
        }

        if (networkAcls.ValueKind is JsonValueKind.String
            && TryParseJsonElement(networkAcls.GetString(), out JsonElement parsed))
        {
            networkAcls = parsed;
        }

        if (networkAcls.ValueKind is not JsonValueKind.Object)
        {
            return false;
        }

        if (TryGetPropertyIgnoreCase(networkAcls, "virtualNetworkRules", out JsonElement virtualNetworkRules)
            && virtualNetworkRules.ValueKind is JsonValueKind.Array
            && virtualNetworkRules.GetArrayLength() > 0)
        {
            value = "Deny";
            return true;
        }

        if (TryGetPropertyIgnoreCase(networkAcls, "ipRules", out JsonElement ipRules)
            && ipRules.ValueKind is JsonValueKind.Array
            && ipRules.GetArrayLength() > 0)
        {
            value = "Deny";
            return true;
        }

        return false;
    }

    private static bool TryReadRedisFirewallRulesDefaultAction(JsonElement properties, out string? value)
    {
        value = null;

        if (!TryGetPropertyIgnoreCase(properties, "firewallRules", out JsonElement firewallRules))
        {
            return false;
        }

        if (firewallRules.ValueKind is JsonValueKind.Array
            && firewallRules.GetArrayLength() > 0)
        {
            value = "Deny";
            return true;
        }

        if (firewallRules.ValueKind is JsonValueKind.String
            && TryParseJsonElement(firewallRules.GetString(), out JsonElement parsed)
            && parsed.ValueKind is JsonValueKind.Array
            && parsed.GetArrayLength() > 0)
        {
            value = "Deny";
            return true;
        }

        return false;
    }

    private static bool TryReadMessagingNetworkRuleSetDefaultAction(JsonElement properties, out string? value)
    {
        value = null;

        if (!TryGetPropertyIgnoreCase(properties, "networkRuleSets", out JsonElement networkRuleSets))
        {
            return false;
        }

        if (networkRuleSets.ValueKind is JsonValueKind.String
            && TryParseJsonElement(networkRuleSets.GetString(), out JsonElement parsedRuleSets))
        {
            networkRuleSets = parsedRuleSets;
        }

        if (TryReadMessagingNetworkRuleSetIpOrVirtualNetworkRules(networkRuleSets, out value))
        {
            return true;
        }

        if (networkRuleSets.ValueKind is JsonValueKind.Object
            && TryReadPropertyIgnoreCase(networkRuleSets, "defaultAction", out value))
        {
            return true;
        }

        if (networkRuleSets.ValueKind is not JsonValueKind.Object
            || !TryGetPropertyIgnoreCase(networkRuleSets, "properties", out JsonElement nestedProperties)
            || nestedProperties.ValueKind is not JsonValueKind.Object)
        {
            return false;
        }

        if (TryReadMessagingNetworkRuleSetIpOrVirtualNetworkRules(nestedProperties, out value))
        {
            return true;
        }

        return TryReadPropertyIgnoreCase(nestedProperties, "defaultAction", out value);
    }

    private static bool TryReadMessagingNetworkRuleSetIpOrVirtualNetworkRules(
        JsonElement networkRuleSetObject,
        out string? value)
    {
        value = null;

        if (networkRuleSetObject.ValueKind is not JsonValueKind.Object)
        {
            return false;
        }

        if (TryGetPropertyIgnoreCase(networkRuleSetObject, "ipRules", out JsonElement ipRules)
            && ipRules.ValueKind is JsonValueKind.Array
            && ipRules.GetArrayLength() > 0)
        {
            value = "Deny";
            return true;
        }

        if (TryGetPropertyIgnoreCase(networkRuleSetObject, "virtualNetworkRules", out JsonElement virtualNetworkRules)
            && virtualNetworkRules.ValueKind is JsonValueKind.Array
            && virtualNetworkRules.GetArrayLength() > 0)
        {
            value = "Deny";
            return true;
        }

        return false;
    }

    private static bool TryReadCosmosNetworkAclDefaultAction(JsonElement properties, out string? value)
    {
        value = null;

        if (TryReadPropertyIgnoreCase(properties, "isVirtualNetworkFilterEnabled", out string? vnetFilter)
            && string.Equals(vnetFilter, "true", StringComparison.OrdinalIgnoreCase))
        {
            value = "Deny";
            return true;
        }

        if (properties.TryGetProperty("isVirtualNetworkFilterEnabled", out JsonElement vnetFilterElement)
            && vnetFilterElement.ValueKind is JsonValueKind.True)
        {
            value = "Deny";
            return true;
        }

        if (TryGetPropertyIgnoreCase(properties, "virtualNetworkRules", out JsonElement virtualNetworkRules)
            && virtualNetworkRules.ValueKind is JsonValueKind.Array
            && virtualNetworkRules.GetArrayLength() > 0)
        {
            value = "Deny";
            return true;
        }

        if (TryReadPropertyIgnoreCase(properties, "networkAclBypass", out string? bypass)
            && string.Equals(bypass, "AzureServices", StringComparison.OrdinalIgnoreCase))
        {
            value = "Allow";
            return true;
        }

        if (TryGetPropertyIgnoreCase(properties, "ipRules", out JsonElement ipRules)
            && ipRules.ValueKind is JsonValueKind.Array
            && ipRules.GetArrayLength() > 0)
        {
            value = "Deny";
            return true;
        }

        return false;
    }

    private static bool TryReadCosmosEffectivePublicNetworkAccess(JsonElement properties, out string? value)
    {
        value = null;

        if (!TryReadProperty(properties, "publicNetworkAccess", out string? explicitAccess))
        {
            return false;
        }

        if (string.Equals(explicitAccess, "Disabled", StringComparison.OrdinalIgnoreCase)
            && CosmosHasPublicIpAllowList(properties))
        {
            value = "Enabled";
            return true;
        }

        value = explicitAccess;
        return true;
    }

    private static bool CosmosHasPublicIpAllowList(JsonElement properties)
    {
        if (!TryGetPropertyIgnoreCase(properties, "ipRules", out JsonElement ipRules)
            || ipRules.ValueKind is not JsonValueKind.Array
            || ipRules.GetArrayLength() == 0)
        {
            return false;
        }

        if (TryGetPropertyIgnoreCase(properties, "virtualNetworkRules", out JsonElement virtualNetworkRules)
            && virtualNetworkRules.ValueKind is JsonValueKind.Array
            && virtualNetworkRules.GetArrayLength() > 0)
        {
            return false;
        }

        if (TryReadPropertyIgnoreCase(properties, "isVirtualNetworkFilterEnabled", out string? vnetFilter)
            && string.Equals(vnetFilter, "true", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (properties.TryGetProperty("isVirtualNetworkFilterEnabled", out JsonElement vnetFilterElement)
            && vnetFilterElement.ValueKind is JsonValueKind.True)
        {
            return false;
        }

        return true;
    }

    private static bool TryReadSqlManagedInstancePublicNetworkAccess(JsonElement properties, out string? value)
    {
        value = null;

        if (TryReadPropertyIgnoreCase(properties, "publicDataEndpointEnabled", out string? publicDataEndpoint)
            && string.Equals(publicDataEndpoint, "false", StringComparison.OrdinalIgnoreCase))
        {
            value = "Disabled";
            return true;
        }

        if (properties.TryGetProperty("publicDataEndpointEnabled", out JsonElement endpointElement)
            && endpointElement.ValueKind is JsonValueKind.False)
        {
            value = "Disabled";
            return true;
        }

        if (TryReadProperty(properties, "publicNetworkAccess", out string? explicitAccess))
        {
            value = explicitAccess;
            return true;
        }

        return false;
    }

    private static bool TryReadNestedObjectDefaultAction(
        JsonElement properties,
        string objectPropertyName,
        out string? value)
    {
        value = null;

        if (!TryGetPropertyIgnoreCase(properties, objectPropertyName, out JsonElement objectElement))
        {
            return false;
        }

        if (objectElement.ValueKind is JsonValueKind.String
            && TryParseJsonElement(objectElement.GetString(), out JsonElement parsed))
        {
            objectElement = parsed;
        }

        if (objectElement.ValueKind is not JsonValueKind.Object)
        {
            return false;
        }

        return TryReadPropertyIgnoreCase(objectElement, "defaultAction", out value);
    }

    private static bool TryReadIotHubNetworkAclDefaultAction(JsonElement properties, out string? value)
    {
        value = null;

        if (TryReadTopLevelOrRawJsonArrayLength(properties, "ipFilterRules", out int ruleCount)
            && ruleCount > 0)
        {
            value = "Deny";
            return true;
        }

        return false;
    }

    internal static bool IsUncontradictableAzurePublicNetworkAccessInventoryValue(string? inventoryValue) =>
        string.Equals(inventoryValue?.Trim(), "SecuredByPerimeter", StringComparison.OrdinalIgnoreCase);

    internal static bool TryResolveSecurityTheme(string logicalName, out string theme)
    {
        switch (logicalName)
        {
            case DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess:
            case DeclarationSecurityPropertyLogicalNames.AllowBlobPublicAccess:
                theme = "data-protection";
                return true;
            case DeclarationSecurityPropertyLogicalNames.HttpsOnly:
            case DeclarationSecurityPropertyLogicalNames.MinimumTlsVersion:
            case DeclarationSecurityPropertyLogicalNames.SslEnforcementEnabled:
                theme = "transport-security";
                return true;
            case DeclarationSecurityPropertyLogicalNames.StorageEncrypted:
                theme = "encryption";
                return true;
            case DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction:
                theme = "network-isolation";
                return true;
            case DeclarationSecurityPropertyLogicalNames.K8sPrivileged:
            case DeclarationSecurityPropertyLogicalNames.K8sHostNetwork:
                theme = "workload-isolation";
                return true;
            default:
                theme = string.Empty;
                return false;
        }
    }

    private static IReadOnlyList<string> ResolveInventoryPropertyKeys(
        InventoryTopologyCloudProvider cloudProvider,
        string logicalName)
    {
        if (cloudProvider is InventoryTopologyCloudProvider.Azure)
            return ResolveAzureInventoryPropertyKeys(logicalName);

        if (cloudProvider is InventoryTopologyCloudProvider.Aws)
            return ResolveAwsInventoryPropertyKeys(logicalName);

        return ResolveGcpInventoryPropertyKeys(logicalName);
    }

    private static IReadOnlyList<string> ResolveAzureInventoryPropertyKeys(string logicalName) =>
        logicalName switch
        {
            DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess => ["publicNetworkAccess"],
            DeclarationSecurityPropertyLogicalNames.AllowBlobPublicAccess => ["allowBlobPublicAccess"],
            DeclarationSecurityPropertyLogicalNames.HttpsOnly =>
            [
                "httpsOnly",
                "supportsHttpsTrafficOnly",
                "enableHttpsTrafficOnly",
            ],
            DeclarationSecurityPropertyLogicalNames.MinimumTlsVersion => ["minimalTlsVersion", "minimumTlsVersion"],
            DeclarationSecurityPropertyLogicalNames.SslEnforcementEnabled => ["sslEnforcementEnabled", "sslEnforcement"],
            DeclarationSecurityPropertyLogicalNames.StorageEncrypted => ["encryptionEnabled", "storageEncrypted"],
            DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction => ["defaultAction"],
            DeclarationSecurityPropertyLogicalNames.K8sPrivileged => ["privileged"],
            DeclarationSecurityPropertyLogicalNames.K8sHostNetwork => ["hostNetwork"],
            _ => [],
        };

    private static IReadOnlyList<string> ResolveAwsInventoryPropertyKeys(string logicalName) =>
        logicalName switch
        {
            DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess => ["publiclyAccessible"],
            DeclarationSecurityPropertyLogicalNames.HttpsOnly => ["supportsHttpsOnly"],
            DeclarationSecurityPropertyLogicalNames.MinimumTlsVersion => ["minimumTlsVersion"],
            DeclarationSecurityPropertyLogicalNames.SslEnforcementEnabled => ["sslEnforcementEnabled", "sslEnforcement"],
            DeclarationSecurityPropertyLogicalNames.StorageEncrypted => ["storageEncrypted"],
            DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction => ["defaultAction"],
            DeclarationSecurityPropertyLogicalNames.K8sPrivileged => ["privileged"],
            DeclarationSecurityPropertyLogicalNames.K8sHostNetwork => ["hostNetwork"],
            _ => [],
        };

    private static IReadOnlyList<string> ResolveGcpInventoryPropertyKeys(string logicalName) =>
        logicalName switch
        {
            DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess => ["ipv4Enabled", "enablePublicAccess"],
            DeclarationSecurityPropertyLogicalNames.HttpsOnly => ["requireSsl"],
            DeclarationSecurityPropertyLogicalNames.MinimumTlsVersion => ["sslMode"],
            DeclarationSecurityPropertyLogicalNames.StorageEncrypted => ["storageEncrypted"],
            DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction => ["defaultAction"],
            DeclarationSecurityPropertyLogicalNames.K8sPrivileged => ["privileged"],
            DeclarationSecurityPropertyLogicalNames.K8sHostNetwork => ["hostNetwork"],
            _ => [],
        };

    private static bool TryReadNestedNetworkAclDefaultAction(JsonElement properties, out string? value)
    {
        value = null;

        if (properties.ValueKind is not JsonValueKind.Object)
            return false;

        if (!TryGetPropertyIgnoreCase(properties, "networkAcls", out JsonElement networkAcls)
            || networkAcls.ValueKind is not JsonValueKind.Object)
            return false;

        return TryReadPropertyIgnoreCase(networkAcls, "defaultAction", out value);
    }

    private static bool TryReadNestedSiteConfigMinTlsVersion(JsonElement properties, out string? value)
    {
        value = null;

        if (properties.ValueKind is not JsonValueKind.Object)
            return false;

        if (!TryGetPropertyIgnoreCase(properties, "siteConfig", out JsonElement siteConfig)
            || siteConfig.ValueKind is not JsonValueKind.Object)
            return false;

        return TryReadPropertyIgnoreCase(siteConfig, "minTlsVersion", out value);
    }

    private static bool TryReadNestedAwsDbInstanceField(
        JsonElement properties,
        string fieldName,
        out string? value)
    {
        value = null;

        if (properties.ValueKind is not JsonValueKind.Object)
            return false;

        if (!TryGetPropertyIgnoreCase(properties, "DBInstance", out JsonElement dbInstance)
            || dbInstance.ValueKind is not JsonValueKind.Object)
        {
            return false;
        }

        return TryReadPropertyIgnoreCase(dbInstance, fieldName, out value);
    }

    private static bool TryReadNestedAzureEncryptionServiceEnabled(
        JsonElement properties, string serviceName, out string? value)
    {
        value = null;

        if (properties.ValueKind is not JsonValueKind.Object)
            return false;

        if (!TryGetPropertyIgnoreCase(properties, "encryption", out JsonElement encryption)
            || encryption.ValueKind is not JsonValueKind.Object)
        {
            return false;
        }

        if (!TryGetPropertyIgnoreCase(encryption, "services", out JsonElement services)
            || services.ValueKind is not JsonValueKind.Object)
        {
            return false;
        }

        if (!TryGetPropertyIgnoreCase(services, serviceName, out JsonElement service)
            || service.ValueKind is not JsonValueKind.Object)
        {
            return false;
        }

        return TryReadPropertyIgnoreCase(service, "enabled", out value);
    }

    private static bool TryReadNestedGcpIpConfigurationField(
        JsonElement properties,
        string fieldName,
        out string? value)
    {
        value = null;

        if (properties.ValueKind is not JsonValueKind.Object)
            return false;

        if (TryGetPropertyIgnoreCase(properties, "settings", out JsonElement settings)
            && settings.ValueKind is JsonValueKind.Object
            && TryGetPropertyIgnoreCase(settings, "ipConfiguration", out JsonElement ipConfiguration)
            && ipConfiguration.ValueKind is JsonValueKind.Object
            && TryReadPropertyIgnoreCase(ipConfiguration, fieldName, out value))
        {
            return true;
        }

        if (TryGetPropertyIgnoreCase(properties, "ipConfiguration", out JsonElement flatIpConfiguration)
            && flatIpConfiguration.ValueKind is JsonValueKind.Object)
        {
            return TryReadPropertyIgnoreCase(flatIpConfiguration, fieldName, out value);
        }

        return false;
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement element, string propertyName, out JsonElement value)
    {
        if (element.ValueKind is JsonValueKind.Object)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (!string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
                    continue;

                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static bool TryReadPropertyIgnoreCase(JsonElement properties, string key, out string? value)
    {
        if (!TryGetPropertyIgnoreCase(properties, key, out JsonElement element))
        {
            value = null;
            return false;
        }

        value = JsonElementToNormalizedString(element);
        return !string.IsNullOrWhiteSpace(value);
    }

    private static bool TryReadProperty(JsonElement properties, string key, out string? value)
    {
        if (!properties.TryGetProperty(key, out JsonElement element))
        {
            value = null;
            return false;
        }

        value = JsonElementToNormalizedString(element);
        return !string.IsNullOrWhiteSpace(value);
    }

    private static string? JsonElementToNormalizedString(JsonElement element) =>
        element.ValueKind switch
        {
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.String => element.GetString()?.Trim(),
            JsonValueKind.Number => element.GetRawText(),
            _ => null,
        };
}
