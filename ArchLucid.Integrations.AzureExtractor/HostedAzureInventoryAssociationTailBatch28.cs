using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

using Azure.Core;

namespace ArchLucid.Integrations.AzureExtractor;

internal static partial class HostedAzureInventoryNetworkAssociationBuilder
{
    private static void AddAssociationTailBatch28(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        AddSynapseIntegrationRuntimeSubnetAssociations(resource, rows, keys);
        AddHdInsightSubnetAssociations(resource, rows, keys);
        AddHdInsightStorageAssociations(resource, rows, keys);
        AddStreamAnalyticsOutputAssociations(resource, rows, keys);
        AddStreamAnalyticsInputAssociations(resource, rows, keys);
        AddPurviewStorageAssociations(resource, rows, keys);
        AddPurviewEventHubAssociations(resource, rows, keys);
        AddProvisioningServiceIotHubAssociations(resource, rows, keys);
        AddDatabricksWorkspaceAccessConnectorAssociations(resource, rows, keys);
        AddMlOnlineEndpointComputeAssociations(resource, rows, keys);
        AddEncryptionScopeKeyVaultAssociations(resource, rows, keys);
        AddLogicWorkflowIntegrationAccountAssociations(resource, rows, keys);
        AddHybridConnectionRelayAssociations(resource, rows, keys);
        AddSpringRuntimeSubnetAssociations(resource, rows, keys);
        AddSpringAppSubnetAssociations(resource, rows, keys);
        AddServiceFabricSubnetAssociations(resource, rows, keys);
        AddFrontDoorOriginPrivateLinkAssociations(resource, rows, keys);
        AddAfdRouteOriginGroupAssociations(resource, rows, keys);
        AddApimBackendResourceAssociations(resource, rows, keys);
    }

    private static void AddSynapseIntegrationRuntimeSubnetAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.Synapse/workspaces/integrationRuntimes", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string subnetId in ReadNamedArmIds(TryReadProperty(resource.Properties, "typeProperties"), "subnetId"))
        {
            AddArmIdRow(rows, keys, resource.ResourceId, subnetId, AzureInventoryRelationshipAssociationTypes.SynapseIntegrationRuntimeToSubnet);
        }
    }

    private static void AddHdInsightSubnetAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.HDInsight/clusters", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string subnetId in ReadNamedArmIds(TryReadProperty(resource.Properties, "computeProfile"), "subnet"))
        {
            AddArmIdRow(rows, keys, resource.ResourceId, subnetId, AzureInventoryRelationshipAssociationTypes.HdInsightToSubnet);
        }
    }

    private static void AddHdInsightStorageAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.HDInsight/clusters", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string storageId in ReadNamedArmIds(TryReadProperty(resource.Properties, "storageProfile"), "resourceId"))
        {
            AddArmIdRow(rows, keys, resource.ResourceId, storageId, AzureInventoryRelationshipAssociationTypes.HdInsightToStorage);
        }
    }

    private static void AddStreamAnalyticsOutputAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        AddStreamAnalyticsDatasourceAssociations(
            resource,
            rows,
            keys,
            "/outputs",
            AzureInventoryRelationshipAssociationTypes.StreamAnalyticsOutputToTarget);
    }

    private static void AddStreamAnalyticsInputAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        AddStreamAnalyticsDatasourceAssociations(
            resource,
            rows,
            keys,
            "/inputs",
            AzureInventoryRelationshipAssociationTypes.StreamAnalyticsInputToSource);
    }

    private static void AddStreamAnalyticsDatasourceAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys,
        string kindMarker,
        string associationType)
    {
        if (!resource.ResourceType.Contains("Microsoft.StreamAnalytics/", StringComparison.OrdinalIgnoreCase)
            || !resource.ResourceType.Contains(kindMarker, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string targetId in ReadNamedArmIds(
                     TryReadProperty(resource.Properties, "datasource"),
                     "resourceId",
                     "storageAccountResourceId",
                     "eventHubResourceId"))
        {
            AddArmIdRow(rows, keys, resource.ResourceId, targetId, associationType);
        }
    }

    private static void AddPurviewStorageAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Purview/accounts", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? storageId = FirstArmId(TryReadJsonPath(TryReadProperty(resource.Properties, "managedResources"), "storageAccount"));

        AddArmIdRow(rows, keys, resource.ResourceId, storageId, AzureInventoryRelationshipAssociationTypes.PurviewToStorage);
    }

    private static void AddPurviewEventHubAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Purview/accounts", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? namespaceId = FirstArmId(TryReadJsonPath(TryReadProperty(resource.Properties, "managedResources"), "eventHubNamespace"));

        AddArmIdRow(rows, keys, resource.ResourceId, namespaceId, AzureInventoryRelationshipAssociationTypes.PurviewToEventHub);
    }

    private static void AddProvisioningServiceIotHubAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Devices/provisioningServices", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach ((string? ResourceId, string? SubscriptionId, string? ResourceGroup, string? Name) hub in ReadIotHubLinks(
                     TryReadProperty(resource.Properties, "iotHubs")))
        {
            string? targetId = FirstArmId(hub.ResourceId);

            if (targetId is null)
            {
                // ARM often returns subscription, resource group, and hub name instead of an id.
                targetId = TryBuildIotHubArmId(resource.ResourceId, hub.SubscriptionId, hub.ResourceGroup, hub.Name);
            }

            AddArmIdRow(rows, keys, resource.ResourceId, targetId, AzureInventoryRelationshipAssociationTypes.ProvisioningServiceToIotHub);
        }
    }

    private static void AddDatabricksWorkspaceAccessConnectorAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Databricks/workspaces", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? connectorId = FirstArmId(TryReadProperty(resource.Properties, "accessConnector.id", "accessConnector"));

        AddArmIdRow(rows, keys, resource.ResourceId, connectorId, AzureInventoryRelationshipAssociationTypes.DatabricksWorkspaceToAccessConnector);
    }

    private static void AddMlOnlineEndpointComputeAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.MachineLearningServices/", StringComparison.OrdinalIgnoreCase)
            || !resource.ResourceType.Contains("onlineEndpoints", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? computeId = FirstArmId(TryReadProperty(resource.Properties, "compute.id", "compute"));

        AddArmIdRow(rows, keys, resource.ResourceId, computeId, AzureInventoryRelationshipAssociationTypes.MlOnlineEndpointToCompute);
    }

    private static void AddEncryptionScopeKeyVaultAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("/encryptionScopes", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? keyVaultJson = TryReadProperty(resource.Properties, "keyVaultProperties");
        string? keyUri = TryReadJsonPath(keyVaultJson, "keyUri");

        if (string.IsNullOrWhiteSpace(keyUri))
        {
            keyUri = TryReadJsonPath(keyVaultJson, "currentVersionedKeyIdentifier");
        }

        string? keyVaultId = TryInferKeyVaultArmIdFromUri(resource.ResourceId, keyUri);

        AddArmIdRow(rows, keys, resource.ResourceId, keyVaultId, AzureInventoryRelationshipAssociationTypes.EncryptionScopeToKeyVault);
    }

    private static void AddLogicWorkflowIntegrationAccountAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.Logic/workflows", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? accountId = FirstArmId(TryReadProperty(resource.Properties, "integrationAccount.id", "integrationAccount"));

        AddArmIdRow(rows, keys, resource.ResourceId, accountId, AzureInventoryRelationshipAssociationTypes.LogicWorkflowToIntegrationAccount);
    }

    private static void AddHybridConnectionRelayAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("hybridConnection", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? relayId = FirstArmId(TryReadProperty(resource.Properties, "relayArmUri"));

        AddArmIdRow(rows, keys, resource.ResourceId, relayId, AzureInventoryRelationshipAssociationTypes.HybridConnectionToRelay);
    }

    private static void AddSpringRuntimeSubnetAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        AddSpringSubnetAssociation(
            resource,
            rows,
            keys,
            "serviceRuntimeSubnetId",
            AzureInventoryRelationshipAssociationTypes.SpringToRuntimeSubnet);
    }

    private static void AddSpringAppSubnetAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        AddSpringSubnetAssociation(
            resource,
            rows,
            keys,
            "appSubnetId",
            AzureInventoryRelationshipAssociationTypes.SpringToAppSubnet);
    }

    private static void AddSpringSubnetAssociation(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys,
        string propertyName,
        string associationType)
    {
        if (!resource.ResourceType.Equals("Microsoft.AppPlatform/Spring", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? subnetId = FirstArmId(TryReadJsonPath(TryReadProperty(resource.Properties, "networkProfile"), propertyName));

        AddArmIdRow(rows, keys, resource.ResourceId, subnetId, associationType);
    }

    private static void AddServiceFabricSubnetAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.ServiceFabric/managedClusters", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? subnetId = FirstArmId(TryReadProperty(resource.Properties, "subnetId"));

        AddArmIdRow(rows, keys, resource.ResourceId, subnetId, AzureInventoryRelationshipAssociationTypes.ServiceFabricToSubnet);
    }

    private static void AddFrontDoorOriginPrivateLinkAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.Cdn/", StringComparison.OrdinalIgnoreCase)
            || !resource.ResourceType.Contains("/origins", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string privateLinkId in ReadNamedArmIds(TryReadProperty(resource.Properties, "sharedPrivateLinkResource"), "id"))
        {
            AddArmIdRow(rows, keys, resource.ResourceId, privateLinkId, AzureInventoryRelationshipAssociationTypes.FrontDoorOriginToPrivateLink);
        }
    }

    private static void AddAfdRouteOriginGroupAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.Cdn/", StringComparison.OrdinalIgnoreCase)
            || !resource.ResourceType.Contains("/routes", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? originGroupId = FirstArmId(TryReadProperty(resource.Properties, "originGroup.id", "originGroup"));

        AddArmIdRow(rows, keys, resource.ResourceId, originGroupId, AzureInventoryRelationshipAssociationTypes.AfdRouteToOriginGroup);
    }

    private static void AddApimBackendResourceAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.ApiManagement/", StringComparison.OrdinalIgnoreCase)
            || resource.ResourceId.IndexOf("/backends/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string? targetId = FirstArmId(TryReadProperty(resource.Properties, "resourceId"));

        AddArmIdRow(rows, keys, resource.ResourceId, targetId, AzureInventoryRelationshipAssociationTypes.ApimBackendToResource);
    }

    /// <summary>
    ///     Environment logs point at a workspace customer id when the payload has no workspace ARM id.
    ///     Match that id to an inventoried workspace. A workspace ARM id on the environment wins.
    /// </summary>
    private static void AddContainerAppEnvironmentLogAnalyticsAssociations(
        IReadOnlyList<HostedAzureArmResourceRecord> resources,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        Dictionary<string, string> workspaceIdByCustomerId = new(StringComparer.OrdinalIgnoreCase);

        foreach (HostedAzureArmResourceRecord resource in resources)
        {
            if (!IsLogAnalyticsWorkspace(resource))
            {
                continue;
            }

            string? customerId = TryReadProperty(resource.Properties, "customerId");

            if (string.IsNullOrWhiteSpace(customerId))
            {
                continue;
            }

            workspaceIdByCustomerId.TryAdd(customerId.Trim(), resource.ResourceId);
        }

        foreach (HostedAzureArmResourceRecord resource in resources)
        {
            if (!resource.ResourceType.Contains("managedEnvironments", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string? workspaceId = FirstArmId(TryReadProperty(
                resource.Properties,
                "appLogsConfiguration.logAnalyticsConfiguration.workspaceResourceId"));

            if (workspaceId is null)
            {
                string? customerId = TryReadProperty(
                    resource.Properties,
                    "appLogsConfiguration.logAnalyticsConfiguration.customerId");

                if (!string.IsNullOrWhiteSpace(customerId)
                    && workspaceIdByCustomerId.TryGetValue(customerId.Trim(), out string? matchedWorkspaceId))
                {
                    workspaceId = matchedWorkspaceId;
                }
            }

            AddArmIdRow(
                rows,
                keys,
                resource.ResourceId,
                workspaceId,
                AzureInventoryRelationshipAssociationTypes.ContainerAppEnvironmentToLogAnalytics);
        }
    }

    private static bool IsLogAnalyticsWorkspace(HostedAzureArmResourceRecord resource)
    {
        return resource.ResourceType.Contains("Microsoft.OperationalInsights/workspaces", StringComparison.OrdinalIgnoreCase)
            && !resource.ResourceType.Contains("/linkedStorageAccounts", StringComparison.OrdinalIgnoreCase)
            && !resource.ResourceType.Contains("/dataExports", StringComparison.OrdinalIgnoreCase);
    }

    private static List<string> ReadNamedArmIds(string? json, params string[] propertyNames)
    {
        List<string> found = [];

        if (string.IsNullOrWhiteSpace(json) || propertyNames.Length == 0)
        {
            return found;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);

            WalkNamedArmIds(document.RootElement, propertyNames, found);
        }
        catch (JsonException)
        {
            return found;
        }

        return found;
    }

    private static void WalkNamedArmIds(JsonElement element, string[] propertyNames, List<string> found)
    {
        if (element.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement item in element.EnumerateArray())
            {
                WalkNamedArmIds(item, propertyNames, found);
            }

            return;
        }

        if (element.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        foreach (JsonProperty property in element.EnumerateObject())
        {
            if (PropertyNameMatches(property.Name, propertyNames))
            {
                if (property.Value.ValueKind is JsonValueKind.String)
                {
                    string? armId = FirstArmId(property.Value.GetString());

                    if (!string.IsNullOrWhiteSpace(armId))
                    {
                        found.Add(armId);
                    }
                }

                if (property.Value.ValueKind is JsonValueKind.Array)
                {
                    foreach (JsonElement item in property.Value.EnumerateArray())
                    {
                        if (item.ValueKind is not JsonValueKind.String)
                        {
                            continue;
                        }

                        string? armId = FirstArmId(item.GetString());

                        if (!string.IsNullOrWhiteSpace(armId))
                        {
                            found.Add(armId);
                        }
                    }
                }
            }

            if (property.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
            {
                WalkNamedArmIds(property.Value, propertyNames, found);
            }
        }
    }

    private static bool PropertyNameMatches(string name, string[] propertyNames)
    {
        foreach (string propertyName in propertyNames)
        {
            if (name.Equals(propertyName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static List<(string? ResourceId, string? SubscriptionId, string? ResourceGroup, string? Name)> ReadIotHubLinks(string? json)
    {
        List<(string? ResourceId, string? SubscriptionId, string? ResourceGroup, string? Name)> links = [];

        if (string.IsNullOrWhiteSpace(json))
        {
            return links;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return links;
            }

            foreach (JsonElement item in document.RootElement.EnumerateArray())
            {
                if (item.ValueKind is not JsonValueKind.Object)
                {
                    continue;
                }

                links.Add((
                    TryReadNestedArmId(item, "resourceId"),
                    TryReadNestedArmId(item, "subscriptionId"),
                    TryReadNestedArmId(item, "resourceGroup"),
                    TryReadNestedArmId(item, "name")));
            }
        }
        catch (JsonException)
        {
            return links;
        }

        return links;
    }

    private static string? TryBuildIotHubArmId(
        string anchorResourceId,
        string? subscriptionId,
        string? resourceGroup,
        string? hubName)
    {
        if (string.IsNullOrWhiteSpace(resourceGroup)
            || string.IsNullOrWhiteSpace(hubName)
            || resourceGroup.Contains('/', StringComparison.Ordinal)
            || hubName.Contains('/', StringComparison.Ordinal))
        {
            return null;
        }

        string subscription = subscriptionId?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(subscription)
            && ResourceIdentifier.TryParse(anchorResourceId.Trim(), out ResourceIdentifier? anchor)
            && anchor is not null
            && !string.IsNullOrWhiteSpace(anchor.SubscriptionId))
        {
            subscription = anchor.SubscriptionId;
        }

        if (!Guid.TryParse(subscription, out Guid parsedSubscription))
        {
            return null;
        }

        string built =
            $"/subscriptions/{parsedSubscription:D}/resourceGroups/{resourceGroup.Trim()}/providers/Microsoft.Devices/IotHubs/{hubName.Trim()}";

        if (!ResourceIdentifier.TryParse(built, out _))
        {
            return null;
        }

        return built;
    }
}
