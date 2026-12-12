using System.Globalization;
using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

namespace ArchLucid.Integrations.AzureExtractor;

/// <summary>
///     Flattens ARM resource properties needed by SecureNow inventory materializers (IE-RF-04–06).
/// </summary>
internal static class HostedAzureInventoryResourcePropertyExpander
{
    public static Dictionary<string, object?> Expand(
        string resourceType,
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        ArgumentNullException.ThrowIfNull(properties);
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceType);

        if (propertiesElement.ValueKind is not JsonValueKind.Object)
        {
            return properties;
        }

        AddIdentityProperties(propertiesElement, properties);

        if (resourceType.Equals("Microsoft.EventGrid/topics", StringComparison.OrdinalIgnoreCase)
            || resourceType.Equals("Microsoft.EventGrid/domains", StringComparison.OrdinalIgnoreCase))
        {
            if (propertiesElement.TryGetProperty("disableLocalAuth", out JsonElement localAuth)
                && localAuth.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                properties["disableLocalAuth"] = localAuth.GetBoolean();
            }

            if (propertiesElement.TryGetProperty("publicNetworkAccess", out JsonElement publicAccess)
                && publicAccess.ValueKind == JsonValueKind.String)
            {
                properties["publicNetworkAccess"] = publicAccess.GetString();
            }

            AddJsonArrayProperty(propertiesElement, properties, "privateEndpointConnections");
        }

        if (resourceType.Contains("virtualMachines", StringComparison.OrdinalIgnoreCase))
        {
            AddVirtualMachineNetworkProfileProperties(propertiesElement, properties);
            AddVirtualMachineStorageProfileProperties(propertiesElement, properties);
            AddVirtualMachinePlacementAndDiagnosticsProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("networkInterfaces", StringComparison.OrdinalIgnoreCase))
        {
            AddNicProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("bastionHosts", StringComparison.OrdinalIgnoreCase))
        {
            AddBastionProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("virtualNetworkGateways", StringComparison.OrdinalIgnoreCase)
            || resourceType.Contains("expressRouteGateways", StringComparison.OrdinalIgnoreCase))
        {
            AddGatewayIpConfigurationSubnetIds(propertiesElement, properties);
        }

        if (resourceType.Contains("publicIPAddresses", StringComparison.OrdinalIgnoreCase))
        {
            AddPublicIpConfigurationProperty(propertiesElement, properties);
            AddArmReferenceProperty(propertiesElement, properties, "publicIPPrefix");
        }

        if (resourceType.Equals("Microsoft.Compute/diskEncryptionSets", StringComparison.OrdinalIgnoreCase))
        {
            AddDiskEncryptionSetProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.Network/trafficmanagerprofiles", StringComparison.OrdinalIgnoreCase))
        {
            AddTrafficManagerProfileProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("trafficmanagerprofiles/", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("/endpoints/", StringComparison.OrdinalIgnoreCase))
        {
            AddTrafficManagerEndpointProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("privateEndpoints", StringComparison.OrdinalIgnoreCase))
        {
            AddPrivateEndpointProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("networkSecurityGroups", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "securityRules");
        }

        if (resourceType.Contains("routeTables", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "routes");
        }

        if (resourceType.Contains("storageAccounts", StringComparison.OrdinalIgnoreCase)
            || resourceType.Contains("databaseAccounts", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "encryption");
        }

        if (resourceType.Contains("storageAccounts", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "networkAcls");
            AddJsonArrayProperty(propertiesElement, properties, "privateEndpointConnections");
            AddStorageAccountHnsProperty(propertiesElement, properties);
            AddStorageEncryptionKeyVaultProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("databaseAccounts", StringComparison.OrdinalIgnoreCase))
        {
            AddCosmosNetworkProperties(propertiesElement, properties);
            AddArmReferenceProperty(propertiesElement, properties, "keyVaultKeyUri");
        }

        if (resourceType.EndsWith("/virtualNetworks", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "subnets");
            AddJsonArrayProperty(
                propertiesElement,
                properties,
                AzureInventoryVnetPeeringParser.PeeringsPropertyKey);
            AddVirtualNetworkSubnetPolicyFlatten(propertiesElement, properties);
            AddVirtualNetworkDdosProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.Network/localNetworkGateways", StringComparison.OrdinalIgnoreCase))
        {
            AddLocalNetworkGatewayProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("networkWatchers", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("/flowLogs", StringComparison.OrdinalIgnoreCase))
        {
            AddFlowLogProperties(propertiesElement, properties);
        }

        if (AzureInventoryVnetPeeringParser.IsPeeringResourceType(resourceType))
        {
            AddRemoteVirtualNetworkIdProperty(propertiesElement, properties);
        }

        if (resourceType.Contains("networkSecurityPerimeters/resourceAssociations", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "privateLinkResource");
            AddArmReferenceProperty(propertiesElement, properties, "resource");
            AddArmReferenceProperty(propertiesElement, properties, "profile");

            if (propertiesElement.TryGetProperty("accessMode", out JsonElement accessModeElement)
                && accessModeElement.ValueKind is JsonValueKind.String)
            {
                string? accessMode = accessModeElement.GetString();

                if (!string.IsNullOrWhiteSpace(accessMode))
                {
                    properties["accessMode"] = accessMode.Trim();
                }
            }
        }

        if (AzureInventoryMonitorPrivateLinkScopeResourceTypes.IsScopeResourceType(resourceType))
        {
            AddJsonArrayProperty(propertiesElement, properties, "privateEndpointConnections");
            AddJsonArrayProperty(propertiesElement, properties, "scopedResources");
        }

        if (resourceType.Contains("privateLinkScopes/scopedResources", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "linkedResource");

            if (propertiesElement.TryGetProperty("linkedResourceId", out JsonElement linkedResourceIdElement)
                && linkedResourceIdElement.ValueKind is JsonValueKind.String)
            {
                string? linkedResourceId = linkedResourceIdElement.GetString();

                if (!string.IsNullOrWhiteSpace(linkedResourceId))
                {
                    properties["linkedResourceId"] = linkedResourceId.Trim();
                }
            }

            if (propertiesElement.TryGetProperty("kind", out JsonElement kindElement)
                && kindElement.ValueKind is JsonValueKind.String)
            {
                string? kind = kindElement.GetString();

                if (!string.IsNullOrWhiteSpace(kind))
                {
                    properties["kind"] = kind.Trim();
                }
            }
        }

        if (resourceType.Contains("applicationGateways", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "backendAddressPools");
            AddJsonArrayProperty(propertiesElement, properties, "frontendIPConfigurations");
            AddJsonArrayProperty(propertiesElement, properties, "httpListeners");
            AddJsonArrayProperty(propertiesElement, properties, "sslCertificates");
            AddArmReferenceProperty(propertiesElement, properties, "firewallPolicy");
            AddJsonObjectProperty(propertiesElement, properties, "webApplicationFirewallConfiguration");
        }

        if (resourceType.Contains("loadBalancers", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "backendAddressPools");
            AddJsonArrayProperty(propertiesElement, properties, "loadBalancingRules");
            AddJsonArrayProperty(propertiesElement, properties, "frontendIPConfigurations");
        }

        if (resourceType.Contains("virtualNetworkLinks", StringComparison.OrdinalIgnoreCase))
        {
            AddPrivateDnsLinkProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("Microsoft.Web/sites", StringComparison.OrdinalIgnoreCase))
        {
            AddAppServiceSubnetProperty(propertiesElement, properties);
            AddArmReferenceProperty(propertiesElement, properties, "serverFarmId");
            AddAppServiceNetworkAccessProperties(propertiesElement, properties);
            AddKindProperty(propertiesElement, properties);
            AddSiteWorkflowConnectionParameters(propertiesElement, properties);
            AddWebAppContainerImageProperty(propertiesElement, properties);
            AddWebAppRuntimeConfigurationEvidence(propertiesElement, properties);
        }

        if (resourceType.Contains("virtualMachineScaleSets", StringComparison.OrdinalIgnoreCase))
        {
            AddVirtualMachineScaleSetNetworkProfileProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("natGateways", StringComparison.OrdinalIgnoreCase))
        {
            AddNatGatewayProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.ServiceBus/namespaces", StringComparison.OrdinalIgnoreCase)
            || resourceType.Equals("Microsoft.EventHub/namespaces", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "networkRuleSets");
            AddPublicNetworkAccessStringOrBool(propertiesElement, properties);
        }

        if (resourceType.Contains("azureFirewalls", StringComparison.OrdinalIgnoreCase))
        {
            AddAzureFirewallProperties(propertiesElement, properties);
            AddArmReferenceProperty(propertiesElement, properties, "virtualHub");
        }

        if (resourceType.Contains("frontDoors", StringComparison.OrdinalIgnoreCase)
            || resourceType.Contains("Microsoft.Cdn/profiles", StringComparison.OrdinalIgnoreCase))
        {
            AddFrontDoorProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("Microsoft.App/containerApps", StringComparison.OrdinalIgnoreCase))
        {
            AddContainerAppProperties(propertiesElement, properties);
        }

        if (resourceType.Equals(
                "Microsoft.ContainerRegistry/registries",
                StringComparison.OrdinalIgnoreCase))
        {
            AddContainerRegistryNetworkProperties(propertiesElement, properties);
            AddJsonObjectProperty(propertiesElement, properties, "encryption");
        }

        if (resourceType.Contains("Microsoft.ContainerInstance/containerGroups", StringComparison.OrdinalIgnoreCase))
        {
            AddContainerGroupNetworkProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.AppConfiguration/configurationStores", StringComparison.OrdinalIgnoreCase))
        {
            AddAppConfigurationNetworkProperties(propertiesElement, properties);
            AddJsonObjectProperty(propertiesElement, properties, "encryption");
        }

        if (resourceType.Equals("Microsoft.Kusto/clusters", StringComparison.OrdinalIgnoreCase))
        {
            AddKustoClusterNetworkProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.Batch/batchAccounts", StringComparison.OrdinalIgnoreCase))
        {
            AddBatchAccountNetworkProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("Microsoft.Batch/batchAccounts/", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("/pools", StringComparison.OrdinalIgnoreCase))
        {
            AddBatchPoolNetworkProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.Compute/disks", StringComparison.OrdinalIgnoreCase)
            || resourceType.Equals("Microsoft.Compute/snapshots", StringComparison.OrdinalIgnoreCase))
        {
            AddManagedDiskNetworkProperties(propertiesElement, properties);
            AddJsonObjectProperty(propertiesElement, properties, "encryption");
            AddJsonObjectProperty(propertiesElement, properties, "creationData");
            AddArmReferenceProperty(propertiesElement, properties, "diskAccessId");
        }

        if (resourceType.Equals("Microsoft.Network/ipGroups", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "ipAddresses");
        }

        if (resourceType.Contains("firewallPolicies", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("/ruleCollectionGroups", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "ruleCollections");
        }

        if (resourceType.Contains("expressRouteCircuits", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("/peerings", StringComparison.OrdinalIgnoreCase))
        {
            AddExpressRoutePeeringProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("expressRouteCircuits", StringComparison.OrdinalIgnoreCase)
            && !resourceType.Contains("/peerings", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "peerings");
        }

        if (resourceType.Contains("privateLinkServices", StringComparison.OrdinalIgnoreCase))
        {
            AddPrivateLinkServiceProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.Network/dnsResolvers", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "virtualNetwork");
        }

        if (resourceType.Contains("dnsResolvers/", StringComparison.OrdinalIgnoreCase)
            && (resourceType.Contains("/inboundEndpoints", StringComparison.OrdinalIgnoreCase)
                || resourceType.Contains("/outboundEndpoints", StringComparison.OrdinalIgnoreCase)))
        {
            AddDnsResolverEndpointProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("dnsForwardingRulesets", StringComparison.OrdinalIgnoreCase))
        {
            AddDnsForwardingRulesetProperties(propertiesElement, properties);

            if (resourceType.Contains("/forwardingRules/", StringComparison.OrdinalIgnoreCase))
            {
                AddDnsForwardingRuleChildProperties(propertiesElement, properties);
            }
        }

        if (resourceType.Contains("managedEnvironments", StringComparison.OrdinalIgnoreCase))
        {
            AddManagedEnvironmentProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("managedClusters", StringComparison.OrdinalIgnoreCase))
        {
            AddManagedClusterProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("Databricks/workspaces", StringComparison.OrdinalIgnoreCase))
        {
            AddDatabricksWorkspaceProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("userAssignedIdentities", StringComparison.OrdinalIgnoreCase))
        {
            AddManagedIdentityPrincipalProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.Network/connections", StringComparison.OrdinalIgnoreCase))
        {
            AddNetworkConnectionProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.Logic/workflows", StringComparison.OrdinalIgnoreCase))
        {
            AddWorkflowDefinitionProperty(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.Compute/restorePointCollections", StringComparison.OrdinalIgnoreCase))
        {
            AddRestorePointCollectionProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.VirtualMachineImages/imageTemplates", StringComparison.OrdinalIgnoreCase))
        {
            AddImageTemplateProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("accessConnectors", StringComparison.OrdinalIgnoreCase))
        {
            AddAccessConnectorProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.Sql/servers", StringComparison.OrdinalIgnoreCase))
        {
            AddSqlServerNetworkProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("Microsoft.Sql/servers", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("/encryptionProtector", StringComparison.OrdinalIgnoreCase))
        {
            AddSqlEncryptionProtectorProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.KeyVault/vaults", StringComparison.OrdinalIgnoreCase)
            || resourceType.Equals("Microsoft.KeyVault/managedHSMs", StringComparison.OrdinalIgnoreCase))
        {
            AddKeyVaultNetworkProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.Network/virtualRouters", StringComparison.OrdinalIgnoreCase))
        {
            AddVirtualRouterProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.Network/vpnSites", StringComparison.OrdinalIgnoreCase))
        {
            AddVpnSiteProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.EventGrid/systemTopics", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "source");
        }

        if (resourceType.Contains("/vpnConnections", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "remoteVpnSite");
        }

        if (resourceType.Contains("Microsoft.Synapse/workspaces", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("/managedPrivateEndpoints/", StringComparison.OrdinalIgnoreCase))
        {
            AddSynapseManagedPrivateEndpointProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("virtualHubs", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("/hubRouteTables/", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "routes");
        }

        if (resourceType.Contains("hubVirtualNetworkConnections", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "routingConfiguration");
        }

        if (resourceType.Equals("Microsoft.DataFactory/factories", StringComparison.OrdinalIgnoreCase))
        {
            AddDataFactoryNetworkProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.Synapse/workspaces", StringComparison.OrdinalIgnoreCase))
        {
            AddSynapseNetworkProperties(propertiesElement, properties);
            AddJsonObjectProperty(propertiesElement, properties, "defaultDataLakeStorage");
        }

        if (resourceType.Equals("Microsoft.CognitiveServices/accounts", StringComparison.OrdinalIgnoreCase))
        {
            AddCognitiveServicesNetworkProperties(propertiesElement, properties);
            AddJsonObjectProperty(propertiesElement, properties, "encryption");
        }

        if (resourceType.Equals("Microsoft.ApiManagement/service", StringComparison.OrdinalIgnoreCase))
        {
            AddApiManagementNetworkProperties(propertiesElement, properties);
        }

        if (resourceType.Equals(
                "Microsoft.Network/privateDnsZones",
                StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "virtualNetworkLinks");
        }

        if (resourceType.Equals("Microsoft.Cache/redis", StringComparison.OrdinalIgnoreCase))
        {
            AddRedisCacheNetworkProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("Microsoft.Cache/redis/firewallRules", StringComparison.OrdinalIgnoreCase))
        {
            AddRedisFirewallRuleProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.Search/searchServices", StringComparison.OrdinalIgnoreCase))
        {
            AddSearchServiceNetworkProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.MachineLearningServices/workspaces", StringComparison.OrdinalIgnoreCase))
        {
            AddMachineLearningWorkspaceNetworkProperties(propertiesElement, properties);
            AddArmReferenceProperty(propertiesElement, properties, "keyVault");
            AddArmReferenceProperty(propertiesElement, properties, "storageAccount");
            AddArmReferenceProperty(propertiesElement, properties, "applicationInsights");
        }

        if (resourceType.Equals("Microsoft.Devices/IotHubs", StringComparison.OrdinalIgnoreCase))
        {
            AddIotHubNetworkProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.SignalRService/SignalR", StringComparison.OrdinalIgnoreCase))
        {
            AddSignalRNetworkProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.SignalRService/WebPubSub", StringComparison.OrdinalIgnoreCase))
        {
            AddWebPubSubNetworkProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.Sql/managedInstances", StringComparison.OrdinalIgnoreCase))
        {
            AddSqlManagedInstanceNetworkProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.DBforPostgreSQL/flexibleServers", StringComparison.OrdinalIgnoreCase)
            || resourceType.Equals("Microsoft.DBforMySQL/flexibleServers", StringComparison.OrdinalIgnoreCase))
        {
            AddFlexibleServerNetworkProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("Microsoft.DBforPostgreSQL/flexibleServers/firewallRules", StringComparison.OrdinalIgnoreCase)
            || resourceType.Contains("Microsoft.DBforMySQL/flexibleServers/firewallRules", StringComparison.OrdinalIgnoreCase))
        {
            AddFlexibleServerFirewallRuleProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.DBforPostgreSQL/servers", StringComparison.OrdinalIgnoreCase)
            || resourceType.Equals("Microsoft.DBforMySQL/servers", StringComparison.OrdinalIgnoreCase)
            || resourceType.Equals("Microsoft.DBforMariaDB/servers", StringComparison.OrdinalIgnoreCase))
        {
            AddFlexibleServerNetworkProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("/firewallRules", StringComparison.OrdinalIgnoreCase)
            && (resourceType.Contains("Microsoft.DBforPostgreSQL/servers", StringComparison.OrdinalIgnoreCase)
                || resourceType.Contains("Microsoft.DBforMySQL/servers", StringComparison.OrdinalIgnoreCase)
                || resourceType.Contains("Microsoft.DBforMariaDB/servers", StringComparison.OrdinalIgnoreCase)))
        {
            AddFlexibleServerFirewallRuleProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.Cache/redisEnterprise", StringComparison.OrdinalIgnoreCase))
        {
            AddRedisEnterpriseNetworkProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("Microsoft.MachineLearningServices/workspaces/computes", StringComparison.OrdinalIgnoreCase))
        {
            AddMachineLearningComputeProperties(propertiesElement, properties);
        }

        if (resourceType.Contains("/volumes", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("Microsoft.NetApp", StringComparison.OrdinalIgnoreCase))
        {
            AddNetAppVolumeNetworkProperties(propertiesElement, properties);
        }

        if (resourceType.Equals("Microsoft.Fabric/capacities", StringComparison.OrdinalIgnoreCase)
            || resourceType.Equals("Microsoft.PowerBIDedicated/capacities", StringComparison.OrdinalIgnoreCase))
        {
            AddCapacityPublicNetworkAccess(propertiesElement, properties);
        }

        if (resourceType.Contains("/failoverGroups/", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "partnerServers");
        }

        if (resourceType.Contains("/disasterRecoveryConfigs/", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "partnerNamespace");
            AddArmReferenceProperty(propertiesElement, properties, "partnerArmResourceId");
        }

        if (resourceType.Contains("/sharedPrivateLinkResources/", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "privateLinkResourceId");
        }

        if (resourceType.Equals("Microsoft.Network/virtualWans", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "virtualHubs");
        }

        if (resourceType.Contains("hostingEnvironments", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "virtualNetwork");
            AddArmReferenceProperty(propertiesElement, properties, "vnetSubnetId");
        }

        if (resourceType.Equals("Microsoft.Web/certificates", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "keyVaultId");
            AddArmReferenceProperty(propertiesElement, properties, "keyVaultSecretName");
        }

        if (resourceType.Equals("Microsoft.EventHub/namespaces", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "clusterArmId");
        }

        if (resourceType.Equals("Microsoft.DBforPostgreSQL/flexibleServers", StringComparison.OrdinalIgnoreCase)
            || resourceType.Equals("Microsoft.DBforMySQL/flexibleServers", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "sourceServerResourceId");
            AddJsonObjectProperty(propertiesElement, properties, "dataEncryption");
        }

        if (resourceType.Equals("Microsoft.Devices/IotHubs", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "routing");
        }

        if (resourceType.Equals("Microsoft.Batch/batchAccounts", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "autoStorage");
        }

        if (resourceType.Equals("Microsoft.ApiManagement/service", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "additionalLocations");
        }

        if (resourceType.Contains("frontDoors", StringComparison.OrdinalIgnoreCase)
            || resourceType.Contains("Microsoft.Cdn/profiles", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "secrets");
        }

        if (resourceType.Equals("Microsoft.Web/serverFarms", StringComparison.OrdinalIgnoreCase)
            || resourceType.Equals("Microsoft.Web/serverfarms", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "hostingEnvironmentProfile");
        }

        if (resourceType.Contains("virtualHubs", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("/routingIntent", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "routingPolicies");
        }

        if (resourceType.Equals("Microsoft.Insights/components", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "WorkspaceResourceId");
        }

        if (resourceType.Equals("Microsoft.Insights/dataCollectionRules", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "destinations");
        }

        if (resourceType.Contains("/linkedServers", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("Microsoft.Cache/redis", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "linkedRedisCacheId");
        }

        if (resourceType.Contains("/replicationLinks", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("Microsoft.Sql/servers", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "partnerServer");
            AddArmReferenceProperty(propertiesElement, properties, "partnerDatabase");
        }

        if (resourceType.Contains("firewallPolicies", StringComparison.OrdinalIgnoreCase)
            && !resourceType.Contains("/ruleCollectionGroups", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "basePolicy");
            AddJsonObjectProperty(propertiesElement, properties, "transportSecurity");
        }

        if (resourceType.Contains("auditingSettings", StringComparison.OrdinalIgnoreCase)
            || resourceType.Contains("extendedAuditingSettings", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "storageEndpoint");
            AddArmReferenceProperty(propertiesElement, properties, "storageAccountResourceId");
        }

        if (resourceType.Contains("/instanceFailoverGroups", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "managedInstancePairs");
        }

        if (resourceType.Contains("databaseAccounts", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "restoreParameters");
        }

        if (resourceType.Contains("Microsoft.Kusto/clusters/databases", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "leaderClusterResourceId");
        }

        if (resourceType.Equals("Microsoft.Batch/batchAccounts", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "encryption");
        }

        if (resourceType.Contains("Microsoft.NetApp", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("/volumes", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "dataProtection");
        }

        if (resourceType.Contains("/namedValues", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "keyVault");
        }

        if (resourceType.Contains("/loggers", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("Microsoft.ApiManagement", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "resourceId");
            AddJsonObjectProperty(propertiesElement, properties, "credentials");
        }

        if (resourceType.Equals("Microsoft.Insights/metricalerts", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "scopes");
            AddJsonArrayProperty(propertiesElement, properties, "actions");
        }

        if (resourceType.Equals("Microsoft.Insights/autoscalesettings", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "targetResourceUri");
        }

        if (resourceType.Contains("/linkedStorageAccounts", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "storageAccountIds");
        }

        if (resourceType.Contains("dataCollectionRuleAssociations", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "dataCollectionRuleId");
        }

        if (resourceType.Contains("/backupInstances", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "dataSource");
        }

        if (resourceType.Contains("virtualMachineScaleSets", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "proximityPlacementGroup");
        }

        if (resourceType.Contains("virtualMachines", StringComparison.OrdinalIgnoreCase)
            && !resourceType.Contains("virtualMachineScaleSets", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "host");
        }

        if (resourceType.Contains("publicIPAddresses", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "ddosSettings");
        }

        if (resourceType.Contains("loadBalancers", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "outboundRules");
            AddJsonArrayProperty(propertiesElement, properties, "inboundNatRules");
        }

        if (resourceType.Equals("Microsoft.Network/expressRoutePorts", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "circuits");
        }

        if (resourceType.Contains("/connectionMonitors", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "endpoints");
        }

        if (resourceType.Contains("/packetCaptures", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "target");
        }

        if (resourceType.Contains("/staticMembers", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "resourceId");
        }

        if (resourceType.Contains("p2sVpnGateways", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "vpnServerConfiguration");
            AddJsonArrayProperty(propertiesElement, properties, "p2SConnectionConfigurations");
        }

        if (resourceType.Contains("Microsoft.Sql/servers/databases", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "elasticPoolId");
        }

        if (IsSingleDatabaseServerType(resourceType))
        {
            AddArmReferenceProperty(propertiesElement, properties, "virtualNetworkSubnetId");
        }

        if (resourceType.Contains("virtualNetworkRules", StringComparison.OrdinalIgnoreCase)
            && (resourceType.Contains("Microsoft.DBforMySQL/servers", StringComparison.OrdinalIgnoreCase)
                || resourceType.Contains("Microsoft.DBforPostgreSQL/servers", StringComparison.OrdinalIgnoreCase)
                || resourceType.Contains("Microsoft.DBforMariaDB/servers", StringComparison.OrdinalIgnoreCase)))
        {
            AddArmReferenceProperty(propertiesElement, properties, "virtualNetworkSubnetId");
        }

        if (resourceType.Equals("Microsoft.Cache/redisEnterprise", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "subnetId");
        }

        if (resourceType.Equals("Microsoft.Sql/managedInstances", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "privateDnsZoneId");
        }

        if (resourceType.Contains("Microsoft.DataFactory/factories/integrationRuntimes", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "typeProperties");
        }

        if (resourceType.Contains("/versions", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("Microsoft.Compute/galleries", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "storageProfile");
        }

        if (resourceType.Contains("Microsoft.Synapse/workspaces/integrationRuntimes", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "typeProperties");
        }

        if (resourceType.Equals("Microsoft.HDInsight/clusters", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "computeProfile");
            AddJsonObjectProperty(propertiesElement, properties, "storageProfile");
        }

        if (resourceType.Contains("Microsoft.StreamAnalytics/streamingjobs/outputs", StringComparison.OrdinalIgnoreCase)
            || resourceType.Contains("Microsoft.StreamAnalytics/streamingjobs/inputs", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "datasource");
        }

        if (resourceType.Equals("Microsoft.Purview/accounts", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "managedResources");
        }

        if (resourceType.Equals("Microsoft.Devices/provisioningServices", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "iotHubs");
        }

        if (resourceType.Contains("Microsoft.MachineLearningServices/", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("onlineEndpoints", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "compute");
        }

        if (resourceType.Contains("/encryptionScopes", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "keyVaultProperties");
        }

        if (resourceType.Contains("Microsoft.Logic/workflows", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "integrationAccount");
        }

        if (resourceType.Contains("hybridConnection", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "relayArmUri");
        }

        if (resourceType.Equals("Microsoft.AppPlatform/Spring", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "networkProfile");
        }

        if (resourceType.Equals("Microsoft.ServiceFabric/managedClusters", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "subnetId");
        }

        if (resourceType.Contains("Microsoft.OperationalInsights/workspaces", StringComparison.OrdinalIgnoreCase)
            && !resourceType.Contains("/linkedStorageAccounts", StringComparison.OrdinalIgnoreCase)
            && !resourceType.Contains("/dataExports", StringComparison.OrdinalIgnoreCase))
        {
            AddWorkspaceCustomerId(propertiesElement, properties);
        }

        if (resourceType.Contains("Microsoft.Cdn/", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("/origins", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "sharedPrivateLinkResource");
        }

        if (resourceType.Contains("Microsoft.Cdn/", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("/routes", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "originGroup");
        }

        if (resourceType.Contains("Microsoft.ApiManagement/", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("/backends", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "resourceId");
        }

        if (resourceType.Contains("Microsoft.ApiManagement/", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("/certificates", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "keyVault");
        }

        if (resourceType.Equals("Microsoft.Insights/actionGroups", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonArrayProperty(propertiesElement, properties, "logicAppReceivers");
            AddJsonArrayProperty(propertiesElement, properties, "azureFunctionReceivers");
            AddJsonArrayProperty(propertiesElement, properties, "automationRunbookReceivers");
        }

        if (resourceType.Equals("Microsoft.Insights/activityLogAlerts", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "actions");
            AddJsonArrayProperty(propertiesElement, properties, "scopes");
        }

        if (resourceType.Equals("Microsoft.Insights/scheduledQueryRules", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "actions");
            AddJsonObjectProperty(propertiesElement, properties, "action");
            AddJsonObjectProperty(propertiesElement, properties, "source");
            AddJsonArrayProperty(propertiesElement, properties, "scopes");
        }

        if (resourceType.Equals("Microsoft.Insights/dataCollectionRules", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "dataCollectionEndpointId");
        }

        if (resourceType.Contains("/dataExports", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "destination");
        }

        if (resourceType.Contains("Microsoft.AlertsManagement/", StringComparison.OrdinalIgnoreCase)
            && (resourceType.Contains("alertProcessingRules", StringComparison.OrdinalIgnoreCase)
                || resourceType.Contains("actionRules", StringComparison.OrdinalIgnoreCase)))
        {
            AddJsonArrayProperty(propertiesElement, properties, "scopes");
        }

        if (resourceType.Contains("configurationAssignments", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "maintenanceConfigurationId");
        }

        if (resourceType.Contains("/backupInstances", StringComparison.OrdinalIgnoreCase))
        {
            AddJsonObjectProperty(propertiesElement, properties, "policyInfo");
        }

        if (resourceType.Contains("cloudEndpoints", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "storageAccountResourceId");
            AddArmReferenceProperty(propertiesElement, properties, "storageAccountId");
        }

        if (resourceType.Contains("vulnerabilityAssessments", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "storageContainerPath");
        }

        if (resourceType.Contains("Microsoft.Authorization/policyAssignments", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "scope");
        }

        if (resourceType.Contains("Microsoft.DigitalTwins/", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("/endpoints", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "eventHubResourceId");
            AddArmReferenceProperty(propertiesElement, properties, "resourceId");
        }

        if (resourceType.Equals("Microsoft.BotService/botServices", StringComparison.OrdinalIgnoreCase))
        {
            AddArmReferenceProperty(propertiesElement, properties, "applicationInsightsResourceId");
            AddArmReferenceProperty(propertiesElement, properties, "appInsightsResourceId");
            AddArmReferenceProperty(propertiesElement, properties, "developerAppInsightsResourceId");
        }

        return properties;
    }

    private static void AddRestorePointCollectionProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddArmReferenceProperty(propertiesElement, properties, "source");
    }

    private static void AddImageTemplateProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddArmReferenceProperty(propertiesElement, properties, "source");
        AddJsonArrayProperty(propertiesElement, properties, "distribute");
    }

    private static void AddAccessConnectorProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddArmReferenceProperty(propertiesElement, properties, "targetResourceId");
        AddArmReferenceProperty(propertiesElement, properties, "externalResourceId");
        AddArmReferenceProperty(propertiesElement, properties, "storageAccountResourceId");
    }

    private static void AddNetworkConnectionProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddArmReferenceProperty(propertiesElement, properties, "connectionType");
        AddArmReferenceProperty(propertiesElement, properties, "virtualNetworkGateway1");
        AddArmReferenceProperty(propertiesElement, properties, "virtualNetworkGateway2");
        AddArmReferenceProperty(propertiesElement, properties, "localNetworkGateway2");
        AddArmReferenceProperty(propertiesElement, properties, "remoteVirtualNetwork");
        AddArmReferenceProperty(propertiesElement, properties, "expressRouteCircuit");
        AddArmReferenceProperty(propertiesElement, properties, "peer");
    }

    private static void AddWorkflowDefinitionProperty(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (propertiesElement.TryGetProperty("definition", out JsonElement definitionElement)
            && definitionElement.ValueKind is not JsonValueKind.Null
            && definitionElement.ValueKind is not JsonValueKind.Undefined)
        {
properties["definition"] = AzureExtractorSensitivePropertyRedactor.RedactStructuredJson(definitionElement);
        }
    }

    private static void AddArmReferenceProperty(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties,
        string propertyName)
    {
        if (!propertiesElement.TryGetProperty(propertyName, out JsonElement valueElement))
        {
            return;
        }

        if (valueElement.ValueKind is JsonValueKind.String)
        {
            string? directValue = valueElement.GetString();

            if (!string.IsNullOrWhiteSpace(directValue))
            {
                properties[propertyName] = directValue.Trim();
            }

            return;
        }

        if (valueElement.ValueKind is JsonValueKind.Object
            && valueElement.TryGetProperty("id", out JsonElement idElement)
            && idElement.ValueKind is JsonValueKind.String)
        {
            string? armId = idElement.GetString();

            if (!string.IsNullOrWhiteSpace(armId))
            {
                properties[$"{propertyName}.id"] = armId.Trim();
            }
        }
    }

    private static void AddRemoteVirtualNetworkIdProperty(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        string? remoteVnetId = AzureInventoryVnetPeeringParser.TryReadRemoteVnetId(propertiesElement);

        if (string.IsNullOrWhiteSpace(remoteVnetId))
        {
            return;
        }

        properties[AzureInventoryVnetPeeringParser.RemoteVirtualNetworkIdPropertyKey] = remoteVnetId;
    }

    private static void AddJsonArrayProperty(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties,
        string propertyName)
    {
        if (!propertiesElement.TryGetProperty(propertyName, out JsonElement arrayElement)
            || arrayElement.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        properties[propertyName] = arrayElement.GetRawText();
    }

    private static void AddJsonObjectProperty(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties,
        string propertyName)
    {
        if (!propertiesElement.TryGetProperty(propertyName, out JsonElement objectElement)
            || objectElement.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        properties[propertyName] = objectElement.GetRawText();
    }

    private static void AddVirtualMachineNetworkProfileProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("networkProfile", out JsonElement networkProfile)
            || networkProfile.ValueKind is not JsonValueKind.Object
            || !networkProfile.TryGetProperty("networkInterfaces", out JsonElement networkInterfaces)
            || networkInterfaces.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        WriteIndexedTopLevelArmIds(
            networkInterfaces,
            properties,
            "networkProfile.networkInterfaces",
            "networkProfile.networkInterfaces");
    }

    private static void AddVirtualMachineStorageProfileProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("storageProfile", out JsonElement storageProfile)
            || storageProfile.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        if (storageProfile.TryGetProperty("osDisk", out JsonElement osDisk)
            && osDisk.ValueKind is JsonValueKind.Object)
        {
            string? osDiskId = TryReadNestedString(osDisk, "managedDisk", "id");

            if (!string.IsNullOrWhiteSpace(osDiskId))
            {
                properties["storageProfile.osDisk.managedDisk.id"] = osDiskId.Trim();
            }
        }

        AddJsonArrayProperty(storageProfile, properties, "dataDisks");
    }

    private static void AddNicProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (propertiesElement.TryGetProperty("networkSecurityGroup", out JsonElement nsgElement)
            && nsgElement.ValueKind is JsonValueKind.Object
            && nsgElement.TryGetProperty("id", out JsonElement nsgIdElement)
            && nsgIdElement.ValueKind is JsonValueKind.String)
        {
            string? nsgId = nsgIdElement.GetString();

            if (!string.IsNullOrWhiteSpace(nsgId))
            {
                properties["networkSecurityGroup.id"] = nsgId.Trim();
            }
        }

        if (propertiesElement.TryGetProperty("privateEndpoint", out JsonElement privateEndpointElement)
            && privateEndpointElement.ValueKind is JsonValueKind.Object
            && privateEndpointElement.TryGetProperty("id", out JsonElement privateEndpointIdElement)
            && privateEndpointIdElement.ValueKind is JsonValueKind.String)
        {
            string? privateEndpointId = privateEndpointIdElement.GetString();

            if (!string.IsNullOrWhiteSpace(privateEndpointId))
            {
                properties["privateEndpoint.id"] = privateEndpointId.Trim();
            }
        }

        if (!propertiesElement.TryGetProperty("ipConfigurations", out JsonElement ipConfigurations)
            || ipConfigurations.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        int index = 0;

        foreach (JsonElement ipConfiguration in ipConfigurations.EnumerateArray())
        {
            if (ipConfiguration.TryGetProperty("properties", out JsonElement ipConfigurationProperties)
                && ipConfigurationProperties.ValueKind is JsonValueKind.Object)
            {
                string? subnetId = TryReadNestedString(ipConfigurationProperties, "subnet", "id");
                string? publicIpId = TryReadNestedString(ipConfigurationProperties, "publicIPAddress", "id");

                if (!string.IsNullOrWhiteSpace(subnetId))
                {
                    properties[$"ipConfiguration.subnet.id[{index}]"] = subnetId;
                }

                if (!string.IsNullOrWhiteSpace(publicIpId))
                {
                    properties[$"ipConfiguration.publicIPAddress.id[{index}]"] = publicIpId;
                }

                AddNicApplicationSecurityGroupIds(ipConfigurationProperties, properties, index);
                AddNicBackendAttachmentIds(ipConfigurationProperties, properties, index);

                if (index == 0 && !string.IsNullOrWhiteSpace(subnetId))
                {
                    properties["ipConfiguration.subnet.id"] = subnetId;
                }
            }

            index++;
        }
    }

    private static void AddVirtualMachinePlacementAndDiagnosticsProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddArmReferenceProperty(propertiesElement, properties, "availabilitySet");
        AddArmReferenceProperty(propertiesElement, properties, "proximityPlacementGroup");

        if (!propertiesElement.TryGetProperty("diagnosticsProfile", out JsonElement diagnosticsProfile)
            || diagnosticsProfile.ValueKind is not JsonValueKind.Object
            || !diagnosticsProfile.TryGetProperty("bootDiagnostics", out JsonElement bootDiagnostics)
            || bootDiagnostics.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        if (bootDiagnostics.TryGetProperty("storageUri", out JsonElement storageUriElement)
            && storageUriElement.ValueKind is JsonValueKind.String)
        {
            string? storageUri = storageUriElement.GetString();

            if (!string.IsNullOrWhiteSpace(storageUri))
            {
                properties["diagnosticsProfile.bootDiagnostics.storageUri"] = storageUri.Trim();
            }
        }
    }

    private static void AddNicBackendAttachmentIds(
        JsonElement ipConfigurationProperties,
        Dictionary<string, object?> properties,
        int ipConfigurationIndex)
    {
        AddNicReferenceArrayIds(
            ipConfigurationProperties,
            properties,
            ipConfigurationIndex,
            "loadBalancerBackendAddressPools",
            "loadBalancerBackendAddressPool.id");

        AddNicReferenceArrayIds(
            ipConfigurationProperties,
            properties,
            ipConfigurationIndex,
            "applicationGatewayBackendAddressPools",
            "applicationGatewayBackendAddressPool.id");

        if (ipConfigurationProperties.TryGetProperty("gatewayLoadBalancer", out JsonElement gatewayLoadBalancer)
            && gatewayLoadBalancer.ValueKind is JsonValueKind.Object
            && gatewayLoadBalancer.TryGetProperty("id", out JsonElement gatewayIdElement)
            && gatewayIdElement.ValueKind is JsonValueKind.String)
        {
            string? gatewayId = gatewayIdElement.GetString();

            if (!string.IsNullOrWhiteSpace(gatewayId))
            {
                properties[$"gatewayLoadBalancer.id[{ipConfigurationIndex}]"] = gatewayId.Trim();
            }
        }
    }

    private static void AddNicReferenceArrayIds(
        JsonElement ipConfigurationProperties,
        Dictionary<string, object?> properties,
        int ipConfigurationIndex,
        string arrayPropertyName,
        string flattenedKeyPrefix)
    {
        if (!ipConfigurationProperties.TryGetProperty(arrayPropertyName, out JsonElement pools)
            || pools.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        int poolIndex = 0;

        foreach (JsonElement pool in pools.EnumerateArray())
        {
            string? poolId = TryReadNestedString(pool, "id");

            if (!string.IsNullOrWhiteSpace(poolId))
            {
                properties[$"{flattenedKeyPrefix}[{ipConfigurationIndex}:{poolIndex}]"] = poolId.Trim();
            }

            poolIndex++;
        }
    }

    private static void AddNicApplicationSecurityGroupIds(
        JsonElement ipConfigurationProperties,
        Dictionary<string, object?> properties,
        int ipConfigurationIndex)
    {
        if (!ipConfigurationProperties.TryGetProperty("applicationSecurityGroups", out JsonElement applicationSecurityGroups)
            || applicationSecurityGroups.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        int asgIndex = 0;

        foreach (JsonElement applicationSecurityGroup in applicationSecurityGroups.EnumerateArray())
        {
            string? armId = TryReadNestedString(applicationSecurityGroup, "id");

            if (!string.IsNullOrWhiteSpace(armId))
            {
                properties[$"ipConfiguration.applicationSecurityGroups.id[{asgIndex}]"] = armId.Trim();
            }

            asgIndex++;
        }
    }

    private static void AddGatewayIpConfigurationSubnetIds(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("ipConfigurations", out JsonElement ipConfigurations)
            || ipConfigurations.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        int index = 0;

        foreach (JsonElement ipConfiguration in ipConfigurations.EnumerateArray())
        {
            string? subnetId = TryReadNestedString(ipConfiguration, "properties", "subnet", "id");

            if (!string.IsNullOrWhiteSpace(subnetId))
            {
                properties[$"ipConfiguration.subnet.id[{index}]"] = subnetId.Trim();

                if (index == 0)
                {
                    properties["ipConfiguration.subnet.id"] = subnetId.Trim();
                }
            }

            string? publicIpId = TryReadNestedString(ipConfiguration, "properties", "publicIPAddress", "id");

            if (!string.IsNullOrWhiteSpace(publicIpId))
            {
                properties[$"ipConfiguration.publicIPAddress.id[{index}]"] = publicIpId.Trim();
            }

            index++;
        }
    }

    private static void AddBastionProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("ipConfigurations", out JsonElement ipConfigurations)
            || ipConfigurations.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        int index = 0;

        foreach (JsonElement ipConfiguration in ipConfigurations.EnumerateArray())
        {
            if (ipConfiguration.TryGetProperty("properties", out JsonElement ipConfigurationProperties)
                && ipConfigurationProperties.ValueKind is JsonValueKind.Object)
            {
                string? subnetId = TryReadNestedString(ipConfigurationProperties, "subnet", "id");
                string? publicIpId = TryReadNestedString(ipConfigurationProperties, "publicIPAddress", "id");

                if (!string.IsNullOrWhiteSpace(subnetId))
                {
                    properties[$"ipConfiguration.subnet.id[{index}]"] = subnetId;

                    if (index == 0)
                    {
                        properties["ipConfiguration.subnet.id"] = subnetId;
                    }
                }

                if (!string.IsNullOrWhiteSpace(publicIpId))
                {
                    properties[$"ipConfiguration.publicIPAddress.id[{index}]"] = publicIpId;
                }
            }

            index++;
        }
    }

    private static void AddPrivateEndpointProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        int privateLinkServiceIndex = 0;
        AddPrivateLinkConnections(propertiesElement, properties, "privateLinkServiceConnections", ref privateLinkServiceIndex);
        AddPrivateLinkConnections(propertiesElement, properties, "manualPrivateLinkServiceConnections", ref privateLinkServiceIndex);

        if (propertiesElement.TryGetProperty("subnet", out JsonElement subnetElement)
            && subnetElement.ValueKind is JsonValueKind.Object
            && subnetElement.TryGetProperty("id", out JsonElement subnetIdElement)
            && subnetIdElement.ValueKind is JsonValueKind.String)
        {
            string? subnetId = subnetIdElement.GetString();

            if (!string.IsNullOrWhiteSpace(subnetId))
            {
                properties["subnet.id"] = subnetId.Trim();
            }
        }

        if (propertiesElement.TryGetProperty("networkInterfaces", out JsonElement networkInterfaces))
        {
            WriteIndexedTopLevelArmIds(
                networkInterfaces,
                properties,
                "networkInterfaces",
                "networkInterfaces");
        }

        AddJsonArrayProperty(propertiesElement, properties, "privateDnsZoneGroups");
        AddJsonArrayProperty(propertiesElement, properties, "customDnsConfigs");

        // Preserve only the target and approval state from each connection, not arbitrary descriptions.

        foreach (string key in new[] { "privateLinkServiceConnections", "manualPrivateLinkServiceConnections" })
        {
            if (!propertiesElement.TryGetProperty(key, out JsonElement connections)
                || connections.ValueKind != JsonValueKind.Array)
                continue;

            List<object> sanitized = [];

            foreach (JsonElement connection in connections.EnumerateArray())
            {
                if (connection.ValueKind != JsonValueKind.Object
                    || !connection.TryGetProperty("properties", out JsonElement body)
                    || body.ValueKind != JsonValueKind.Object)
                {
                    sanitized.Add(new { });
                    continue;
                }

                string? target = TryReadPrivateLinkServiceId(connection);
                string? status = body.TryGetProperty("privateLinkServiceConnectionState", out JsonElement state)
                    && state.ValueKind == JsonValueKind.Object
                    && state.TryGetProperty("status", out JsonElement statusElement)
                    && statusElement.ValueKind == JsonValueKind.String
                    ? statusElement.GetString() : null;
                sanitized.Add(new { properties = new { privateLinkServiceId = target,
                    privateLinkServiceConnectionState = new { status } } });
            }
            properties[key] = JsonSerializer.Serialize(sanitized);
        }
    }

    private static void AddPrivateLinkConnections(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties,
        string propertyName,
        ref int index)
    {
        if (!propertiesElement.TryGetProperty(propertyName, out JsonElement connections)
            || connections.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        foreach (JsonElement connection in connections.EnumerateArray())
        {
            string? targetId = TryReadPrivateLinkServiceId(connection);

            if (!string.IsNullOrWhiteSpace(targetId))
            {
                properties[$"privateLinkServiceId[{index}]"] = targetId.Trim();

                if (!properties.ContainsKey("privateLinkServiceId"))
                {
                    properties["privateLinkServiceId"] = targetId.Trim();
                }
            }

            index++;
        }
    }

    private static string? TryReadPrivateLinkServiceId(JsonElement connection)
    {
        if (connection.TryGetProperty("properties", out JsonElement connectionProperties)
            && connectionProperties.ValueKind is JsonValueKind.Object
            && connectionProperties.TryGetProperty("privateLinkServiceId", out JsonElement nestedTarget)
            && nestedTarget.ValueKind is JsonValueKind.String)
        {
            return nestedTarget.GetString();
        }

        if (connection.TryGetProperty("privateLinkServiceId", out JsonElement directTarget)
            && directTarget.ValueKind is JsonValueKind.String)
        {
            return directTarget.GetString();
        }

        return null;
    }

    private static void AddPrivateDnsLinkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (propertiesElement.TryGetProperty("virtualNetwork", out JsonElement virtualNetwork)
            && virtualNetwork.ValueKind is JsonValueKind.Object
            && virtualNetwork.TryGetProperty("id", out JsonElement vnetIdElement)
            && vnetIdElement.ValueKind is JsonValueKind.String)
        {
            string? vnetId = vnetIdElement.GetString();

            if (!string.IsNullOrWhiteSpace(vnetId))
            {
                properties["virtualNetwork.id"] = vnetId.Trim();
            }
        }
    }

    private static void AddAppServiceSubnetProperty(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("virtualNetworkSubnetId", out JsonElement subnetIdElement)
            || subnetIdElement.ValueKind is not JsonValueKind.String)
        {
            return;
        }

        string? subnetId = subnetIdElement.GetString();

        if (!string.IsNullOrWhiteSpace(subnetId))
        {
            properties["virtualNetworkSubnetId"] = subnetId.Trim();
        }

        if (propertiesElement.TryGetProperty("siteConfig", out JsonElement siteConfig)
            && siteConfig.ValueKind is JsonValueKind.Object
            && siteConfig.TryGetProperty("virtualNetworkSubnetId", out JsonElement nestedSubnetId)
            && nestedSubnetId.ValueKind is JsonValueKind.String)
        {
            string? nestedSubnet = nestedSubnetId.GetString();

            if (!string.IsNullOrWhiteSpace(nestedSubnet))
            {
                properties["siteConfig.virtualNetworkSubnetId"] = nestedSubnet.Trim();
            }
        }
    }

    private static void AddKindProperty(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("kind", out JsonElement kindElement)
            || kindElement.ValueKind is not JsonValueKind.String)
        {
            return;
        }

        string? kind = kindElement.GetString();

        if (!string.IsNullOrWhiteSpace(kind) && !properties.ContainsKey("kind"))
        {
            properties["kind"] = kind.Trim();
        }
    }

    private static void AddSiteWorkflowConnectionParameters(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("parameters", out JsonElement parametersElement)
            || parametersElement.ValueKind is not JsonValueKind.Object
            || !parametersElement.TryGetProperty("$connections", out JsonElement connectionsElement))
        {
            return;
        }

        JsonElement connectionsObject = connectionsElement;

        if (connectionsElement.TryGetProperty("value", out JsonElement valueElement)
            && valueElement.ValueKind is JsonValueKind.Object)
        {
            connectionsObject = valueElement;
        }

        if (connectionsObject.ValueKind is JsonValueKind.Object)
        {
            properties["parameters.$connections.value"] = connectionsObject.GetRawText();
        }
    }

    private static void AddManagedIdentityPrincipalProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (propertiesElement.TryGetProperty("principalId", out JsonElement principalIdElement)
            && principalIdElement.ValueKind is JsonValueKind.String)
        {
            string? principalId = principalIdElement.GetString();

            if (!string.IsNullOrWhiteSpace(principalId))
            {
                properties["principalId"] = principalId.Trim();
            }
        }

        if (propertiesElement.TryGetProperty("clientId", out JsonElement clientIdElement)
            && clientIdElement.ValueKind is JsonValueKind.String)
        {
            string? clientId = clientIdElement.GetString();

            if (!string.IsNullOrWhiteSpace(clientId))
            {
                properties["clientId"] = clientId.Trim();
            }
        }
    }

    private static void AddVirtualMachineScaleSetNetworkProfileProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("virtualMachineProfile", out JsonElement vmProfile)
            || vmProfile.ValueKind is not JsonValueKind.Object
            || !vmProfile.TryGetProperty("networkProfile", out JsonElement networkProfile)
            || networkProfile.ValueKind is not JsonValueKind.Object
            || !networkProfile.TryGetProperty("networkInterfaceConfigurations", out JsonElement configurations)
            || configurations.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        int index = 0;

        foreach (JsonElement configuration in configurations.EnumerateArray())
        {
            if (!configuration.TryGetProperty("properties", out JsonElement configurationProperties)
                || configurationProperties.ValueKind is not JsonValueKind.Object
                || !configurationProperties.TryGetProperty("ipConfigurations", out JsonElement ipConfigurations)
                || ipConfigurations.ValueKind is not JsonValueKind.Array)
            {
                continue;
            }

            foreach (JsonElement ipConfiguration in ipConfigurations.EnumerateArray())
            {
                string? subnetId = TryReadNestedString(ipConfiguration, "properties", "subnet", "id");

                if (!string.IsNullOrWhiteSpace(subnetId))
                {
                    // Index tracks ipConfigurations array position (parity with firewall and NIC expanders).
                    properties[$"ipConfiguration.subnet.id[{index}]"] = subnetId.Trim();
                }

                AddVmssLoadBalancerBackendPoolIds(ipConfiguration, properties, index);

                index++;
            }
        }
    }

    private static void AddVmssLoadBalancerBackendPoolIds(
        JsonElement ipConfiguration,
        Dictionary<string, object?> properties,
        int ipConfigurationIndex)
    {
        JsonElement propertiesElement = ipConfiguration;

        if (ipConfiguration.TryGetProperty("properties", out JsonElement nestedProperties)
            && nestedProperties.ValueKind is JsonValueKind.Object)
        {
            propertiesElement = nestedProperties;
        }

        if (!propertiesElement.TryGetProperty("loadBalancerBackendAddressPools", out JsonElement pools)
            || pools.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        int poolIndex = 0;

        foreach (JsonElement pool in pools.EnumerateArray())
        {
            string? poolId = TryReadNestedString(pool, "id");

            if (string.IsNullOrWhiteSpace(poolId))
            {
                poolId = TryReadNestedString(pool, "properties", "id");
            }

            if (!string.IsNullOrWhiteSpace(poolId))
            {
                properties[$"loadBalancerBackendAddressPool.id[{ipConfigurationIndex}:{poolIndex}]"] = poolId.Trim();
            }

            poolIndex++;
        }
    }

    private static void AddNatGatewayProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "subnets");
        AddNatGatewaySubnetIds(propertiesElement, properties);
        AddJsonArrayProperty(propertiesElement, properties, "publicIpAddresses");
        AddJsonArrayProperty(propertiesElement, properties, "publicIpPrefixes");
        AddNatGatewayPublicIpReferences(propertiesElement, properties, "publicIpAddresses");
        AddNatGatewayPublicIpReferences(propertiesElement, properties, "publicIpPrefixes");
    }

    private static void AddNatGatewayPublicIpReferences(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties,
        string propertyName)
    {
        if (!propertiesElement.TryGetProperty(propertyName, out JsonElement references)
            || references.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        int index = 0;

        foreach (JsonElement reference in references.EnumerateArray())
        {
            string? armId = TryReadArmReferenceId(reference);

            if (!string.IsNullOrWhiteSpace(armId))
            {
                properties[$"{propertyName}.id[{index}]"] = armId.Trim();
            }

            index++;
        }
    }

    private static string? TryReadArmReferenceId(JsonElement reference)
    {
        if (reference.ValueKind is JsonValueKind.String)
        {
            return reference.GetString();
        }

        if (reference.ValueKind is JsonValueKind.Object
            && reference.TryGetProperty("id", out JsonElement idElement)
            && idElement.ValueKind is JsonValueKind.String)
        {
            return idElement.GetString();
        }

        return null;
    }

    private static void AddNatGatewaySubnetIds(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("subnets", out JsonElement subnets)
            || subnets.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        int index = 0;

        foreach (JsonElement subnet in subnets.EnumerateArray())
        {
            string? subnetId = TryReadNestedString(subnet, "id");

            if (!string.IsNullOrWhiteSpace(subnetId))
            {
                properties[$"subnet.id[{index}]"] = subnetId.Trim();
            }

            index++;
        }
    }

    private static void AddAzureFirewallProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "ipConfigurations");
        AddJsonArrayProperty(propertiesElement, properties, "networkRuleCollections");
        AddJsonArrayProperty(propertiesElement, properties, "applicationRuleCollections");
        AddArmReferenceProperty(propertiesElement, properties, "firewallPolicy");
        AddFirewallIpConfigurationSubnetIds(propertiesElement, properties);
        AddFirewallManagementSubnetId(propertiesElement, properties);
    }

    private static void AddFirewallIpConfigurationSubnetIds(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("ipConfigurations", out JsonElement ipConfigurations)
            || ipConfigurations.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        int index = 0;

        foreach (JsonElement ipConfiguration in ipConfigurations.EnumerateArray())
        {
            string? subnetId = TryReadNestedString(ipConfiguration, "properties", "subnet", "id");

            if (!string.IsNullOrWhiteSpace(subnetId))
            {
                // The index is the ipConfigurations array position, so [0] stays the first configuration.
                properties[$"ipConfiguration.subnet.id[{index}]"] = subnetId.Trim();
            }

            string? publicIpId = TryReadNestedString(ipConfiguration, "properties", "publicIPAddress", "id");

            if (!string.IsNullOrWhiteSpace(publicIpId))
            {
                properties[$"ipConfiguration.publicIPAddress.id[{index}]"] = publicIpId.Trim();
            }

            index++;
        }
    }

    private static void AddFirewallManagementSubnetId(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        string? subnetId = TryReadNestedString(
            propertiesElement,
            "managementIpConfiguration",
            "properties",
            "subnet",
            "id");

        if (string.IsNullOrWhiteSpace(subnetId))
        {
            return;
        }

        properties["managementIpConfiguration.subnet.id"] = subnetId.Trim();
    }

    private static void AddFrontDoorProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "backendPools");
        AddJsonArrayProperty(propertiesElement, properties, "originGroups");
        AddJsonArrayProperty(propertiesElement, properties, "privateEndpointConnections");
        AddPublicNetworkAccessStringOrBool(propertiesElement, properties);
        AddJsonObjectProperty(propertiesElement, properties, "privateLinkService");
        AddJsonArrayProperty(propertiesElement, properties, "securityPolicies");
    }

    private static void AddContainerAppProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (propertiesElement.TryGetProperty("managedEnvironmentId", out JsonElement environmentIdElement)
            && environmentIdElement.ValueKind is JsonValueKind.String)
        {
            string? environmentId = environmentIdElement.GetString();

            if (!string.IsNullOrWhiteSpace(environmentId))
            {
                properties["managedEnvironmentId"] = environmentId.Trim();
            }
        }

        if (propertiesElement.TryGetProperty("configuration", out JsonElement configurationElement)
            && configurationElement.ValueKind is JsonValueKind.Object
            && configurationElement.TryGetProperty("ingress", out JsonElement ingressElement)
            && ingressElement.ValueKind is JsonValueKind.Object)
        {
            if (ingressElement.TryGetProperty("fqdn", out JsonElement fqdnElement)
                && fqdnElement.ValueKind is JsonValueKind.String)
            {
                string? fqdn = fqdnElement.GetString();

                if (!string.IsNullOrWhiteSpace(fqdn))
                {
                    properties["configuration.ingress.fqdn"] = fqdn.Trim().ToLowerInvariant();
                }
            }

            if (ingressElement.TryGetProperty("external", out JsonElement externalElement)
                && externalElement.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                properties["configuration.ingress.external"] = externalElement.GetBoolean();
            }
        }

        AddJsonObjectProperty(propertiesElement, properties, "configuration");
        AddContainerImageProperties(propertiesElement, properties);
    }

    private static void AddSqlServerNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "firewallRules");
        AddJsonArrayProperty(propertiesElement, properties, "virtualNetworkRules");

        if (propertiesElement.TryGetProperty("publicNetworkAccess", out JsonElement publicAccess)
            && publicAccess.ValueKind is JsonValueKind.String)
        {
            string? value = publicAccess.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["publicNetworkAccess"] = value.Trim();
            }
        }

        if (propertiesElement.TryGetProperty("restrictOutboundNetworkAccess", out JsonElement restrictOutbound)
            && restrictOutbound.ValueKind is JsonValueKind.String)
        {
            string? value = restrictOutbound.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["restrictOutboundNetworkAccess"] = value.Trim();
            }
        }

        if (propertiesElement.TryGetProperty("minimalTlsVersion", out JsonElement minimalTls)
            && minimalTls.ValueKind is JsonValueKind.String)
        {
            string? value = minimalTls.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["minimalTlsVersion"] = value.Trim();
            }
        }
    }

    private static void AddKeyVaultNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonObjectProperty(propertiesElement, properties, "networkAcls");

        if (propertiesElement.TryGetProperty("publicNetworkAccess", out JsonElement publicAccess)
            && publicAccess.ValueKind is JsonValueKind.String)
        {
            string? value = publicAccess.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["publicNetworkAccess"] = value.Trim();
            }
        }
    }

    private static void AddDataFactoryNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonObjectProperty(propertiesElement, properties, "managedVirtualNetwork");

        if (propertiesElement.TryGetProperty("publicNetworkAccess", out JsonElement publicAccess)
            && publicAccess.ValueKind is JsonValueKind.String)
        {
            string? value = publicAccess.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["publicNetworkAccess"] = value.Trim();
            }
        }
    }

    private static void AddSynapseNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "privateEndpointConnections");
        AddJsonObjectProperty(propertiesElement, properties, "managedVirtualNetwork");

        if (propertiesElement.TryGetProperty("publicNetworkAccess", out JsonElement publicAccess)
            && publicAccess.ValueKind is JsonValueKind.String)
        {
            string? value = publicAccess.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["publicNetworkAccess"] = value.Trim();
            }
        }
    }

    private static void AddCognitiveServicesNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "privateEndpointConnections");
        AddJsonObjectProperty(propertiesElement, properties, "networkAcls");
        AddDisableLocalAuthBooleanProperty(propertiesElement, properties);

        if (propertiesElement.TryGetProperty("publicNetworkAccess", out JsonElement publicAccess)
            && publicAccess.ValueKind is JsonValueKind.String)
        {
            string? value = publicAccess.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["publicNetworkAccess"] = value.Trim();
            }
        }
    }

    private static void AddApiManagementNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (propertiesElement.TryGetProperty("virtualNetworkType", out JsonElement vnetType)
            && vnetType.ValueKind is JsonValueKind.String)
        {
            string? value = vnetType.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["virtualNetworkType"] = value.Trim();
            }
        }

        if (propertiesElement.TryGetProperty("publicNetworkAccess", out JsonElement publicAccess)
            && publicAccess.ValueKind is JsonValueKind.String)
        {
            string? value = publicAccess.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["publicNetworkAccess"] = value.Trim();
            }
        }

        AddArmReferenceProperty(propertiesElement, properties, "publicIpAddressId");

        if (propertiesElement.TryGetProperty("virtualNetworkConfiguration", out JsonElement virtualNetworkConfiguration)
            && virtualNetworkConfiguration.ValueKind is JsonValueKind.Object)
        {
            AddArmReferenceProperty(virtualNetworkConfiguration, properties, "subnetResourceId");
        }

        AddJsonArrayProperty(propertiesElement, properties, "hostnameConfigurations");
    }

    private static void AddCosmosNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "ipRules");
        AddJsonArrayProperty(propertiesElement, properties, "virtualNetworkRules");
        AddPublicNetworkAccessStringOrBool(propertiesElement, properties);

        if (propertiesElement.TryGetProperty("isVirtualNetworkFilterEnabled", out JsonElement vnetFilter)
            && vnetFilter.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            properties["isVirtualNetworkFilterEnabled"] = vnetFilter.GetBoolean();
        }

        if (propertiesElement.TryGetProperty("disableLocalAuth", out JsonElement disableLocalAuth)
            && disableLocalAuth.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            properties["disableLocalAuth"] = disableLocalAuth.GetBoolean();
        }

        if (propertiesElement.TryGetProperty("networkAclBypass", out JsonElement networkAclBypass)
            && networkAclBypass.ValueKind is JsonValueKind.String)
        {
            string? value = networkAclBypass.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["networkAclBypass"] = value.Trim();
            }
        }
    }

    private static void AddRedisCacheNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "privateEndpointConnections");
        AddJsonArrayProperty(propertiesElement, properties, "firewallRules");
        AddPublicNetworkAccessStringOrBool(propertiesElement, properties);
        AddArmReferenceProperty(propertiesElement, properties, "subnetId");
    }

    private static void AddRedisFirewallRuleProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddArmReferenceProperty(propertiesElement, properties, "startIpAddress");
        AddArmReferenceProperty(propertiesElement, properties, "endIpAddress");
    }

    private static void AddSearchServiceNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonObjectProperty(propertiesElement, properties, "networkRuleSet");
        AddJsonObjectProperty(propertiesElement, properties, "encryptionWithCmk");
        AddJsonObjectProperty(propertiesElement, properties, "identity");
        AddJsonArrayProperty(propertiesElement, properties, "sharedPrivateLinkResourceIds");
        AddJsonArrayProperty(propertiesElement, properties, "privateEndpointConnections");
        AddDisableLocalAuthBooleanProperty(propertiesElement, properties);
        AddPublicNetworkAccessStringOrBool(propertiesElement, properties);
    }

    private static void AddDisableLocalAuthBooleanProperty(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (propertiesElement.TryGetProperty("disableLocalAuth", out JsonElement disableLocalAuth)
            && disableLocalAuth.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            properties["disableLocalAuth"] = disableLocalAuth.GetBoolean();
        }
    }

    private static void AddMachineLearningWorkspaceNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "privateEndpointConnections");
        AddJsonObjectProperty(propertiesElement, properties, "managedNetwork");
        AddPublicNetworkAccessStringOrBool(propertiesElement, properties);
    }

    private static void AddIotHubNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "ipFilterRules");
        AddPublicNetworkAccessStringOrBool(propertiesElement, properties);
    }

    private static void AddSignalRNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonObjectProperty(propertiesElement, properties, "networkACLs");
        AddPublicNetworkAccessStringOrBool(propertiesElement, properties);
    }

    private static void AddWebPubSubNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonObjectProperty(propertiesElement, properties, "networkACLs");
        AddPublicNetworkAccessStringOrBool(propertiesElement, properties);
    }

    private static void AddSqlManagedInstanceNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "privateEndpointConnections");
        AddArmReferenceProperty(propertiesElement, properties, "subnetId");

        if (propertiesElement.TryGetProperty("publicDataEndpointEnabled", out JsonElement publicDataEndpoint)
            && publicDataEndpoint.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            properties["publicDataEndpointEnabled"] = publicDataEndpoint.GetBoolean();
        }
    }

    private static void AddStorageAccountHnsProperty(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (propertiesElement.TryGetProperty("isHnsEnabled", out JsonElement isHnsEnabled)
            && isHnsEnabled.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            properties["isHnsEnabled"] = isHnsEnabled.GetBoolean();
        }
    }

    private static void AddRedisEnterpriseNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "privateEndpointConnections");
        AddPublicNetworkAccessStringOrBool(propertiesElement, properties);
    }

    private static void AddMachineLearningComputeProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddArmReferenceProperty(propertiesElement, properties, "subnetId");

        if (propertiesElement.TryGetProperty("properties", out JsonElement nestedProperties)
            && nestedProperties.ValueKind is JsonValueKind.Object)
        {
            AddArmReferenceProperty(nestedProperties, properties, "subnetId");
        }
    }

    private static void AddNetAppVolumeNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddArmReferenceProperty(propertiesElement, properties, "subnetId");
        AddJsonObjectProperty(propertiesElement, properties, "exportPolicy");
    }

    private static void AddCapacityPublicNetworkAccess(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddPublicNetworkAccessStringOrBool(propertiesElement, properties);
    }

    private static void AddFlexibleServerNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "privateEndpointConnections");
        AddJsonArrayProperty(propertiesElement, properties, "firewallRules");
        AddPublicNetworkAccessStringOrBool(propertiesElement, properties);
        AddArmReferenceProperty(propertiesElement, properties, "delegatedSubnetResourceId");
        AddArmReferenceProperty(propertiesElement, properties, "privateDnsZoneArmResourceId");

        if (propertiesElement.TryGetProperty("network", out JsonElement networkElement)
            && networkElement.ValueKind is JsonValueKind.Object)
        {
            AddArmReferenceProperty(networkElement, properties, "delegatedSubnetResourceId");
            AddArmReferenceProperty(networkElement, properties, "privateDnsZoneArmResourceId");
        }
    }

    private static void AddPublicNetworkAccessStringOrBool(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("publicNetworkAccess", out JsonElement publicAccess))
        {
            return;
        }

        if (publicAccess.ValueKind is JsonValueKind.String)
        {
            string? value = publicAccess.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["publicNetworkAccess"] = value.Trim();
            }

            return;
        }

        if (publicAccess.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            properties["publicNetworkAccess"] = publicAccess.GetBoolean() ? "Enabled" : "Disabled";
        }
    }

    private static void AddContainerImageProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("template", out JsonElement templateElement)
            || templateElement.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        int index = 0;
        AddContainerImageProperties(
            templateElement,
            "containers",
            ref index,
            properties);
        AddContainerImageProperties(
            templateElement,
            "initContainers",
            ref index,
            properties);
    }

    private static void AddContainerImageProperties(
        JsonElement templateElement,
        string propertyName,
        ref int index,
        Dictionary<string, object?> properties)
    {
        if (!templateElement.TryGetProperty(propertyName, out JsonElement containersElement)
            || containersElement.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        foreach (JsonElement containerElement in containersElement.EnumerateArray())
        {
            if (containerElement.ValueKind is JsonValueKind.Object
                && containerElement.TryGetProperty("image", out JsonElement imageElement)
                && imageElement.ValueKind is JsonValueKind.String)
            {
                string? image = imageElement.GetString();

                if (!string.IsNullOrWhiteSpace(image))
                {
                    properties[$"container.image[{index}]"] = image.Trim();
                }
            }

            index++;
        }
    }

    private static void AddWebAppContainerImageProperty(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("siteConfig", out JsonElement siteConfigElement)
            || siteConfigElement.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        string? image = TryReadDockerImage(siteConfigElement, "linuxFxVersion")
            ?? TryReadDockerImage(siteConfigElement, "windowsFxVersion");

        if (!string.IsNullOrWhiteSpace(image))
        {
            properties["container.image[0]"] = image;
        }
    }

    private static void AddWebAppRuntimeConfigurationEvidence(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        // ARM siteConfig describes the desired stack, not installed or executing binaries.
        // No patch verdict or runtime observation is inferred from this source.

        if (!propertiesElement.TryGetProperty("siteConfig", out JsonElement siteConfig)
            || siteConfig.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        foreach (string field in new[] { "linuxFxVersion", "windowsFxVersion", "javaVersion",
                     "javaContainer", "javaContainerVersion", "netFrameworkVersion",
                     "nodeVersion", "pythonVersion", "phpVersion", "powerShellVersion" })
        {
            if (!siteConfig.TryGetProperty(field, out JsonElement element)
                || element.ValueKind is not JsonValueKind.String)
            {
                continue;
            }

            string? value = element.GetString()?.Trim();

            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            // Docker image references are already captured separately; do not classify them
            // as runtime versions or collect arbitrary configuration/environment values.

            if ((field is "linuxFxVersion" or "windowsFxVersion")
                && value.StartsWith("DOCKER|", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            properties[$"runtime.configured.{field}"] = value;
        }
    }

    private static string? TryReadDockerImage(
        JsonElement siteConfigElement,
        string propertyName)
    {
        if (!siteConfigElement.TryGetProperty(propertyName, out JsonElement valueElement)
            || valueElement.ValueKind is not JsonValueKind.String)
        {
            return null;
        }

        string? value = valueElement.GetString();

        if (string.IsNullOrWhiteSpace(value)
            || !value.StartsWith("DOCKER|", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        string image = value["DOCKER|".Length..].Trim();
        return string.IsNullOrWhiteSpace(image) ? null : image;
    }

    private static void AddAppServiceNetworkAccessProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("siteConfig", out JsonElement siteConfig)
            || siteConfig.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        if (siteConfig.TryGetProperty("ipSecurityRestrictions", out JsonElement ipRestrictions)
            && ipRestrictions.ValueKind is JsonValueKind.Array)
        {
            properties["siteConfig.ipSecurityRestrictions"] = ipRestrictions.GetRawText();
            properties["ipSecurityRestrictions"] = ipRestrictions.GetRawText();
        }

        if (siteConfig.TryGetProperty("scmIpSecurityRestrictions", out JsonElement scmRestrictions)
            && scmRestrictions.ValueKind is JsonValueKind.Array)
        {
            properties["siteConfig.scmIpSecurityRestrictions"] = scmRestrictions.GetRawText();
            properties["scmIpSecurityRestrictions"] = scmRestrictions.GetRawText();
        }
    }

    private static void AddFlexibleServerFirewallRuleProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddArmReferenceProperty(propertiesElement, properties, "startIpAddress");
        AddArmReferenceProperty(propertiesElement, properties, "endIpAddress");
    }

    private static void AddExpressRoutePeeringProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (propertiesElement.TryGetProperty("peeringType", out JsonElement peeringType)
            && peeringType.ValueKind is JsonValueKind.String)
        {
            string? value = peeringType.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["peeringType"] = value.Trim();
            }
        }

        if (propertiesElement.TryGetProperty("peerASN", out JsonElement peerAsn)
            && peerAsn.ValueKind is JsonValueKind.Number)
        {
            properties["peerASN"] = peerAsn.GetInt64();
        }

        AddArmReferenceProperty(propertiesElement, properties, "routeFilter");
    }

    private static void AddDiskEncryptionSetProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("activeKey", out JsonElement activeKey)
            || activeKey.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        AddArmReferenceProperty(activeKey, properties, "sourceVault");

        if (activeKey.TryGetProperty("keyUrl", out JsonElement keyUrl)
            && keyUrl.ValueKind is JsonValueKind.String)
        {
            string? value = keyUrl.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["activeKey.keyUrl"] = value.Trim();
            }
        }
    }

    private static void AddTrafficManagerProfileProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "endpoints");
    }

    private static void AddTrafficManagerEndpointProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddArmReferenceProperty(propertiesElement, properties, "targetResourceId");

        if (propertiesElement.TryGetProperty("target", out JsonElement target)
            && target.ValueKind is JsonValueKind.String)
        {
            string? value = target.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["target"] = value.Trim();
            }
        }
    }

    private static void AddStorageEncryptionKeyVaultProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("encryption", out JsonElement encryption)
            || encryption.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        if (!encryption.TryGetProperty("keyVaultProperties", out JsonElement keyVaultProperties)
            || keyVaultProperties.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        if (keyVaultProperties.TryGetProperty("keyVaultUri", out JsonElement keyVaultUri)
            && keyVaultUri.ValueKind is JsonValueKind.String)
        {
            string? value = keyVaultUri.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["encryption.keyVaultProperties.keyVaultUri"] = value.Trim();
            }
        }

        if (keyVaultProperties.TryGetProperty("keyName", out JsonElement keyName)
            && keyName.ValueKind is JsonValueKind.String)
        {
            string? value = keyName.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["encryption.keyVaultProperties.keyName"] = value.Trim();
            }
        }
    }

    private static void AddSqlEncryptionProtectorProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (propertiesElement.TryGetProperty("serverKeyType", out JsonElement serverKeyType)
            && serverKeyType.ValueKind is JsonValueKind.String)
        {
            string? value = serverKeyType.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["serverKeyType"] = value.Trim();
            }
        }

        if (propertiesElement.TryGetProperty("uri", out JsonElement uriElement)
            && uriElement.ValueKind is JsonValueKind.String)
        {
            string? value = uriElement.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["uri"] = value.Trim();
            }
        }
    }

    private static void AddVirtualRouterProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "virtualRouterIps");
        AddGatewayIpConfigurationSubnetIds(propertiesElement, properties);
    }

    private static void AddVpnSiteProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "addressPrefixes");
        AddArmReferenceProperty(propertiesElement, properties, "virtualWan");
    }

    private static void AddSynapseManagedPrivateEndpointProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddArmReferenceProperty(propertiesElement, properties, "privateLinkResourceId");

        if (propertiesElement.TryGetProperty("groupId", out JsonElement groupId)
            && groupId.ValueKind is JsonValueKind.String)
        {
            string? value = groupId.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["groupId"] = value.Trim();
            }
        }
    }

    private static void AddContainerRegistryNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (propertiesElement.TryGetProperty("loginServer", out JsonElement loginServerElement)
            && loginServerElement.ValueKind is JsonValueKind.String)
        {
            string? loginServer = loginServerElement.GetString();

            if (!string.IsNullOrWhiteSpace(loginServer))
            {
                properties["loginServer"] = loginServer.Trim().ToLowerInvariant();
            }
        }

        AddJsonObjectProperty(propertiesElement, properties, "networkRuleSet");
        AddJsonArrayProperty(propertiesElement, properties, "privateEndpointConnections");
        AddPublicNetworkAccessStringOrBool(propertiesElement, properties);

        if (propertiesElement.TryGetProperty("networkRuleBypassOptions", out JsonElement bypassOptions)
            && bypassOptions.ValueKind is JsonValueKind.String)
        {
            string? value = bypassOptions.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["networkRuleBypassOptions"] = value.Trim();
            }
        }
    }

    private static void AddContainerGroupNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (propertiesElement.TryGetProperty("ipAddress", out JsonElement ipAddress)
            && ipAddress.ValueKind is JsonValueKind.Object)
        {
            properties["ipAddress"] = ipAddress.GetRawText();

            if (ipAddress.TryGetProperty("type", out JsonElement addressType)
                && addressType.ValueKind is JsonValueKind.String)
            {
                string? value = addressType.GetString();

                if (!string.IsNullOrWhiteSpace(value))
                {
                    properties["ipAddress.type"] = value.Trim();
                }
            }
        }

        AddJsonArrayProperty(propertiesElement, properties, "subnetIds");
    }

    private static void AddAppConfigurationNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "privateEndpointConnections");
        AddPublicNetworkAccessStringOrBool(propertiesElement, properties);

        if (propertiesElement.TryGetProperty("disableLocalAuth", out JsonElement disableLocalAuth)
            && disableLocalAuth.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            properties["disableLocalAuth"] = disableLocalAuth.GetBoolean();
        }
    }

    private static void AddKustoClusterNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddPublicNetworkAccessStringOrBool(propertiesElement, properties);

        if (propertiesElement.TryGetProperty("virtualNetworkConfiguration", out JsonElement virtualNetworkConfiguration)
            && virtualNetworkConfiguration.ValueKind is JsonValueKind.Object)
        {
            AddArmReferenceProperty(virtualNetworkConfiguration, properties, "subnetId");
        }
    }

    private static void AddBatchAccountNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddPublicNetworkAccessStringOrBool(propertiesElement, properties);
    }

    private static void AddBatchPoolNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (propertiesElement.TryGetProperty("networkConfiguration", out JsonElement networkConfiguration)
            && networkConfiguration.ValueKind is JsonValueKind.Object)
        {
            AddArmReferenceProperty(networkConfiguration, properties, "subnetId");
        }
    }

    private static void AddManagedDiskNetworkProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (propertiesElement.TryGetProperty("networkAccessPolicy", out JsonElement networkAccessPolicy)
            && networkAccessPolicy.ValueKind is JsonValueKind.String)
        {
            string? value = networkAccessPolicy.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["networkAccessPolicy"] = value.Trim();
            }
        }

        AddPublicNetworkAccessStringOrBool(propertiesElement, properties);
    }

    private static void AddPrivateLinkServiceProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "ipConfigurations");
        AddArmReferenceProperty(propertiesElement, properties, "loadBalancerFrontendIpConfigurations");
    }

    private static void AddDnsResolverEndpointProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddArmReferenceProperty(propertiesElement, properties, "subnet");

        if (propertiesElement.TryGetProperty("subnet", out JsonElement subnetElement)
            && subnetElement.ValueKind is JsonValueKind.Object)
        {
            AddArmReferenceProperty(subnetElement, properties, "id");
        }
    }

    private static void AddDnsForwardingRulesetProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "virtualNetworkLinks");
        AddJsonArrayProperty(propertiesElement, properties, "forwardingRules");
        AddJsonArrayProperty(propertiesElement, properties, "dnsResolverOutboundEndpoints");
    }

    private static void AddVirtualNetworkDdosProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (propertiesElement.TryGetProperty("enableDdosProtection", out JsonElement enableDdos)
            && enableDdos.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            properties["enableDdosProtection"] = enableDdos.GetBoolean();
        }

        AddArmReferenceProperty(propertiesElement, properties, "ddosProtectionPlan");
    }

    private static void AddLocalNetworkGatewayProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "addressPrefixes");

        if (!propertiesElement.TryGetProperty("addressPrefixes", out JsonElement addressPrefixes)
            || addressPrefixes.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        int index = 0;

        foreach (JsonElement prefix in addressPrefixes.EnumerateArray())
        {
            if (prefix.ValueKind is JsonValueKind.String)
            {
                string? value = prefix.GetString();

                if (!string.IsNullOrWhiteSpace(value))
                {
                    properties[$"addressPrefixes[{index}]"] = value.Trim();
                }
            }

            index++;
        }
    }

    private static void AddFlowLogProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddArmReferenceProperty(propertiesElement, properties, "storageId");
        AddArmReferenceProperty(propertiesElement, properties, "targetResourceId");
    }

    private static void AddDnsForwardingRuleChildProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (propertiesElement.TryGetProperty("domainName", out JsonElement domainName)
            && domainName.ValueKind is JsonValueKind.String)
        {
            string? value = domainName.GetString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                properties["domainName"] = value.Trim();
            }
        }

        AddJsonArrayProperty(propertiesElement, properties, "targetDnsServers");
    }

    private static void AddManagedEnvironmentProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (propertiesElement.TryGetProperty("vnetConfiguration", out JsonElement vnetConfiguration)
            && vnetConfiguration.ValueKind is JsonValueKind.Object)
        {
            properties["vnetConfiguration"] = vnetConfiguration.GetRawText();

            string? subnetId = TryReadNestedString(vnetConfiguration, "infrastructureSubnetId");

            if (!string.IsNullOrWhiteSpace(subnetId))
            {
                properties["vnetConfiguration.infrastructureSubnetId"] = subnetId.Trim();
            }

            if (vnetConfiguration.TryGetProperty("internal", out JsonElement internalFlag)
                && internalFlag.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                properties["vnetConfiguration.internal"] = internalFlag.GetBoolean();
            }

            string? dockerBridgeCidr = TryReadNestedString(vnetConfiguration, "dockerBridgeCidr");

            if (!string.IsNullOrWhiteSpace(dockerBridgeCidr))
            {
                properties["vnetConfiguration.dockerBridgeCidr"] = dockerBridgeCidr.Trim();
            }
        }

        // customerId joins to a workspace. sharedKey is a secret and is not copied.
        string? customerId = TryReadNestedString(
            propertiesElement,
            "appLogsConfiguration",
            "logAnalyticsConfiguration",
            "customerId");

        if (!string.IsNullOrWhiteSpace(customerId))
        {
            properties["appLogsConfiguration.logAnalyticsConfiguration.customerId"] = customerId.Trim();
        }

        string? workspaceResourceId = TryReadNestedString(
            propertiesElement,
            "appLogsConfiguration",
            "logAnalyticsConfiguration",
            "workspaceResourceId");

        if (string.IsNullOrWhiteSpace(workspaceResourceId))
        {
            workspaceResourceId = TryReadNestedString(
                propertiesElement,
                "appLogsConfiguration",
                "logAnalyticsConfiguration",
                "workspaceId");
        }

        if (!string.IsNullOrWhiteSpace(workspaceResourceId))
        {
            properties["appLogsConfiguration.logAnalyticsConfiguration.workspaceResourceId"] = workspaceResourceId.Trim();
        }
    }

    private static void AddWorkspaceCustomerId(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        string? customerId = TryReadNestedString(propertiesElement, "customerId");

        if (string.IsNullOrWhiteSpace(customerId))
        {
            return;
        }

        properties["customerId"] = customerId.Trim();
    }

    private static void AddVirtualNetworkSubnetPolicyFlatten(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("subnets", out JsonElement subnets)
            || subnets.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        foreach (JsonElement subnet in subnets.EnumerateArray())
        {
            string? subnetName = TryReadNestedString(subnet, "name");

            if (string.IsNullOrWhiteSpace(subnetName))
            {
                continue;
            }

            JsonElement subnetProperties = subnet;

            if (subnet.TryGetProperty("properties", out JsonElement nestedProperties)
                && nestedProperties.ValueKind is JsonValueKind.Object)
            {
                subnetProperties = nestedProperties;
            }

            if (subnetProperties.TryGetProperty("privateEndpointNetworkPolicies", out JsonElement pePolicies)
                && pePolicies.ValueKind is JsonValueKind.String)
            {
                string? policy = pePolicies.GetString();

                if (!string.IsNullOrWhiteSpace(policy))
                {
                    properties[$"subnet.{subnetName}.privateEndpointNetworkPolicies"] = policy.Trim();
                }
            }

            if (subnetProperties.TryGetProperty("defaultOutboundAccess", out JsonElement defaultOutboundAccess)
                && defaultOutboundAccess.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                properties[$"subnet.{subnetName}.defaultOutboundAccess"] = defaultOutboundAccess.GetBoolean();
            }

            if (subnetProperties.TryGetProperty("serviceEndpointPolicies", out JsonElement serviceEndpointPolicies)
                && serviceEndpointPolicies.ValueKind is JsonValueKind.Array)
            {
                properties[$"subnet.{subnetName}.serviceEndpointPolicies"] = serviceEndpointPolicies.GetRawText();
            }
        }
    }

    private static void AddManagedClusterProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        AddJsonArrayProperty(propertiesElement, properties, "agentPoolProfiles");
        AddJsonObjectProperty(propertiesElement, properties, "addonProfiles");

        string? nodeResourceGroup = TryReadNestedString(propertiesElement, "nodeResourceGroup");

        if (!string.IsNullOrWhiteSpace(nodeResourceGroup))
        {
            properties["nodeResourceGroup"] = nodeResourceGroup.Trim();
        }

        if (propertiesElement.TryGetProperty("networkProfile", out JsonElement networkProfile)
            && networkProfile.ValueKind is JsonValueKind.Object)
        {
            properties["networkProfile"] = networkProfile.GetRawText();
        }

        AddJsonObjectProperty(propertiesElement, properties, "apiServerAccessProfile");
        AddAksApiServerAccessProfileFields(propertiesElement, properties);
    }

    private static void AddAksApiServerAccessProfileFields(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("apiServerAccessProfile", out JsonElement profile)
            || profile.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        string? enablePrivateCluster = TryReadNestedString(profile, "enablePrivateCluster");

        if (!string.IsNullOrWhiteSpace(enablePrivateCluster))
        {
            properties["apiServerAccessProfile.enablePrivateCluster"] = enablePrivateCluster.Trim();
        }

        if (profile.TryGetProperty("authorizedIPRanges", out JsonElement authorizedIpRanges)
            && authorizedIpRanges.ValueKind is JsonValueKind.Array)
        {
            properties["apiServerAccessProfile.authorizedIPRanges"] = authorizedIpRanges.GetRawText();
        }
    }

    private static void AddDatabricksWorkspaceProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        string? managedResourceGroupId = TryReadNestedString(propertiesElement, "managedResourceGroupId");

        if (!string.IsNullOrWhiteSpace(managedResourceGroupId))
        {
            properties["managedResourceGroupId"] = managedResourceGroupId.Trim();
        }

        AddDatabricksAccessConnectorProperties(propertiesElement, properties);

        if (!propertiesElement.TryGetProperty("parameters", out JsonElement parametersElement)
            || parametersElement.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        string? virtualNetworkId = TryReadDatabricksParameterValue(parametersElement, "customVirtualNetworkId");
        string? privateSubnetName = TryReadDatabricksParameterValue(parametersElement, "customPrivateSubnetName");
        string? publicSubnetName = TryReadDatabricksParameterValue(parametersElement, "customPublicSubnetName");

        if (!string.IsNullOrWhiteSpace(virtualNetworkId))
        {
            properties["parameters.customVirtualNetworkId"] = virtualNetworkId.Trim();
        }

        if (!string.IsNullOrWhiteSpace(privateSubnetName))
        {
            properties["parameters.customPrivateSubnetName"] = privateSubnetName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(publicSubnetName))
        {
            properties["parameters.customPublicSubnetName"] = publicSubnetName.Trim();
        }

        string? customNsgId = TryReadDatabricksParameterValue(parametersElement, "customNsgId");
        string? customPrivateNsgId = TryReadDatabricksParameterValue(parametersElement, "customPrivateNsgId");
        string? customPublicNsgId = TryReadDatabricksParameterValue(parametersElement, "customPublicNsgId");

        if (!string.IsNullOrWhiteSpace(customNsgId))
        {
            properties["parameters.customNsgId"] = customNsgId.Trim();
        }

        if (!string.IsNullOrWhiteSpace(customPrivateNsgId))
        {
            properties["parameters.customPrivateNsgId"] = customPrivateNsgId.Trim();
        }

        if (!string.IsNullOrWhiteSpace(customPublicNsgId))
        {
            properties["parameters.customPublicNsgId"] = customPublicNsgId.Trim();
        }

        AddPublicNetworkAccessStringOrBool(propertiesElement, properties);
    }

    private static void AddDatabricksAccessConnectorProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("accessConnector", out JsonElement accessConnector)
            || accessConnector.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        string? connectorId = TryReadNestedString(accessConnector, "id");

        if (!string.IsNullOrWhiteSpace(connectorId))
        {
            properties[AzureInventoryDatabricksAccessConnector.IdPropertyKey] = connectorId.Trim();
        }

        string? identityType = TryReadNestedString(accessConnector, "identityType");

        if (!string.IsNullOrWhiteSpace(identityType))
        {
            properties[AzureInventoryDatabricksAccessConnector.IdentityTypePropertyKey] = identityType.Trim();
        }

        string? userAssignedIdentityId = TryReadNestedString(accessConnector, "userAssignedIdentityId");

        if (!string.IsNullOrWhiteSpace(userAssignedIdentityId))
        {
            properties[AzureInventoryDatabricksAccessConnector.UserAssignedIdentityIdPropertyKey] =
                userAssignedIdentityId.Trim();
        }
    }

    internal static void CaptureRootIdentity(JsonElement resource, Dictionary<string, object?> properties)
    {
        if (properties.ContainsKey(AzureInventoryDatabricksAccessConnector.IdentityPropertyKey))
        {
            return;
        }

        if (!resource.TryGetProperty("identity", out JsonElement identity)
            || identity.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        properties[AzureInventoryDatabricksAccessConnector.IdentityPropertyKey] = identity.GetRawText();
    }

    private static string? TryReadDatabricksParameterValue(JsonElement parametersElement, string parameterName)
    {
        if (!parametersElement.TryGetProperty(parameterName, out JsonElement parameterElement)
            || parameterElement.ValueKind is not JsonValueKind.Object)
        {
            return null;
        }

        return TryReadNestedString(parameterElement, "value");
    }

    private static void AddIdentityProperties(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (!propertiesElement.TryGetProperty("identity", out JsonElement identityElement)
            || identityElement.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        properties["identity"] = identityElement.GetRawText();
    }

    private static void AddPublicIpConfigurationProperty(
        JsonElement propertiesElement,
        Dictionary<string, object?> properties)
    {
        if (propertiesElement.TryGetProperty("ipConfiguration", out JsonElement ipConfigurationElement)
            && ipConfigurationElement.ValueKind is JsonValueKind.Object
            && ipConfigurationElement.TryGetProperty("id", out JsonElement ipConfigurationIdElement)
            && ipConfigurationIdElement.ValueKind is JsonValueKind.String)
        {
            string? ipConfigurationId = ipConfigurationIdElement.GetString();

            if (!string.IsNullOrWhiteSpace(ipConfigurationId))
            {
                properties["ipConfiguration.id"] = ipConfigurationId.Trim();
            }
        }
    }

    private static bool IsSingleDatabaseServerType(string resourceType)
    {
        if (resourceType.Contains("flexibleServers", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return resourceType.Equals("Microsoft.DBforMySQL/servers", StringComparison.OrdinalIgnoreCase)
            || resourceType.Equals("Microsoft.DBforPostgreSQL/servers", StringComparison.OrdinalIgnoreCase)
            || resourceType.Equals("Microsoft.DBforMariaDB/servers", StringComparison.OrdinalIgnoreCase);
    }

    private static string? TryReadNestedString(JsonElement current, params string[] nestedPropertyNames)
    {
        for (int index = 0; index < nestedPropertyNames.Length; index++)
        {
            string propertyName = nestedPropertyNames[index];

            if (!current.TryGetProperty(propertyName, out JsonElement next))
            {
                return null;
            }

            if (index == nestedPropertyNames.Length - 1)
            {
                return next.ValueKind is JsonValueKind.String ? next.GetString() : null;
            }

            if (next.ValueKind is not JsonValueKind.Object)
            {
                return null;
            }

            current = next;
        }

        return null;
    }

    private static void WriteIndexedTopLevelArmIds(
        JsonElement elements,
        Dictionary<string, object?> properties,
        string indexedKeyPrefix,
        string? pipeDelimitedPropertyKey)
    {
        if (elements.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        int index = 0;

        foreach (JsonElement element in elements.EnumerateArray())
        {
            if (element.TryGetProperty("id", out JsonElement idElement)
                && idElement.ValueKind is JsonValueKind.String)
            {
                string? armId = idElement.GetString();

                if (!string.IsNullOrWhiteSpace(armId))
                {
                    properties[$"{indexedKeyPrefix}[{index}]"] = armId.Trim();
                }
            }

            index++;
        }

        if (pipeDelimitedPropertyKey is null)
        {
            return;
        }

        if (!properties.Keys.Any(key => key.StartsWith($"{indexedKeyPrefix}[", StringComparison.Ordinal)))
        {
            return;
        }

        properties[pipeDelimitedPropertyKey] = string.Join(
            '|',
            properties.Where(pair => pair.Key.StartsWith($"{indexedKeyPrefix}[", StringComparison.Ordinal))
                .OrderBy(pair => GetIndexedPropertyKeyOrder(pair.Key, indexedKeyPrefix))
                .Select(pair => pair.Value?.ToString())
                .Where(value => !string.IsNullOrWhiteSpace(value))!);
    }

    private static int GetIndexedPropertyKeyOrder(string propertyKey, string indexedKeyPrefix)
    {
        string indexPrefix = $"{indexedKeyPrefix}[";

        if (!propertyKey.StartsWith(indexPrefix, StringComparison.Ordinal)
            || propertyKey.Length <= indexPrefix.Length
            || propertyKey[^1] != ']')
        {
            return int.MaxValue;
        }

        ReadOnlySpan<char> indexSpan = propertyKey.AsSpan(
            indexPrefix.Length,
            propertyKey.Length - indexPrefix.Length - 1);

        if (int.TryParse(indexSpan, NumberStyles.None, CultureInfo.InvariantCulture, out int index))
        {
            return index;
        }

        return int.MaxValue;
    }
}
