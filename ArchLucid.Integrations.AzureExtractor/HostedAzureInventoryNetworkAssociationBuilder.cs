using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

using Azure.Core;

using AzureInventoryAppSettingHostRedactor = ArchLucid.Core.AzureExtractor.AzureInventoryAppSettingHostRedactor;

namespace ArchLucid.Integrations.AzureExtractor;

/// <summary>
///     Derives <c>network-associations.json</c> rows from normalized hosted inventory resources (IE-RF-04–06).
/// </summary>
internal static partial class HostedAzureInventoryNetworkAssociationBuilder
{
    public static IReadOnlyList<HostedAzureArmNetworkAssociationRecord> Build(
        IReadOnlyList<HostedAzureArmResourceRecord> resources)
    {
        ArgumentNullException.ThrowIfNull(resources);

        List<HostedAzureArmNetworkAssociationRecord> rows = [];
        HashSet<string> keys = new(StringComparer.OrdinalIgnoreCase);

        foreach (HostedAzureArmResourceRecord resource in resources)
        {
            AddVirtualMachineAssociations(resource, rows, keys);
            AddNicAssociations(resource, rows, keys);
            AddPublicIpAssociation(resource, rows, keys);
            AddPublicIpPrefixAssociation(resource, rows, keys);
            AddPrivateEndpointAssociations(resource, rows, keys);
            AddVirtualNetworkAssociations(resource, rows, keys);
            AddVirtualNetworkPeeringChildAssociations(resource, rows, keys);
            AddApplicationGatewayAssociations(resource, rows, keys);
            AddLoadBalancerAssociations(resource, rows, keys);
            AddPrivateDnsLinkAssociations(resource, rows, keys);
            AddPrivateDnsZoneNestedVirtualNetworkLinkAssociations(resource, rows, keys);
            AddAppServiceAssociations(resource, rows, keys);
            AddFlexibleDatabaseAssociations(resource, rows, keys);
            AddSqlManagedInstanceAssociations(resource, rows, keys);
            AddRedisCacheAssociations(resource, rows, keys);
            AddApiManagementAssociations(resource, rows, keys);
            AddMachineLearningComputeAssociations(resource, rows, keys);
            AddNetAppVolumeAssociations(resource, rows, keys);
            AddNatGatewayAssociations(resource, rows, keys);
            AddFirewallAssociations(resource, rows, keys);
            AddBastionAssociations(resource, rows, keys);
            AddVmssAssociations(resource, rows, keys);
            AddFrontDoorAssociations(resource, rows, keys);
            AddContainerAppAssociations(resource, rows, keys);
            AddManagedEnvironmentAssociations(resource, rows, keys);
            AddManagedClusterAssociations(resource, rows, keys);
            AddDatabricksWorkspaceAssociations(resource, rows, keys);
            AddNetworkSecurityPerimeterResourceAssociation(resource, rows, keys);
            AddMonitorPrivateLinkScopeScopedResourceAssociation(resource, rows, keys);
            AddMonitorPrivateLinkScopePrivateEndpointConnections(resource, rows, keys);
            AddPeDnsZoneGroupAssociations(resource, rows, keys);
            AddContainerGroupAssociations(resource, rows, keys);
            AddKustoClusterAssociations(resource, rows, keys);
            AddBatchPoolAssociations(resource, rows, keys);
            AddPrivateLinkServiceAssociations(resource, rows, keys);
            AddDnsResolverEndpointAssociations(resource, rows, keys);
            AddDnsForwardingRulesetAssociations(resource, rows, keys);
            AddNetworkConnectionAssociations(resource, rows, keys);
            AddVirtualHubVirtualNetworkConnectionAssociations(resource, rows, keys);
            AddVirtualHubGatewayAssociations(resource, rows, keys);
            AddExpressRouteGatewayConnectionAssociations(resource, rows, keys);
            AddSqlServerVirtualNetworkRuleAssociations(resource, rows, keys);
            AddFlowLogAssociations(resource, rows, keys);
            AddDnsForwardingRuleAssociations(resource, rows, keys);
            AddVirtualNetworkGatewaySubnetAssociations(resource, rows, keys);
            AddRouteTableRouteAssociations(resource, rows, keys);
            AddNsgRuleApplicationSecurityGroupAssociations(resource, rows, keys);
            AddDiskEncryptionSetKeyVaultAssociations(resource, rows, keys);
            AddTrafficManagerEndpointAssociations(resource, rows, keys);
            AddExpressRoutePeeringRouteFilterAssociations(resource, rows, keys);
            AddVirtualRouterSubnetAssociations(resource, rows, keys);
            AddVpnConnectionToVpnSiteAssociations(resource, rows, keys);
            AddStorageAccountKeyVaultAssociations(resource, rows, keys);
            AddSqlEncryptionProtectorKeyVaultAssociations(resource, rows, keys);
            AddEventGridSystemTopicSourceAssociations(resource, rows, keys);
            AddSynapseManagedPrivateEndpointAssociations(resource, rows, keys);
            AddVirtualHubRouteTableAssociations(resource, rows, keys);
            AddApplicationGatewayKeyVaultAssociations(resource, rows, keys);
            AddApplicationGatewayFirewallPolicyAssociations(resource, rows, keys);
            AddDiskAndSnapshotAssociations(resource, rows, keys);
            AddStorageAccountVirtualNetworkRuleAssociations(resource, rows, keys);
            AddKeyVaultResourceVirtualNetworkRuleAssociations(resource, rows, keys);
            AddCosmosVirtualNetworkRuleAssociations(resource, rows, keys);
            AddCognitiveServicesVirtualNetworkRuleAssociations(resource, rows, keys);
            AddMessagingNamespaceVirtualNetworkRuleAssociations(resource, rows, keys);
            AddContainerRegistryKeyVaultAssociations(resource, rows, keys);
            AddAppConfigurationKeyVaultAssociations(resource, rows, keys);
            AddCognitiveServicesKeyVaultAssociations(resource, rows, keys);
            AddCosmosAccountKeyVaultAssociations(resource, rows, keys);
            AddSynapseWorkspaceStorageAssociations(resource, rows, keys);
            AddMachineLearningWorkspaceLinkedResourceAssociations(resource, rows, keys);
            AddVirtualNetworkGatewayPublicIpAssociations(resource, rows, keys);
            AddFirewallVirtualHubAssociations(resource, rows, keys);
            AddHubConnectionRouteTableAssociations(resource, rows, keys);
            AddSqlFailoverGroupPartnerAssociations(resource, rows, keys);
            AddServiceBusDisasterRecoveryPartnerAssociations(resource, rows, keys);
            AddSearchSharedPrivateLinkAssociations(resource, rows, keys);
            AddVirtualWanHubAssociations(resource, rows, keys);
            AddVpnSiteVirtualWanAssociations(resource, rows, keys);
            AddAppServiceEnvironmentAssociations(resource, rows, keys);
            AddVmssLoadBalancerBackendPoolAssociations(resource, rows, keys);
            AddFrontDoorSecretKeyVaultAssociations(resource, rows, keys);
            AddEventHubNamespaceClusterAssociations(resource, rows, keys);
            AddFlexibleServerSourceAndKeyVaultAssociations(resource, rows, keys);
            AddIotHubEndpointAssociations(resource, rows, keys);
            AddManagedClusterLogAnalyticsAssociations(resource, rows, keys);
            AddAppServiceCertificateKeyVaultAssociations(resource, rows, keys);
            AddContainerAppKeyVaultAssociations(resource, rows, keys);
            AddBatchAccountStorageAssociations(resource, rows, keys);
            AddApiManagementAdditionalLocationAssociations(resource, rows, keys);
            AddNicBackendAttachmentAssociations(resource, rows, keys);
            AddDiskDiskAccessAssociations(resource, rows, keys);
            AddRestorePointCollectionAssociations(resource, rows, keys);
            AddHostingPlanAppServiceEnvironmentAssociations(resource, rows, keys);
            AddDnsResolverVirtualNetworkAssociations(resource, rows, keys);
            AddDnsForwardingRulesetOutboundEndpointAssociations(resource, rows, keys);
            AddRoutingIntentNextHopAssociations(resource, rows, keys);
            AddEventHubDisasterRecoveryPartnerAssociations(resource, rows, keys);
            AddManagedClusterApplicationGatewayAssociations(resource, rows, keys);
            AddResourceUserAssignedIdentityAssociations(resource, rows, keys);
            AddSqlReplicationLinkPartnerAssociations(resource, rows, keys);
            AddRedisLinkedServerAssociations(resource, rows, keys);
            AddApplicationInsightsWorkspaceAssociations(resource, rows, keys);
            AddDataCollectionRuleDestinationAssociations(resource, rows, keys);
            AddDatabricksAccessConnectorStorageAssociations(resource, rows, keys);
            AddAssociationTailBatch26(resource, rows, keys);
            AddAssociationTailBatch27(resource, rows, keys);
            AddAssociationTailBatch28(resource, rows, keys);
            AddAssociationTailBatch29(resource, rows, keys);
        }

        AddFirewallRoutedSubnetAssociations(resources, rows, keys);
        AddContainerAppEnvironmentLogAnalyticsAssociations(resources, rows, keys);
        AddManagedClusterToLoadBalancerAssociations(resources, rows, keys);
        AddFrontDoorSecurityPolicyAssociations(resources, rows, keys);
        AddFirewallPolicyRuleCollectionAssociations(resources, rows, keys);
        AddApplicationGatewayApiManagementBackendAssociations(resources, rows, keys);
        AddMonitorPrivateLinkScopeEmbeddedScopedResourceAssociations(resources, rows, keys);

        return rows;
    }

    public static IReadOnlyList<HostedAzureArmNetworkAssociationRecord> BuildDiagnosticSettingAssociations(
        IReadOnlyList<HostedAzureArmDiagnosticSettingRecord> diagnosticSettings)
    {
        ArgumentNullException.ThrowIfNull(diagnosticSettings);

        List<HostedAzureArmNetworkAssociationRecord> rows = [];
        HashSet<string> keys = new(StringComparer.OrdinalIgnoreCase);

        foreach (HostedAzureArmDiagnosticSettingRecord setting in diagnosticSettings)
        {
            string fromResourceId = setting.TargetResourceId.Trim();
            string? ruleName = string.IsNullOrWhiteSpace(setting.Name) ? null : setting.Name.Trim();

            if (!string.IsNullOrWhiteSpace(setting.StorageAccountId))
            {
                AddRow(
                    rows,
                    keys,
                    fromResourceId,
                    setting.StorageAccountId.Trim(),
                    AzureInventoryRelationshipAssociationTypes.DiagnosticSettingToStorage,
                    ruleName);
            }

            if (!string.IsNullOrWhiteSpace(setting.WorkspaceId))
            {
                AddRow(
                    rows,
                    keys,
                    fromResourceId,
                    setting.WorkspaceId.Trim(),
                    AzureInventoryRelationshipAssociationTypes.DiagnosticSettingToWorkspace,
                    ruleName);
            }

            if (!string.IsNullOrWhiteSpace(setting.EventHubAuthorizationRuleId))
            {
                AddRow(
                    rows,
                    keys,
                    fromResourceId,
                    setting.EventHubAuthorizationRuleId.Trim(),
                    AzureInventoryRelationshipAssociationTypes.DiagnosticSettingToEventHub,
                    ruleName);
            }
        }

        return rows;
    }

    private static void AddVirtualMachineAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("virtualMachines", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string nicId in ReadDelimitedIds(resource.Properties, "networkProfile.networkInterfaces"))
        {
            AddRow(rows, keys, resource.ResourceId, nicId, AzureInventoryRelationshipAssociationTypes.VmToNic);
        }

        string? osDiskId = TryReadProperty(resource.Properties, "storageProfile.osDisk.managedDisk.id");

        if (!string.IsNullOrWhiteSpace(osDiskId))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                osDiskId,
                AzureInventoryRelationshipAssociationTypes.VmToManagedDisk);
        }

        string? dataDisksJson = TryReadProperty(resource.Properties, "dataDisks");

        if (!string.IsNullOrWhiteSpace(dataDisksJson))
        {
            AddVirtualMachineDataDiskAssociations(resource.ResourceId, dataDisksJson, rows, keys);
        }

        string? availabilitySetId = TryReadProperty(resource.Properties, "availabilitySet.id", "availabilitySet");

        if (!string.IsNullOrWhiteSpace(availabilitySetId))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                availabilitySetId,
                AzureInventoryRelationshipAssociationTypes.VmToAvailabilitySet);
        }

        string? proximityPlacementGroupId = TryReadProperty(
            resource.Properties,
            "proximityPlacementGroup.id",
            "proximityPlacementGroup");

        if (!string.IsNullOrWhiteSpace(proximityPlacementGroupId))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                proximityPlacementGroupId,
                AzureInventoryRelationshipAssociationTypes.VmToProximityPlacementGroup);
        }

        string? bootDiagnosticsStorageUri = TryReadProperty(
            resource.Properties,
            "diagnosticsProfile.bootDiagnostics.storageUri");

        string? storageAccountId = TryInferStorageAccountArmIdFromUri(resource.ResourceId, bootDiagnosticsStorageUri);

        if (!string.IsNullOrWhiteSpace(storageAccountId))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                storageAccountId,
                AzureInventoryRelationshipAssociationTypes.VmToBootDiagnosticsStorage);
        }
    }

    private static void AddNicAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("networkInterfaces", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string subnetId in ReadDelimitedIds(resource.Properties, "ipConfiguration.subnet.id"))
        {
            AddRow(rows, keys, resource.ResourceId, subnetId, AzureInventoryRelationshipAssociationTypes.NicToSubnet);
        }

        foreach (string publicIpId in ReadDelimitedIds(resource.Properties, "ipConfiguration.publicIPAddress.id"))
        {
            AddRow(
                rows,
                keys,
                publicIpId,
                resource.ResourceId,
                AzureInventoryRelationshipAssociationTypes.PublicIpToNic);
        }

        string? nsgId = TryReadProperty(resource.Properties, "networkSecurityGroup.id");

        if (!string.IsNullOrWhiteSpace(nsgId))
        {
            AddRow(rows, keys, resource.ResourceId, nsgId, AzureInventoryRelationshipAssociationTypes.NicToNsg);
        }

        IReadOnlyDictionary<string, string> stringProperties = ToStringProperties(resource.Properties);

        foreach (string asgId in AzureInventoryNicApplicationSecurityGroupReader.ReadArmIds(stringProperties))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                asgId,
                AzureInventoryRelationshipAssociationTypes.NicToApplicationSecurityGroup);
        }
    }

    private static void AddPublicIpAssociation(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("publicIPAddresses", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? ipConfigurationId = TryReadProperty(resource.Properties, "ipConfiguration.id", "ipConfigurationId");

        if (string.IsNullOrWhiteSpace(ipConfigurationId))
        {
            return;
        }

        string? associatedResourceId = TryResolveAssociatedResourceFromIpConfiguration(ipConfigurationId);

        if (string.IsNullOrWhiteSpace(associatedResourceId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            associatedResourceId,
            AzureInventoryRelationshipAssociationTypes.PublicIpToNic);
    }

    private static void AddPrivateEndpointAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("privateEndpoints", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string targetResourceId in ReadDelimitedIds(resource.Properties, "privateLinkServiceId"))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                targetResourceId,
                AzureInventoryRelationshipAssociationTypes.PrivateEndpointTarget);
        }

        string? subnetId = TryReadProperty(resource.Properties, "subnet.id");

        if (!string.IsNullOrWhiteSpace(subnetId))
        {
            AddRow(rows, keys, resource.ResourceId, subnetId, AzureInventoryRelationshipAssociationTypes.PeToSubnet);
        }

        foreach (string nicId in ReadDelimitedIds(resource.Properties, "networkInterfaces"))
        {
            AddRow(rows, keys, resource.ResourceId, nicId, AzureInventoryRelationshipAssociationTypes.PeToNic);
        }
    }

    private static void AddVirtualNetworkAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!AzureInventoryVnetPeeringParser.IsVirtualNetworkResourceType(resource.ResourceType)
            || resource.ResourceType.Contains("virtualNetworkLinks", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AddVirtualNetworkSubnetAssociations(resource, rows, keys);
        AddVirtualNetworkNestedPeeringAssociations(resource, rows, keys);
        AddVirtualNetworkDdosProtectionAssociations(resource, rows, keys);
    }

    private static void AddVirtualNetworkSubnetAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        string? subnetsJson = TryReadProperty(resource.Properties, "subnets");

        if (string.IsNullOrWhiteSpace(subnetsJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(subnetsJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement subnet in document.RootElement.EnumerateArray())
            {
                string? subnetId = TryReadSubnetId(subnet);

                if (string.IsNullOrWhiteSpace(subnetId))
                {
                    continue;
                }

                string? nsgId = TryReadSubnetNestedId(subnet, "networkSecurityGroup", "id");

                if (!string.IsNullOrWhiteSpace(nsgId))
                {
                    AddRow(rows, keys, subnetId, nsgId, AzureInventoryRelationshipAssociationTypes.SubnetToNsg);
                }

                string? routeTableId = TryReadSubnetNestedId(subnet, "routeTable", "id");

                if (!string.IsNullOrWhiteSpace(routeTableId))
                {
                    AddRow(
                        rows,
                        keys,
                        subnetId,
                        routeTableId,
                        AzureInventoryRelationshipAssociationTypes.SubnetToRouteTable);
                }

                AddSubnetServiceEndpointPolicyAssociations(subnet, subnetId, rows, keys);
                AddSubnetNatGatewayAssociation(subnet, subnetId, rows, keys);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddSubnetNatGatewayAssociation(
        JsonElement subnet,
        string subnetId,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        string? natGatewayId = TryReadSubnetNestedId(subnet, "natGateway", "id");

        if (string.IsNullOrWhiteSpace(natGatewayId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            subnetId,
            natGatewayId,
            AzureInventoryRelationshipAssociationTypes.SubnetToNatGateway);
    }

    private static void AddSubnetServiceEndpointPolicyAssociations(
        JsonElement subnet,
        string subnetId,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        JsonElement subnetProperties = subnet;

        if (subnet.TryGetProperty("properties", out JsonElement nestedProperties)
            && nestedProperties.ValueKind is JsonValueKind.Object)
        {
            subnetProperties = nestedProperties;
        }

        if (!subnetProperties.TryGetProperty("serviceEndpointPolicies", out JsonElement policies)
            || policies.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        foreach (JsonElement policy in policies.EnumerateArray())
        {
            string? policyId = TryReadNestedArmId(policy, "id");

            if (string.IsNullOrWhiteSpace(policyId))
            {
                policyId = TryReadNestedArmId(policy, "properties", "id");
            }

            if (string.IsNullOrWhiteSpace(policyId))
            {
                continue;
            }

            AddRow(
                rows,
                keys,
                subnetId,
                policyId,
                AzureInventoryRelationshipAssociationTypes.SubnetToServiceEndpointPolicy);
        }
    }

    private static void AddVirtualNetworkNestedPeeringAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        string? peeringsJson = TryReadProperty(
            resource.Properties,
            AzureInventoryVnetPeeringParser.PeeringsPropertyKey);

        foreach (string remoteVnetId in AzureInventoryVnetPeeringParser.EnumerateRemoteVnetIds(peeringsJson))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                remoteVnetId,
                AzureInventoryRelationshipAssociationTypes.VnetPeering);
        }
    }

    private static void AddVirtualNetworkPeeringChildAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!AzureInventoryVnetPeeringParser.IsPeeringResourceType(resource.ResourceType)
            && !AzureInventoryVnetPeeringParser.IsPeeringResourceId(resource.ResourceId))
        {
            return;
        }

        string? localVnetId = AzureInventoryVnetPeeringParser.TryGetParentVirtualNetworkArmId(resource.ResourceId);

        if (string.IsNullOrWhiteSpace(localVnetId))
        {
            return;
        }

        Dictionary<string, string?> propertyValues = new(StringComparer.OrdinalIgnoreCase);

        if (resource.Properties is not null)
        {
            foreach (KeyValuePair<string, object?> property in resource.Properties)
            {
                propertyValues[property.Key] = property.Value?.ToString();
            }
        }

        string? remoteVnetId = AzureInventoryVnetPeeringParser.TryReadRemoteVnetIdFromProperties(propertyValues);

        if (string.IsNullOrWhiteSpace(remoteVnetId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            localVnetId,
            remoteVnetId,
            AzureInventoryRelationshipAssociationTypes.VnetPeering);
    }

    private static void AddApplicationGatewayFirewallPolicyAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("applicationGateways", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? policyId = TryReadProperty(resource.Properties, "firewallPolicy.id", "firewallPolicy");

        if (string.IsNullOrWhiteSpace(policyId))
        {
            policyId = TryReadWebApplicationFirewallPolicyId(resource.Properties);
        }

        if (string.IsNullOrWhiteSpace(policyId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            policyId,
            AzureInventoryRelationshipAssociationTypes.ApplicationGatewayToFirewallPolicy);
    }

    private static string? TryReadWebApplicationFirewallPolicyId(IReadOnlyDictionary<string, object?>? properties)
    {
        string? configurationJson = TryReadProperty(properties, "webApplicationFirewallConfiguration");

        if (string.IsNullOrWhiteSpace(configurationJson))
        {
            return null;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(configurationJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Object)
            {
                return null;
            }

            if (document.RootElement.TryGetProperty("policy", out JsonElement policyElement)
                && policyElement.TryGetProperty("id", out JsonElement policyId)
                && policyId.ValueKind is JsonValueKind.String)
            {
                return policyId.GetString();
            }
        }
        catch (JsonException)
        {
        }

        return null;
    }

    private static void AddFrontDoorSecurityPolicyAssociations(
        IReadOnlyList<HostedAzureArmResourceRecord> resources,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        foreach (HostedAzureArmResourceRecord resource in resources)
        {
            if (!resource.ResourceType.Contains("frontDoors", StringComparison.OrdinalIgnoreCase)
                && !resource.ResourceType.Contains("Microsoft.Cdn/profiles", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string? securityPoliciesJson = TryReadProperty(resource.Properties, "securityPolicies");

            if (string.IsNullOrWhiteSpace(securityPoliciesJson))
            {
                continue;
            }

            try
            {
                using JsonDocument document = JsonDocument.Parse(securityPoliciesJson);

                if (document.RootElement.ValueKind is not JsonValueKind.Array)
                {
                    continue;
                }

                foreach (JsonElement securityPolicy in document.RootElement.EnumerateArray())
                {
                    string? policyId = TryReadNestedArmId(
                        securityPolicy,
                        "properties",
                        "parameters",
                        "wafPolicy",
                        "id");

                    if (string.IsNullOrWhiteSpace(policyId))
                    {
                        policyId = TryReadNestedArmId(securityPolicy, "properties", "wafPolicy", "id");
                    }

                    if (string.IsNullOrWhiteSpace(policyId))
                    {
                        continue;
                    }

                    AddRow(
                        rows,
                        keys,
                        resource.ResourceId,
                        policyId,
                        AzureInventoryRelationshipAssociationTypes.FrontDoorToWebApplicationFirewallPolicy);
                }
            }
            catch (JsonException)
            {
            }
        }
    }

    private static void AddFirewallPolicyRuleCollectionAssociations(
        IReadOnlyList<HostedAzureArmResourceRecord> resources,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        foreach (HostedAzureArmResourceRecord resource in resources)
        {
            if (!resource.ResourceType.Contains("firewallPolicies", StringComparison.OrdinalIgnoreCase)
                || !resource.ResourceType.Contains("/ruleCollectionGroups", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string? policyId = resource.ResourceId;
            int groupIndex = policyId.IndexOf("/ruleCollectionGroups/", StringComparison.OrdinalIgnoreCase);

            if (groupIndex > 0)
            {
                policyId = policyId[..groupIndex];
            }

            string? ruleCollectionsJson = TryReadProperty(resource.Properties, "ruleCollections");

            if (string.IsNullOrWhiteSpace(ruleCollectionsJson))
            {
                continue;
            }

            try
            {
                using JsonDocument document = JsonDocument.Parse(ruleCollectionsJson);

                if (document.RootElement.ValueKind is not JsonValueKind.Array)
                {
                    continue;
                }

                foreach (JsonElement ruleCollection in document.RootElement.EnumerateArray())
                {
                    if (!ruleCollection.TryGetProperty("rules", out JsonElement rules)
                        || rules.ValueKind is not JsonValueKind.Array)
                    {
                        continue;
                    }

                    foreach (JsonElement rule in rules.EnumerateArray())
                    {
                        AddFirewallPolicyDestinationRows(policyId, rule, rows, keys);
                    }
                }
            }
            catch (JsonException)
            {
            }
        }
    }

    private static void AddFirewallPolicyDestinationRows(
        string policyId,
        JsonElement rule,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!rule.TryGetProperty("ruleType", out JsonElement ruleTypeElement)
            || ruleTypeElement.ValueKind is not JsonValueKind.String)
        {
            return;
        }

        string ruleType = ruleTypeElement.GetString() ?? string.Empty;

        if (ruleType.Equals("ApplicationRule", StringComparison.OrdinalIgnoreCase)
            && rule.TryGetProperty("targetFqdns", out JsonElement targetFqdns)
            && targetFqdns.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement targetFqdn in targetFqdns.EnumerateArray())
            {
                if (targetFqdn.ValueKind is JsonValueKind.String)
                {
                    string? fqdn = targetFqdn.GetString();

                    if (!string.IsNullOrWhiteSpace(fqdn))
                    {
                        AddRow(
                            rows,
                            keys,
                            policyId,
                            fqdn.Trim(),
                            AzureInventoryRelationshipAssociationTypes.FirewallPolicyToDestination);
                    }
                }
            }
        }

        if (ruleType.Equals("NetworkRule", StringComparison.OrdinalIgnoreCase)
            && rule.TryGetProperty("destinationAddresses", out JsonElement destinationAddresses)
            && destinationAddresses.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement destination in destinationAddresses.EnumerateArray())
            {
                if (destination.ValueKind is JsonValueKind.String)
                {
                    string? address = destination.GetString();

                    if (!string.IsNullOrWhiteSpace(address)
                        && address.StartsWith('/'))
                    {
                        AddRow(
                            rows,
                            keys,
                            policyId,
                            address.Trim(),
                            AzureInventoryRelationshipAssociationTypes.FirewallPolicyToIpGroup);
                    }
                    else if (!string.IsNullOrWhiteSpace(address))
                    {
                        AddRow(
                            rows,
                            keys,
                            policyId,
                            address.Trim(),
                            AzureInventoryRelationshipAssociationTypes.FirewallPolicyToDestination);
                    }
                }
            }
        }

        if (rule.TryGetProperty("sourceIpGroups", out JsonElement sourceIpGroups)
            && sourceIpGroups.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement sourceIpGroup in sourceIpGroups.EnumerateArray())
            {
                if (sourceIpGroup.ValueKind is JsonValueKind.String)
                {
                    string? ipGroupId = sourceIpGroup.GetString();

                    if (!string.IsNullOrWhiteSpace(ipGroupId))
                    {
                        AddRow(
                            rows,
                            keys,
                            policyId,
                            ipGroupId.Trim(),
                            AzureInventoryRelationshipAssociationTypes.FirewallPolicyToIpGroup);
                    }
                }
            }
        }
    }

    private static void AddNetworkConnectionAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Network/connections", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? circuitId = TryReadProperty(resource.Properties, "expressRouteCircuit.id");

        if (string.IsNullOrWhiteSpace(circuitId))
        {
            circuitId = TryReadProperty(resource.Properties, "expressRouteCircuit");
        }

        string? gatewayId = TryReadProperty(resource.Properties, "virtualNetworkGateway1.id", "virtualNetworkGateway1");

        if (!string.IsNullOrWhiteSpace(circuitId) && !string.IsNullOrWhiteSpace(gatewayId))
        {
            AddRow(
                rows,
                keys,
                gatewayId,
                circuitId,
                AzureInventoryRelationshipAssociationTypes.ExpressRouteConnectionToCircuit);

            return;
        }

        string? localNetworkGatewayId = TryReadProperty(
            resource.Properties,
            "localNetworkGateway2.id",
            "localNetworkGateway2");

        if (!string.IsNullOrWhiteSpace(localNetworkGatewayId) && !string.IsNullOrWhiteSpace(gatewayId))
        {
            AddRow(
                rows,
                keys,
                gatewayId,
                localNetworkGatewayId,
                AzureInventoryRelationshipAssociationTypes.VpnConnectionToLocalNetworkGateway);

            return;
        }

        string? remoteVirtualNetworkId = TryReadProperty(
            resource.Properties,
            "remoteVirtualNetwork.id",
            "remoteVirtualNetwork");

        if (!string.IsNullOrWhiteSpace(remoteVirtualNetworkId) && !string.IsNullOrWhiteSpace(gatewayId))
        {
            AddRow(
                rows,
                keys,
                gatewayId,
                remoteVirtualNetworkId,
                AzureInventoryRelationshipAssociationTypes.VnetGatewayToRemoteVirtualNetwork);
        }
    }

    private static void AddVirtualHubVirtualNetworkConnectionAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("hubVirtualNetworkConnections", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? remoteVirtualNetworkId = TryReadProperty(
            resource.Properties,
            "remoteVirtualNetwork.id",
            "properties.remoteVirtualNetwork.id");

        if (string.IsNullOrWhiteSpace(remoteVirtualNetworkId))
        {
            return;
        }

        string hubId = resource.ResourceId;
        int connectionIndex = hubId.IndexOf("/hubVirtualNetworkConnections/", StringComparison.OrdinalIgnoreCase);

        if (connectionIndex > 0)
        {
            hubId = hubId[..connectionIndex];
        }

        AddRow(
            rows,
            keys,
            hubId,
            remoteVirtualNetworkId,
            AzureInventoryRelationshipAssociationTypes.VirtualHubToVirtualNetwork);
    }

    private static void AddApplicationGatewayAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("applicationGateways", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AddFrontendIpConfigurationAssociations(
            resource,
            rows,
            keys,
            AzureInventoryRelationshipAssociationTypes.ApplicationGatewayToPublicIp,
            AzureInventoryRelationshipAssociationTypes.ApplicationGatewayToSubnet);

        string? backendPoolsJson = TryReadProperty(resource.Properties, "backendAddressPools");

        if (string.IsNullOrWhiteSpace(backendPoolsJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(backendPoolsJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement pool in document.RootElement.EnumerateArray())
            {
                if (!pool.TryGetProperty("properties", out JsonElement properties)
                    || properties.ValueKind is not JsonValueKind.Object
                    || !properties.TryGetProperty("backendAddresses", out JsonElement addresses)
                    || addresses.ValueKind is not JsonValueKind.Array)
                {
                    continue;
                }

                foreach (JsonElement address in addresses.EnumerateArray())
                {
                    string? backendId = TryReadAgwBackendArmId(address);

                    if (string.IsNullOrWhiteSpace(backendId))
                    {
                        continue;
                    }

                    string resolvedBackendId = TryResolveAssociatedResourceFromIpConfiguration(backendId) ?? backendId;

                    AddRow(
                        rows,
                        keys,
                        resource.ResourceId,
                        resolvedBackendId,
                        AzureInventoryRelationshipAssociationTypes.AgwToBackend);
                }
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddLoadBalancerAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("loadBalancers", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AddFrontendIpConfigurationAssociations(
            resource,
            rows,
            keys,
            AzureInventoryRelationshipAssociationTypes.LoadBalancerToPublicIp,
            subnetAssociationType: null);

        string? backendPoolsJson = TryReadProperty(resource.Properties, "backendAddressPools");

        if (string.IsNullOrWhiteSpace(backendPoolsJson))
        {
            return;
        }

        foreach (string backendResourceId in AzureInventoryLoadBalancerBackendParentArmIdResolver.ResolveFromBackendAddressPoolsJson(
                     backendPoolsJson))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                backendResourceId,
                AzureInventoryRelationshipAssociationTypes.LbToBackend);
        }
    }

    private static void AddManagedClusterToLoadBalancerAssociations(
        IReadOnlyList<HostedAzureArmResourceRecord> resources,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        List<HostedAzureArmResourceRecord> clusters = resources
            .Where(resource => resource.ResourceType.Contains("managedClusters", StringComparison.OrdinalIgnoreCase))
            .ToList();

        List<(HostedAzureArmResourceRecord Resource, ResourceIdentifier Identifier)> loadBalancers = [];
        foreach (HostedAzureArmResourceRecord resource in resources)
        {
            if (resource.ResourceType.Contains("loadBalancers", StringComparison.OrdinalIgnoreCase)
                && ResourceIdentifier.TryParse(resource.ResourceId.Trim(), out ResourceIdentifier? identifier)
                && identifier is not null)
            {
                loadBalancers.Add((resource, identifier));
            }
        }

        if (clusters.Count == 0 || loadBalancers.Count == 0)
        {
            return;
        }

        foreach (HostedAzureArmResourceRecord cluster in clusters)
        {
            string? nodeResourceGroup = TryReadProperty(cluster.Properties, "nodeResourceGroup");

            if (string.IsNullOrWhiteSpace(nodeResourceGroup)
                || !ResourceIdentifier.TryParse(cluster.ResourceId.Trim(), out ResourceIdentifier? clusterIdentifier)
                || clusterIdentifier is null
                || string.IsNullOrWhiteSpace(clusterIdentifier.SubscriptionId))
            {
                continue;
            }

            string? clusterName = AzureInventoryKubernetesClusterLoadBalancerOwnership.TryReadManagedClusterNameFromResourceId(
                cluster.ResourceId);

            if (string.IsNullOrWhiteSpace(clusterName))
            {
                continue;
            }

            nodeResourceGroup = nodeResourceGroup.Trim();
            foreach ((HostedAzureArmResourceRecord loadBalancer, ResourceIdentifier identifier) in loadBalancers)
            {
                if (!string.Equals(identifier.SubscriptionId, clusterIdentifier.SubscriptionId, StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(identifier.ResourceGroupName, nodeResourceGroup, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!AzureInventoryKubernetesClusterLoadBalancerOwnership.LoadBalancerTagsIndicateClusterOwnership(
                        loadBalancer.Tags,
                        clusterName,
                        cluster.ResourceId))
                {
                    continue;
                }

                AddRow(
                    rows,
                    keys,
                    cluster.ResourceId,
                    loadBalancer.ResourceId,
                    AzureInventoryRelationshipAssociationTypes.ManagedClusterToLoadBalancer);
            }
        }
    }

    private static void AddPrivateDnsLinkAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("virtualNetworkLinks", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? zoneId = TryReadProperty(resource.Properties, "privateDnsZoneId");
        string? vnetId = TryReadProperty(resource.Properties, "virtualNetwork.id");

        if (string.IsNullOrWhiteSpace(zoneId) || string.IsNullOrWhiteSpace(vnetId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            zoneId,
            vnetId,
            AzureInventoryRelationshipAssociationTypes.PrivateDnsVnetLink);
    }

    private static void AddPrivateDnsZoneNestedVirtualNetworkLinkAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals(
                "Microsoft.Network/privateDnsZones",
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? linksJson = TryReadProperty(resource.Properties, "virtualNetworkLinks");

        if (string.IsNullOrWhiteSpace(linksJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(linksJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement link in document.RootElement.EnumerateArray())
            {
                string? vnetId = TryReadSubnetNestedId(link, "virtualNetwork", "id");

                if (string.IsNullOrWhiteSpace(vnetId))
                {
                    vnetId = TryReadNestedArmId(link, "properties", "virtualNetwork", "id");
                }

                if (string.IsNullOrWhiteSpace(vnetId))
                {
                    continue;
                }

                AddRow(
                    rows,
                    keys,
                    resource.ResourceId,
                    vnetId,
                    AzureInventoryRelationshipAssociationTypes.PrivateDnsVnetLink);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddAppServiceAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.Web/sites", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? subnetId = TryReadProperty(resource.Properties, "virtualNetworkSubnetId");

        if (string.IsNullOrWhiteSpace(subnetId))
        {
            subnetId = TryReadProperty(resource.Properties, "siteConfig.virtualNetworkSubnetId");
        }

        if (!string.IsNullOrWhiteSpace(subnetId))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                subnetId,
                AzureInventoryRelationshipAssociationTypes.AppServiceToSubnet);
        }

        string? serverFarmId = TryReadProperty(resource.Properties, "serverFarmId");

        if (string.IsNullOrWhiteSpace(serverFarmId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            serverFarmId,
            AzureInventoryRelationshipAssociationTypes.AppServiceToHostingPlan);
    }

    private static void AddFlexibleDatabaseAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.DBforPostgreSQL/flexibleServers", StringComparison.OrdinalIgnoreCase)
            && !resource.ResourceType.Equals("Microsoft.DBforMySQL/flexibleServers", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? subnetId = TryReadProperty(resource.Properties, "delegatedSubnetResourceId");

        if (!string.IsNullOrWhiteSpace(subnetId))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                subnetId,
                AzureInventoryRelationshipAssociationTypes.FlexibleServerToSubnet);
        }

        string? privateDnsZoneId = TryReadProperty(resource.Properties, "privateDnsZoneArmResourceId");

        if (!string.IsNullOrWhiteSpace(privateDnsZoneId))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                privateDnsZoneId,
                AzureInventoryRelationshipAssociationTypes.FlexibleServerToPrivateDnsZone);
        }
    }

    private static void AddSqlManagedInstanceAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Sql/managedInstances", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? subnetId = TryReadProperty(resource.Properties, "subnetId");

        if (string.IsNullOrWhiteSpace(subnetId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            subnetId,
            AzureInventoryRelationshipAssociationTypes.SqlManagedInstanceToSubnet);
    }

    private static void AddApiManagementAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.ApiManagement/service", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? subnetId = TryReadProperty(resource.Properties, "virtualNetworkConfiguration.subnetResourceId");

        if (string.IsNullOrWhiteSpace(subnetId))
        {
            subnetId = TryReadProperty(resource.Properties, "subnetResourceId");
        }

        if (string.IsNullOrWhiteSpace(subnetId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            subnetId,
            AzureInventoryRelationshipAssociationTypes.ApiManagementToSubnet);
    }

    private static void AddMachineLearningComputeAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.MachineLearningServices/workspaces/computes", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? subnetId = TryReadProperty(resource.Properties, "subnetId");

        if (string.IsNullOrWhiteSpace(subnetId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            subnetId,
            AzureInventoryRelationshipAssociationTypes.MachineLearningComputeToSubnet);
    }

    private static void AddNetAppVolumeAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.NetApp", StringComparison.OrdinalIgnoreCase)
            || !resource.ResourceType.Contains("/volumes", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? subnetId = TryReadProperty(resource.Properties, "subnetId");

        if (string.IsNullOrWhiteSpace(subnetId))
        {
            subnetId = TryReadProperty(resource.Properties, "subnetId.id");
        }

        if (string.IsNullOrWhiteSpace(subnetId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            subnetId,
            AzureInventoryRelationshipAssociationTypes.NetAppVolumeToSubnet);
    }

    private static void AddApplicationGatewayApiManagementBackendAssociations(
        IReadOnlyList<HostedAzureArmResourceRecord> resources,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        Dictionary<string, string> apiManagementHostsByResourceId = BuildApiManagementGatewayHosts(resources);

        if (apiManagementHostsByResourceId.Count == 0)
        {
            return;
        }

        foreach (HostedAzureArmResourceRecord resource in resources)
        {
            if (!resource.ResourceType.Contains("applicationGateways", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string? backendPoolsJson = TryReadProperty(resource.Properties, "backendAddressPools");

            if (string.IsNullOrWhiteSpace(backendPoolsJson))
            {
                continue;
            }

            try
            {
                using JsonDocument document = JsonDocument.Parse(backendPoolsJson);

                if (document.RootElement.ValueKind is not JsonValueKind.Array)
                {
                    continue;
                }

                foreach (JsonElement pool in document.RootElement.EnumerateArray())
                {
                    if (!pool.TryGetProperty("properties", out JsonElement properties)
                        || properties.ValueKind is not JsonValueKind.Object
                        || !properties.TryGetProperty("backendAddresses", out JsonElement addresses)
                        || addresses.ValueKind is not JsonValueKind.Array)
                    {
                        continue;
                    }

                    foreach (JsonElement address in addresses.EnumerateArray())
                    {
                        string? fqdn = TryReadAgwBackendFqdn(address);

                        if (string.IsNullOrWhiteSpace(fqdn))
                        {
                            continue;
                        }

                        foreach (KeyValuePair<string, string> apiManagement in apiManagementHostsByResourceId)
                        {
                            if (!fqdn.Contains(apiManagement.Value, StringComparison.OrdinalIgnoreCase))
                            {
                                continue;
                            }

                            AddRow(
                                rows,
                                keys,
                                resource.ResourceId,
                                apiManagement.Key,
                                AzureInventoryRelationshipAssociationTypes.AgwToBackend);
                        }
                    }
                }
            }
            catch (JsonException)
            {
            }
        }
    }

    private static Dictionary<string, string> BuildApiManagementGatewayHosts(
        IReadOnlyList<HostedAzureArmResourceRecord> resources)
    {
        Dictionary<string, string> hostsByResourceId = new(StringComparer.OrdinalIgnoreCase);

        foreach (HostedAzureArmResourceRecord resource in resources)
        {
            if (!resource.ResourceType.Equals("Microsoft.ApiManagement/service", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string? host = TryReadApiManagementGatewayHost(resource);

            if (!string.IsNullOrWhiteSpace(host))
            {
                hostsByResourceId[resource.ResourceId] = host;
            }
        }

        return hostsByResourceId;
    }

    private static string? TryReadApiManagementGatewayHost(HostedAzureArmResourceRecord resource)
    {
        string? hostnameConfigurations = TryReadProperty(resource.Properties, "hostnameConfigurations");

        if (!string.IsNullOrWhiteSpace(hostnameConfigurations))
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(hostnameConfigurations);

                if (document.RootElement.ValueKind is JsonValueKind.Array)
                {
                    foreach (JsonElement configuration in document.RootElement.EnumerateArray())
                    {
                        if (configuration.TryGetProperty("properties", out JsonElement properties)
                            && properties.TryGetProperty("hostName", out JsonElement hostNameElement)
                            && hostNameElement.ValueKind is JsonValueKind.String)
                        {
                            string? hostName = hostNameElement.GetString();

                            if (!string.IsNullOrWhiteSpace(hostName))
                            {
                                return hostName.Trim().ToLowerInvariant();
                            }
                        }

                        if (configuration.TryGetProperty("hostName", out JsonElement directHostName)
                            && directHostName.ValueKind is JsonValueKind.String)
                        {
                            string? hostName = directHostName.GetString();

                            if (!string.IsNullOrWhiteSpace(hostName))
                            {
                                return hostName.Trim().ToLowerInvariant();
                            }
                        }
                    }
                }
            }
            catch (JsonException)
            {
            }
        }

        if (!string.IsNullOrWhiteSpace(resource.Name))
        {
            return $"{resource.Name.Trim().ToLowerInvariant()}.azure-api.net";
        }

        return null;
    }

    private static string? TryReadAgwBackendFqdn(JsonElement address)
    {
        if (address.TryGetProperty("fqdn", out JsonElement fqdnElement)
            && fqdnElement.ValueKind is JsonValueKind.String)
        {
            return fqdnElement.GetString()?.Trim().ToLowerInvariant();
        }

        if (address.TryGetProperty("properties", out JsonElement properties)
            && properties.ValueKind is JsonValueKind.Object
            && properties.TryGetProperty("fqdn", out JsonElement nestedFqdn)
            && nestedFqdn.ValueKind is JsonValueKind.String)
        {
            return nestedFqdn.GetString()?.Trim().ToLowerInvariant();
        }

        return null;
    }

    private static void AddRedisCacheAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Cache/redis", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? subnetId = TryReadProperty(resource.Properties, "subnetId");

        if (string.IsNullOrWhiteSpace(subnetId))
        {
            subnetId = TryReadProperty(resource.Properties, "subnetId.id");
        }

        if (string.IsNullOrWhiteSpace(subnetId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            subnetId,
            AzureInventoryRelationshipAssociationTypes.RedisCacheToSubnet);
    }

    private static void AddNatGatewayAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("natGateways", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string subnetId in ReadSubnetIdsFromJsonArray(resource.Properties, "subnets"))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                subnetId,
                AzureInventoryRelationshipAssociationTypes.NatGatewayToSubnet);
        }

        foreach (string publicIpId in ReadDelimitedIds(resource.Properties, "publicIpAddresses.id"))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                publicIpId,
                AzureInventoryRelationshipAssociationTypes.NatGatewayToPublicIp);
        }

        foreach (string prefixId in ReadDelimitedIds(resource.Properties, "publicIpPrefixes.id"))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                prefixId,
                AzureInventoryRelationshipAssociationTypes.NatGatewayToPublicIpPrefix);
        }
    }

    private static void AddFirewallAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("azureFirewalls", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AddFirewallAssociationsFromIpConfigurations(resource, rows, keys);
        AddFirewallAssociationsFromFlattenedSubnetIds(resource, rows, keys);
        AddFirewallPolicyAssociation(resource, rows, keys);

        foreach (string publicIpId in ReadDelimitedIds(resource.Properties, "ipConfiguration.publicIPAddress.id"))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                publicIpId,
                AzureInventoryRelationshipAssociationTypes.FirewallToPublicIp);
        }
    }

    private static void AddFirewallPolicyAssociation(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        string? policyId = TryReadProperty(resource.Properties, "firewallPolicy.id", "firewallPolicy");

        if (string.IsNullOrWhiteSpace(policyId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            policyId,
            AzureInventoryRelationshipAssociationTypes.FirewallToFirewallPolicy);
    }

    private static void AddContainerGroupAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.ContainerInstance/containerGroups", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? subnetIdsJson = TryReadProperty(resource.Properties, "subnetIds");

        if (string.IsNullOrWhiteSpace(subnetIdsJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(subnetIdsJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement subnetIdElement in document.RootElement.EnumerateArray())
            {
                string? subnetId = subnetIdElement.ValueKind is JsonValueKind.String
                    ? subnetIdElement.GetString()
                    : TryReadNestedArmId(subnetIdElement, "id");

                if (string.IsNullOrWhiteSpace(subnetId))
                {
                    continue;
                }

                AddRow(
                    rows,
                    keys,
                    resource.ResourceId,
                    subnetId,
                    AzureInventoryRelationshipAssociationTypes.ContainerGroupToSubnet);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddKustoClusterAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Kusto/clusters", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? subnetId = TryReadProperty(resource.Properties, "subnetId");

        if (string.IsNullOrWhiteSpace(subnetId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            subnetId,
            AzureInventoryRelationshipAssociationTypes.KustoClusterToSubnet);
    }

    private static void AddBatchPoolAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("/pools", StringComparison.OrdinalIgnoreCase)
            || !resource.ResourceType.Contains("Microsoft.Batch/batchAccounts", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? subnetId = TryReadProperty(resource.Properties, "subnetId");

        if (string.IsNullOrWhiteSpace(subnetId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            subnetId,
            AzureInventoryRelationshipAssociationTypes.BatchPoolToSubnet);
    }

    private static void AddPrivateLinkServiceAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("privateLinkServices", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? ipConfigurationsJson = TryReadProperty(resource.Properties, "ipConfigurations");

        if (!string.IsNullOrWhiteSpace(ipConfigurationsJson))
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(ipConfigurationsJson);

                if (document.RootElement.ValueKind is JsonValueKind.Array)
                {
                    foreach (JsonElement ipConfiguration in document.RootElement.EnumerateArray())
                    {
                        string? subnetId = TryReadNestedArmId(ipConfiguration, "properties", "subnet", "id");

                        if (!string.IsNullOrWhiteSpace(subnetId))
                        {
                            AddRow(
                                rows,
                                keys,
                                resource.ResourceId,
                                subnetId,
                                AzureInventoryRelationshipAssociationTypes.PrivateLinkServiceToSubnet);
                        }

                        string? loadBalancerId = TryReadNestedArmId(
                            ipConfiguration,
                            "properties",
                            "primary",
                            "loadBalancerFrontendIPConfiguration",
                            "id");

                        if (!string.IsNullOrWhiteSpace(loadBalancerId))
                        {
                            string resolvedLoadBalancerId =
                                TryResolveAssociatedResourceFromIpConfiguration(loadBalancerId) ?? loadBalancerId;

                            AddRow(
                                rows,
                                keys,
                                resource.ResourceId,
                                resolvedLoadBalancerId,
                                AzureInventoryRelationshipAssociationTypes.PrivateLinkServiceToLoadBalancer);
                        }
                    }
                }
            }
            catch (JsonException)
            {
            }
        }
    }

    private static void AddDnsResolverEndpointAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("dnsResolvers/", StringComparison.OrdinalIgnoreCase)
            || (!resource.ResourceType.Contains("/inboundEndpoints", StringComparison.OrdinalIgnoreCase)
                && !resource.ResourceType.Contains("/outboundEndpoints", StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        string? subnetId = TryReadProperty(resource.Properties, "subnet.id", "subnetId");

        if (string.IsNullOrWhiteSpace(subnetId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            subnetId,
            AzureInventoryRelationshipAssociationTypes.DnsResolverEndpointToSubnet);
    }

    private static void AddDnsForwardingRulesetAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("dnsForwardingRulesets", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (resource.ResourceType.Contains("/virtualNetworkLinks", StringComparison.OrdinalIgnoreCase))
        {
            string? virtualNetworkId = TryReadProperty(resource.Properties, "virtualNetwork.id");

            if (!string.IsNullOrWhiteSpace(virtualNetworkId))
            {
                string rulesetId = resource.ResourceId;
                int linkIndex = rulesetId.IndexOf("/virtualNetworkLinks/", StringComparison.OrdinalIgnoreCase);

                if (linkIndex > 0)
                {
                    rulesetId = rulesetId[..linkIndex];
                }

                AddRow(
                    rows,
                    keys,
                    rulesetId,
                    virtualNetworkId,
                    AzureInventoryRelationshipAssociationTypes.DnsForwardingRulesetToVirtualNetwork);
            }

            return;
        }

        string? virtualNetworkLinksJson = TryReadProperty(resource.Properties, "virtualNetworkLinks");

        if (string.IsNullOrWhiteSpace(virtualNetworkLinksJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(virtualNetworkLinksJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement link in document.RootElement.EnumerateArray())
            {
                string? virtualNetworkId = TryReadNestedArmId(link, "properties", "virtualNetwork", "id");

                if (string.IsNullOrWhiteSpace(virtualNetworkId))
                {
                    virtualNetworkId = TryReadNestedArmId(link, "virtualNetwork", "id");
                }

                if (string.IsNullOrWhiteSpace(virtualNetworkId))
                {
                    continue;
                }

                AddRow(
                    rows,
                    keys,
                    resource.ResourceId,
                    virtualNetworkId,
                    AzureInventoryRelationshipAssociationTypes.DnsForwardingRulesetToVirtualNetwork);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddFirewallAssociationsFromIpConfigurations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        string? ipConfigurationsJson = TryReadProperty(resource.Properties, "ipConfigurations");

        if (string.IsNullOrWhiteSpace(ipConfigurationsJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(ipConfigurationsJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement ipConfiguration in document.RootElement.EnumerateArray())
            {
                string? subnetId = TryReadNestedArmId(ipConfiguration, "properties", "subnet", "id");

                if (!string.IsNullOrWhiteSpace(subnetId))
                {
                    AddRow(
                        rows,
                        keys,
                        resource.ResourceId,
                        subnetId,
                        AzureInventoryRelationshipAssociationTypes.FirewallToSubnet);
                }
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddFirewallAssociationsFromFlattenedSubnetIds(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        foreach (string subnetId in ReadDelimitedIds(resource.Properties, "ipConfiguration.subnet.id"))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                subnetId,
                AzureInventoryRelationshipAssociationTypes.FirewallToSubnet);
        }

        foreach (string subnetId in ReadDelimitedIds(resource.Properties, "managementIpConfiguration.subnet.id"))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                subnetId,
                AzureInventoryRelationshipAssociationTypes.FirewallToSubnet);
        }
    }

    private static void AddBastionAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("bastionHosts", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string subnetId in ReadDelimitedIds(resource.Properties, "ipConfiguration.subnet.id"))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                subnetId,
                AzureInventoryRelationshipAssociationTypes.BastionToSubnet);
        }

        foreach (string publicIpId in ReadDelimitedIds(resource.Properties, "ipConfiguration.publicIPAddress.id"))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                publicIpId,
                AzureInventoryRelationshipAssociationTypes.BastionToPublicIp);
        }
    }

    private static void AddVmssAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("virtualMachineScaleSets", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string subnetId in ReadDelimitedIds(resource.Properties, "ipConfiguration.subnet.id"))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                subnetId,
                AzureInventoryRelationshipAssociationTypes.VmssToSubnet);
        }
    }

    private static void AddFrontDoorAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("frontDoors", StringComparison.OrdinalIgnoreCase)
            && !resource.ResourceType.Contains("Microsoft.Cdn/profiles", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AddClassicFrontDoorBackendAssociations(resource, rows, keys);
        AddAfdOriginAssociations(resource, rows, keys);
    }

    private static void AddClassicFrontDoorBackendAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        string? backendPoolsJson = TryReadProperty(resource.Properties, "backendPools");

        if (string.IsNullOrWhiteSpace(backendPoolsJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(backendPoolsJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement pool in document.RootElement.EnumerateArray())
            {
                if (!pool.TryGetProperty("properties", out JsonElement properties)
                    || properties.ValueKind is not JsonValueKind.Object
                    || !properties.TryGetProperty("backends", out JsonElement backends)
                    || backends.ValueKind is not JsonValueKind.Array)
                {
                    continue;
                }

                foreach (JsonElement backend in backends.EnumerateArray())
                {
                    string? backendAddress = TryReadNestedArmId(backend, "address");

                    if (string.IsNullOrWhiteSpace(backendAddress))
                    {
                        continue;
                    }

                    AddRow(
                        rows,
                        keys,
                        resource.ResourceId,
                        backendAddress,
                        AzureInventoryRelationshipAssociationTypes.FrontDoorToOrigin);
                }
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddAfdOriginAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        string? originGroupsJson = TryReadProperty(resource.Properties, "originGroups");

        if (string.IsNullOrWhiteSpace(originGroupsJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(originGroupsJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement originGroup in document.RootElement.EnumerateArray())
            {
                if (!originGroup.TryGetProperty("properties", out JsonElement properties)
                    || properties.ValueKind is not JsonValueKind.Object
                    || !properties.TryGetProperty("origins", out JsonElement origins)
                    || origins.ValueKind is not JsonValueKind.Array)
                {
                    continue;
                }

                foreach (JsonElement origin in origins.EnumerateArray())
                {
                    string? privateLinkTarget = TryReadNestedArmId(
                        origin,
                        "properties",
                        "sharedPrivateLinkResource",
                        "id");

                    if (string.IsNullOrWhiteSpace(privateLinkTarget))
                    {
                        privateLinkTarget = TryReadNestedArmId(
                            origin,
                            "properties",
                            "privateLink",
                            "privateLinkServiceId");
                    }

                    if (!string.IsNullOrWhiteSpace(privateLinkTarget))
                    {
                        AddRow(
                            rows,
                            keys,
                            resource.ResourceId,
                            privateLinkTarget,
                            AzureInventoryRelationshipAssociationTypes.FrontDoorToOrigin);

                        continue;
                    }

                    string? hostName = TryReadNestedArmId(origin, "properties", "hostName");

                    if (string.IsNullOrWhiteSpace(hostName))
                    {
                        continue;
                    }

                    AddRow(
                        rows,
                        keys,
                        resource.ResourceId,
                        hostName,
                        AzureInventoryRelationshipAssociationTypes.FrontDoorToOrigin);
                }
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddContainerAppAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.App/containerApps", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? environmentId = TryReadProperty(resource.Properties, "managedEnvironmentId");

        if (string.IsNullOrWhiteSpace(environmentId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            environmentId,
            AzureInventoryRelationshipAssociationTypes.ContainerAppToEnv);
    }

    private static void AddManagedEnvironmentAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("managedEnvironments", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? subnetId = TryReadProperty(resource.Properties, "vnetConfiguration.infrastructureSubnetId");

        if (string.IsNullOrWhiteSpace(subnetId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            subnetId,
            AzureInventoryRelationshipAssociationTypes.ContainerAppEnvironmentToSubnet);
    }

    private static void AddManagedClusterAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("managedClusters", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? agentPoolsJson = TryReadProperty(resource.Properties, "agentPoolProfiles");

        if (string.IsNullOrWhiteSpace(agentPoolsJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(agentPoolsJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement agentPool in document.RootElement.EnumerateArray())
            {
                string? subnetId = TryReadNestedArmId(agentPool, "vnetSubnetID");

                if (string.IsNullOrWhiteSpace(subnetId))
                {
                    subnetId = TryReadNestedArmId(agentPool, "vnetSubnetId");
                }

                if (string.IsNullOrWhiteSpace(subnetId))
                {
                    subnetId = TryReadNestedArmId(agentPool, "properties", "vnetSubnetID");
                }

                if (string.IsNullOrWhiteSpace(subnetId))
                {
                    subnetId = TryReadNestedArmId(agentPool, "properties", "vnetSubnetId");
                }

                if (string.IsNullOrWhiteSpace(subnetId))
                {
                    continue;
                }

                AddRow(
                    rows,
                    keys,
                    resource.ResourceId,
                    subnetId,
                    AzureInventoryRelationshipAssociationTypes.ManagedClusterToSubnet);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddDatabricksWorkspaceAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Databricks/workspaces", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? virtualNetworkId = TryReadProperty(resource.Properties, "parameters.customVirtualNetworkId");
        string? privateSubnetName = TryReadProperty(resource.Properties, "parameters.customPrivateSubnetName");
        string? publicSubnetName = TryReadProperty(resource.Properties, "parameters.customPublicSubnetName");

        AddDatabricksSubnetAssociation(resource, rows, keys, virtualNetworkId, privateSubnetName);
        AddDatabricksSubnetAssociation(resource, rows, keys, virtualNetworkId, publicSubnetName);
        AddDatabricksNsgAssociations(resource, rows, keys);
    }

    private static void AddDatabricksNsgAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        foreach (string nsgPropertyKey in new[]
                 {
                     "parameters.customNsgId",
                     "parameters.customPrivateNsgId",
                     "parameters.customPublicNsgId",
                 })
        {
            string? nsgId = TryReadProperty(resource.Properties, nsgPropertyKey);

            if (string.IsNullOrWhiteSpace(nsgId))
            {
                continue;
            }

            AddRow(
                rows,
                keys,
                resource.ResourceId,
                nsgId,
                AzureInventoryRelationshipAssociationTypes.DatabricksWorkspaceToNsg);
        }
    }

    private static void AddNetworkSecurityPerimeterResourceAssociation(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("networkSecurityPerimeters/resourceAssociations", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (!AzureInventoryNetworkSecurityPerimeterResourceTypes.TryParsePerimeterIdFromResourceAssociationId(
                resource.ResourceId,
                out string? perimeterId)
            || string.IsNullOrWhiteSpace(perimeterId))
        {
            return;
        }

        string? memberId = TryReadProperty(
            resource.Properties,
            "privateLinkResource.id",
            "properties.privateLinkResource.id",
            "resource.id",
            "properties.resource.id");

        if (string.IsNullOrWhiteSpace(memberId))
        {
            memberId = TryReadNestedArmIdFromProperties(resource.Properties, "privateLinkResource");
        }

        if (string.IsNullOrWhiteSpace(memberId))
        {
            memberId = TryReadNestedArmIdFromProperties(resource.Properties, "resource");
        }

        if (string.IsNullOrWhiteSpace(memberId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            perimeterId,
            memberId,
            AzureInventoryRelationshipAssociationTypes.NetworkSecurityPerimeterToResource);
    }

    private static void AddMonitorPrivateLinkScopeScopedResourceAssociation(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("privateLinkScopes/scopedResources", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (!AzureInventoryMonitorPrivateLinkScopeResourceTypes.TryParseScopeIdFromScopedResourceId(
                resource.ResourceId,
                out string? scopeId)
            || string.IsNullOrWhiteSpace(scopeId))
        {
            return;
        }

        string? linkedResourceId = TryReadProperty(
            resource.Properties,
            "linkedResourceId",
            "properties.linkedResourceId");

        if (string.IsNullOrWhiteSpace(linkedResourceId))
        {
            linkedResourceId = TryReadNestedArmIdFromProperties(resource.Properties, "linkedResource");
        }

        if (string.IsNullOrWhiteSpace(linkedResourceId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            scopeId,
            linkedResourceId,
            AzureInventoryRelationshipAssociationTypes.MonitorPrivateLinkScopeToScopedResource);
    }

    private static void AddMonitorPrivateLinkScopeEmbeddedScopedResourceAssociations(
        IReadOnlyList<HostedAzureArmResourceRecord> resources,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        foreach (HostedAzureArmResourceRecord resource in resources)
        {
            if (!AzureInventoryMonitorPrivateLinkScopeResourceTypes.IsScopeResourceType(resource.ResourceType))
            {
                continue;
            }

            string? scopedResourcesJson = TryReadProperty(resource.Properties, "scopedResources");

            if (string.IsNullOrWhiteSpace(scopedResourcesJson))
            {
                continue;
            }

            try
            {
                using JsonDocument document = JsonDocument.Parse(scopedResourcesJson);

                if (document.RootElement.ValueKind is not JsonValueKind.Array)
                {
                    continue;
                }

                foreach (JsonElement scopedResource in document.RootElement.EnumerateArray())
                {
                    string? linkedResourceId = TryReadNestedArmId(scopedResource, "properties", "linkedResourceId");

                    if (string.IsNullOrWhiteSpace(linkedResourceId))
                    {
                        linkedResourceId = TryReadNestedArmId(scopedResource, "linkedResourceId");
                    }

                    if (string.IsNullOrWhiteSpace(linkedResourceId))
                    {
                        continue;
                    }

                    AddRow(
                        rows,
                        keys,
                        resource.ResourceId,
                        linkedResourceId,
                        AzureInventoryRelationshipAssociationTypes.MonitorPrivateLinkScopeToScopedResource);
                }
            }
            catch (JsonException)
            {
            }
        }
    }

    private static void AddMonitorPrivateLinkScopePrivateEndpointConnections(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!AzureInventoryMonitorPrivateLinkScopeResourceTypes.IsScopeResourceType(resource.ResourceType))
        {
            return;
        }

        string? connectionsJson = TryReadProperty(resource.Properties, "privateEndpointConnections");

        if (string.IsNullOrWhiteSpace(connectionsJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(connectionsJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement connection in document.RootElement.EnumerateArray())
            {
                string? privateEndpointId = TryReadPrivateEndpointIdFromConnection(connection);

                if (string.IsNullOrWhiteSpace(privateEndpointId))
                {
                    continue;
                }

                AddRow(
                    rows,
                    keys,
                    privateEndpointId,
                    resource.ResourceId,
                    AzureInventoryRelationshipAssociationTypes.PrivateEndpointTarget);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static string? TryReadPrivateEndpointIdFromConnection(JsonElement connection)
    {
        if (connection.TryGetProperty("properties", out JsonElement propertiesElement)
            && propertiesElement.ValueKind is JsonValueKind.Object
            && propertiesElement.TryGetProperty("privateEndpoint", out JsonElement privateEndpointElement)
            && privateEndpointElement.ValueKind is JsonValueKind.Object
            && privateEndpointElement.TryGetProperty("id", out JsonElement idElement)
            && idElement.ValueKind is JsonValueKind.String)
        {
            return idElement.GetString();
        }

        if (connection.TryGetProperty("privateEndpoint", out JsonElement directPrivateEndpointElement)
            && directPrivateEndpointElement.ValueKind is JsonValueKind.Object
            && directPrivateEndpointElement.TryGetProperty("id", out JsonElement directIdElement)
            && directIdElement.ValueKind is JsonValueKind.String)
        {
            return directIdElement.GetString();
        }

        return null;
    }

    private static string? TryReadNestedArmIdFromProperties(
        IReadOnlyDictionary<string, object?>? properties,
        string objectPropertyName)
    {
        string? json = TryReadProperty(properties, objectPropertyName);

        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);

            if (document.RootElement.ValueKind is JsonValueKind.Object
                && document.RootElement.TryGetProperty("id", out JsonElement idElement)
                && idElement.ValueKind is JsonValueKind.String)
            {
                return idElement.GetString();
            }
        }
        catch (JsonException)
        {
        }

        return null;
    }

    private static void AddDatabricksSubnetAssociation(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys,
        string? virtualNetworkId,
        string? subnetName)
    {
        string? subnetId = AzureInventoryDatabricksSubnetResolver.TryResolvePrivateSubnetId(virtualNetworkId, subnetName);

        if (string.IsNullOrWhiteSpace(subnetId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            subnetId,
            AzureInventoryRelationshipAssociationTypes.DatabricksWorkspaceToSubnet);
    }

    private static void AddPeDnsZoneGroupAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("privateEndpoints", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? dnsZoneGroupsJson = TryReadProperty(resource.Properties, "privateDnsZoneGroups");

        if (!string.IsNullOrWhiteSpace(dnsZoneGroupsJson))
        {
            TryAddPeDnsZoneGroupRowsFromJson(resource.ResourceId, dnsZoneGroupsJson, rows, keys);
        }

        string? customDnsConfigsJson = TryReadProperty(resource.Properties, "customDnsConfigs");

        if (!string.IsNullOrWhiteSpace(customDnsConfigsJson))
        {
            TryAddPeDnsZoneGroupRowsFromCustomDnsConfigs(resource.ResourceId, customDnsConfigsJson, rows, keys);
        }
    }

    private static void TryAddPeDnsZoneGroupRowsFromJson(
        string privateEndpointResourceId,
        string dnsZoneGroupsJson,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(dnsZoneGroupsJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement dnsZoneGroup in document.RootElement.EnumerateArray())
            {
                if (!dnsZoneGroup.TryGetProperty("properties", out JsonElement properties)
                    || properties.ValueKind is not JsonValueKind.Object
                    || !properties.TryGetProperty("privateDnsZoneConfigs", out JsonElement configs)
                    || configs.ValueKind is not JsonValueKind.Array)
                {
                    continue;
                }

                foreach (JsonElement config in configs.EnumerateArray())
                {
                    string? zoneId = TryReadNestedArmId(config, "properties", "privateDnsZoneId");

                    if (string.IsNullOrWhiteSpace(zoneId))
                    {
                        continue;
                    }

                    AddRow(
                        rows,
                        keys,
                        privateEndpointResourceId,
                        zoneId,
                        AzureInventoryRelationshipAssociationTypes.PeDnsZoneGroup);
                }
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void TryAddPeDnsZoneGroupRowsFromCustomDnsConfigs(
        string privateEndpointResourceId,
        string customDnsConfigsJson,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(customDnsConfigsJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement config in document.RootElement.EnumerateArray())
            {
                string? zoneId = TryReadNestedArmId(config, "properties", "privateDnsZoneId");

                if (string.IsNullOrWhiteSpace(zoneId))
                {
                    continue;
                }

                AddRow(
                    rows,
                    keys,
                    privateEndpointResourceId,
                    zoneId,
                    AzureInventoryRelationshipAssociationTypes.PeDnsZoneGroup);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static IEnumerable<string> ReadSubnetIdsFromJsonArray(
        IReadOnlyDictionary<string, object?>? properties,
        string propertyName)
    {
        return ReadResourceIdsFromJsonArray(properties, propertyName, "id");
    }

    private static List<string> ReadResourceIdsFromJsonArray(
        IReadOnlyDictionary<string, object?>? properties,
        string propertyName,
        string nestedIdProperty = "id")
    {
        List<string> resourceIds = [];
        string? json = TryReadProperty(properties, propertyName);

        if (string.IsNullOrWhiteSpace(json))
        {
            return resourceIds;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return resourceIds;
            }

            foreach (JsonElement element in document.RootElement.EnumerateArray())
            {
                string? resourceId = TryReadNestedArmId(element, nestedIdProperty);

                if (!string.IsNullOrWhiteSpace(resourceId))
                {
                    resourceIds.Add(resourceId);
                }
            }
        }
        catch (JsonException)
        {
        }

        return resourceIds;
    }

    private static string? TryReadNestedArmId(JsonElement element, params string[] propertyNames)
    {
        JsonElement current = element;

        foreach (string propertyName in propertyNames)
        {
            if (!current.TryGetProperty(propertyName, out JsonElement next))
            {
                return null;
            }

            if (propertyName.Equals(propertyNames[^1], StringComparison.Ordinal))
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

    private static IEnumerable<string> ReadDelimitedIds(
        IReadOnlyDictionary<string, object?>? properties,
        string propertyKeyPrefix)
    {
        if (properties is null)
        {
            yield break;
        }

        List<string> values = [];
        bool hasIndexedKeys = properties.Keys.Any(
            key => key.StartsWith($"{propertyKeyPrefix}[", StringComparison.OrdinalIgnoreCase));

        foreach (KeyValuePair<string, object?> property in properties)
        {
            if (!IsDelimitedPropertyKey(property.Key, propertyKeyPrefix))
            {
                continue;
            }

            if (hasIndexedKeys
                && property.Key.Equals(propertyKeyPrefix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string? text = property.Value?.ToString();

            if (!string.IsNullOrWhiteSpace(text))
            {
                values.Add(text.Trim());
            }
        }

        if (values.Count == 0
            && !hasIndexedKeys
            && properties.TryGetValue(propertyKeyPrefix, out object? singleValue))
        {
            string? text = singleValue?.ToString();

            if (!string.IsNullOrWhiteSpace(text))
            {
                values.Add(text.Trim());
            }
        }

        foreach (string value in values.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            yield return value;
        }
    }

    private static bool IsDelimitedPropertyKey(string propertyKey, string propertyKeyPrefix)
    {
        if (propertyKey.Equals(propertyKeyPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return propertyKey.StartsWith($"{propertyKeyPrefix}[", StringComparison.OrdinalIgnoreCase);
    }

    private static string? TryReadSubnetId(JsonElement subnet)
    {
        if (subnet.TryGetProperty("id", out JsonElement idElement) && idElement.ValueKind is JsonValueKind.String)
        {
            return idElement.GetString();
        }

        return null;
    }

    private static string? TryReadSubnetNestedId(JsonElement subnet, string objectName, string propertyName)
    {
        if (!subnet.TryGetProperty("properties", out JsonElement properties)
            || properties.ValueKind is not JsonValueKind.Object
            || !properties.TryGetProperty(objectName, out JsonElement nested)
            || nested.ValueKind is not JsonValueKind.Object
            || !nested.TryGetProperty(propertyName, out JsonElement idElement)
            || idElement.ValueKind is not JsonValueKind.String)
        {
            return null;
        }

        return idElement.GetString();
    }

    private static string? TryReadAgwBackendArmId(JsonElement address)
    {
        if (address.TryGetProperty("id", out JsonElement idElement) && idElement.ValueKind is JsonValueKind.String)
        {
            string? directId = idElement.GetString();

            if (!string.IsNullOrWhiteSpace(directId) && directId.StartsWith("/", StringComparison.Ordinal))
            {
                return directId;
            }
        }

        if (address.TryGetProperty("networkInterfaceIPConfiguration", out JsonElement ipConfiguration)
            && ipConfiguration.ValueKind is JsonValueKind.Object
            && ipConfiguration.TryGetProperty("id", out JsonElement ipConfigurationIdElement)
            && ipConfigurationIdElement.ValueKind is JsonValueKind.String)
        {
            return ipConfigurationIdElement.GetString();
        }

        return null;
    }

    private static void AddPublicIpPrefixAssociation(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("publicIPAddresses", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? prefixId = TryReadProperty(resource.Properties, "publicIPPrefix.id", "publicIPPrefix");

        if (!string.IsNullOrWhiteSpace(prefixId))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                prefixId,
                AzureInventoryRelationshipAssociationTypes.PublicIpToPublicIpPrefix);
        }
    }

    private static void AddVirtualNetworkGatewaySubnetAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("virtualNetworkGateways", StringComparison.OrdinalIgnoreCase)
            && !resource.ResourceType.Equals("Microsoft.Network/expressRouteGateways", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string subnetId in ReadDelimitedIds(resource.Properties, "ipConfiguration.subnet.id"))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                subnetId,
                AzureInventoryRelationshipAssociationTypes.VirtualNetworkGatewayToSubnet);
        }
    }

    private static void AddRouteTableRouteAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("routeTables", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? routesJson = TryReadProperty(resource.Properties, "routes");

        if (string.IsNullOrWhiteSpace(routesJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(routesJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement route in document.RootElement.EnumerateArray())
            {
                string? ruleName = route.TryGetProperty("name", out JsonElement nameElement)
                    && nameElement.ValueKind is JsonValueKind.String
                    ? nameElement.GetString()
                    : null;

                JsonElement properties = route;

                if (route.TryGetProperty("properties", out JsonElement nestedProperties)
                    && nestedProperties.ValueKind is JsonValueKind.Object)
                {
                    properties = nestedProperties;
                }

                string? nextHop = null;

                if (properties.TryGetProperty("nextHopIpAddress", out JsonElement nextHopIp)
                    && nextHopIp.ValueKind is JsonValueKind.String)
                {
                    nextHop = nextHopIp.GetString();
                }

                if (string.IsNullOrWhiteSpace(nextHop)
                    && properties.TryGetProperty("nextHopIpAddress", out JsonElement nestedHop)
                    && nestedHop.ValueKind is JsonValueKind.String)
                {
                    nextHop = nestedHop.GetString();
                }

                if (string.IsNullOrWhiteSpace(nextHop)
                    && properties.TryGetProperty("nextHopType", out JsonElement nextHopType)
                    && nextHopType.ValueKind is JsonValueKind.String)
                {
                    string type = nextHopType.GetString() ?? string.Empty;

                    if (type.Equals("VirtualAppliance", StringComparison.OrdinalIgnoreCase)
                        && properties.TryGetProperty("nextHopIpAddress", out JsonElement applianceHop)
                        && applianceHop.ValueKind is JsonValueKind.String)
                    {
                        nextHop = applianceHop.GetString();
                    }
                }

                if (string.IsNullOrWhiteSpace(nextHop))
                {
                    continue;
                }

                AddRow(
                    rows,
                    keys,
                    resource.ResourceId,
                    nextHop.Trim(),
                    AzureInventoryRelationshipAssociationTypes.RouteToNextHop,
                    ruleName);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddNsgRuleApplicationSecurityGroupAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("networkSecurityGroups", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? securityRulesJson = TryReadProperty(resource.Properties, "securityRules");

        if (string.IsNullOrWhiteSpace(securityRulesJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(securityRulesJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement rule in document.RootElement.EnumerateArray())
            {
                string? ruleName = rule.TryGetProperty("name", out JsonElement nameElement)
                    && nameElement.ValueKind is JsonValueKind.String
                    ? nameElement.GetString()
                    : null;

                JsonElement properties = rule;

                if (rule.TryGetProperty("properties", out JsonElement nestedProperties)
                    && nestedProperties.ValueKind is JsonValueKind.Object)
                {
                    properties = nestedProperties;
                }

                AddNsgRuleApplicationSecurityGroupsFromArray(
                    resource.ResourceId,
                    properties,
                    "sourceApplicationSecurityGroups",
                    ruleName,
                    rows,
                    keys);
                AddNsgRuleApplicationSecurityGroupsFromArray(
                    resource.ResourceId,
                    properties,
                    "destinationApplicationSecurityGroups",
                    ruleName,
                    rows,
                    keys);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddNsgRuleApplicationSecurityGroupsFromArray(
        string nsgId,
        JsonElement properties,
        string propertyName,
        string? ruleName,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!properties.TryGetProperty(propertyName, out JsonElement applicationSecurityGroups)
            || applicationSecurityGroups.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        foreach (JsonElement applicationSecurityGroup in applicationSecurityGroups.EnumerateArray())
        {
            string? asgId = TryReadArmReferenceIdFromElement(applicationSecurityGroup);

            if (!string.IsNullOrWhiteSpace(asgId))
            {
                AddRow(
                    rows,
                    keys,
                    nsgId,
                    asgId.Trim(),
                    AzureInventoryRelationshipAssociationTypes.NsgRuleToApplicationSecurityGroup,
                    ruleName);
            }
        }
    }

    private static string? TryReadArmReferenceIdFromElement(JsonElement element)
    {
        if (element.ValueKind is JsonValueKind.String)
        {
            return element.GetString();
        }

        if (element.ValueKind is JsonValueKind.Object
            && element.TryGetProperty("id", out JsonElement idElement)
            && idElement.ValueKind is JsonValueKind.String)
        {
            return idElement.GetString();
        }

        return null;
    }

    private static void AddDiskEncryptionSetKeyVaultAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Compute/diskEncryptionSets", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? keyVaultId = TryReadProperty(resource.Properties, "sourceVault.id", "activeKey.sourceVault.id");

        if (string.IsNullOrWhiteSpace(keyVaultId))
        {
            keyVaultId = TryReadProperty(resource.Properties, "sourceVault");
        }

        if (string.IsNullOrWhiteSpace(keyVaultId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            keyVaultId,
            AzureInventoryRelationshipAssociationTypes.DiskEncryptionSetToKeyVault);
    }

    private static void AddTrafficManagerEndpointAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("trafficmanagerprofiles", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string profileId = resource.ResourceId;
        int endpointIndex = profileId.IndexOf("/endpoints/", StringComparison.OrdinalIgnoreCase);

        if (endpointIndex > 0)
        {
            profileId = profileId[..endpointIndex];
            AddTrafficManagerEndpointTargetRows(resource.Properties, profileId, rows, keys);

            return;
        }

        string? endpointsJson = TryReadProperty(resource.Properties, "endpoints");

        if (string.IsNullOrWhiteSpace(endpointsJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(endpointsJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement endpoint in document.RootElement.EnumerateArray())
            {
                AddTrafficManagerEndpointTargetFromElement(endpoint, profileId, rows, keys);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddTrafficManagerEndpointTargetRows(
        IReadOnlyDictionary<string, object?>? properties,
        string profileId,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        string? targetResourceId = TryReadProperty(properties, "targetResourceId.id", "targetResourceId");

        if (!string.IsNullOrWhiteSpace(targetResourceId))
        {
            AddRow(
                rows,
                keys,
                profileId,
                targetResourceId,
                AzureInventoryRelationshipAssociationTypes.TrafficManagerToEndpoint);
        }

        string? target = TryReadProperty(properties, "target");

        if (!string.IsNullOrWhiteSpace(target))
        {
            AddRow(
                rows,
                keys,
                profileId,
                target.Trim(),
                AzureInventoryRelationshipAssociationTypes.TrafficManagerToEndpoint);
        }
    }

    private static void AddTrafficManagerEndpointTargetFromElement(
        JsonElement endpoint,
        string profileId,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        JsonElement properties = endpoint;

        if (endpoint.TryGetProperty("properties", out JsonElement nestedProperties)
            && nestedProperties.ValueKind is JsonValueKind.Object)
        {
            properties = nestedProperties;
        }

        string? targetResourceId = TryReadNestedArmId(properties, "targetResourceId");

        if (string.IsNullOrWhiteSpace(targetResourceId))
        {
            targetResourceId = TryReadNestedArmId(endpoint, "targetResourceId");
        }

        if (!string.IsNullOrWhiteSpace(targetResourceId))
        {
            AddRow(
                rows,
                keys,
                profileId,
                targetResourceId,
                AzureInventoryRelationshipAssociationTypes.TrafficManagerToEndpoint);
        }

        if (properties.TryGetProperty("target", out JsonElement targetElement)
            && targetElement.ValueKind is JsonValueKind.String)
        {
            string? target = targetElement.GetString();

            if (!string.IsNullOrWhiteSpace(target))
            {
                AddRow(
                    rows,
                    keys,
                    profileId,
                    target.Trim(),
                    AzureInventoryRelationshipAssociationTypes.TrafficManagerToEndpoint);
            }
        }
    }

    private static void AddExpressRoutePeeringRouteFilterAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("expressRouteCircuits", StringComparison.OrdinalIgnoreCase)
            || resource.ResourceId.IndexOf("/peerings/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string? routeFilterId = TryReadProperty(resource.Properties, "routeFilter.id", "routeFilter");

        if (string.IsNullOrWhiteSpace(routeFilterId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            routeFilterId,
            AzureInventoryRelationshipAssociationTypes.ExpressRoutePeeringToRouteFilter);
    }

    private static void AddVirtualRouterSubnetAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Network/virtualRouters", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string subnetId in ReadDelimitedIds(resource.Properties, "ipConfiguration.subnet.id"))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                subnetId,
                AzureInventoryRelationshipAssociationTypes.VirtualRouterToSubnet);
        }
    }

    private static void AddVpnConnectionToVpnSiteAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (resource.ResourceId.IndexOf("/vpnConnections/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string? vpnSiteId = TryReadProperty(resource.Properties, "remoteVpnSite.id", "remoteVpnSite");

        if (string.IsNullOrWhiteSpace(vpnSiteId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            vpnSiteId,
            AzureInventoryRelationshipAssociationTypes.VpnConnectionToVpnSite);
    }

    private static void AddStorageAccountKeyVaultAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Storage/storageAccounts", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? keyVaultUri = TryReadProperty(resource.Properties, "encryption.keyVaultProperties.keyVaultUri");

        string? keyVaultId = TryInferKeyVaultArmIdFromUri(resource.ResourceId, keyVaultUri);

        if (string.IsNullOrWhiteSpace(keyVaultId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            keyVaultId,
            AzureInventoryRelationshipAssociationTypes.StorageAccountToKeyVault);
    }

    private static void AddSqlEncryptionProtectorKeyVaultAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceId.Contains("/encryptionProtector", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? serverKeyType = TryReadProperty(resource.Properties, "serverKeyType");

        if (string.IsNullOrWhiteSpace(serverKeyType)
            || !serverKeyType.Equals("AzureKeyVault", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? uri = TryReadProperty(resource.Properties, "uri");
        string? keyVaultId = TryInferKeyVaultArmIdFromUri(resource.ResourceId, uri);

        if (string.IsNullOrWhiteSpace(keyVaultId))
        {
            return;
        }

        string fromId = resource.ResourceId;
        int protectorIndex = fromId.IndexOf("/encryptionProtector", StringComparison.OrdinalIgnoreCase);

        if (protectorIndex > 0)
        {
            fromId = fromId[..protectorIndex];
        }

        AddRow(
            rows,
            keys,
            fromId,
            keyVaultId,
            AzureInventoryRelationshipAssociationTypes.SqlEncryptionProtectorToKeyVault);
    }

    private static void AddEventGridSystemTopicSourceAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.EventGrid/systemTopics", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? sourceId = TryReadProperty(resource.Properties, "source.id", "source");

        if (string.IsNullOrWhiteSpace(sourceId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            sourceId,
            AzureInventoryRelationshipAssociationTypes.EventGridSystemTopicToSource);
    }

    private static void AddSynapseManagedPrivateEndpointAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.Synapse/workspaces", StringComparison.OrdinalIgnoreCase)
            || resource.ResourceId.IndexOf("/managedPrivateEndpoints/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string? targetId = TryReadProperty(resource.Properties, "privateLinkResourceId.id", "privateLinkResourceId");

        if (string.IsNullOrWhiteSpace(targetId))
        {
            return;
        }

        string workspaceId = resource.ResourceId;
        int endpointIndex = workspaceId.IndexOf("/managedPrivateEndpoints/", StringComparison.OrdinalIgnoreCase);

        if (endpointIndex > 0)
        {
            workspaceId = workspaceId[..endpointIndex];
        }

        AddRow(
            rows,
            keys,
            workspaceId,
            targetId,
            AzureInventoryRelationshipAssociationTypes.SynapseManagedPrivateEndpointToTarget);
    }

    private static void AddVirtualHubRouteTableAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (resource.ResourceId.IndexOf("/hubRouteTables/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string? routesJson = TryReadProperty(resource.Properties, "routes");

        if (string.IsNullOrWhiteSpace(routesJson))
        {
            return;
        }

        string routeTableId = resource.ResourceId;

        try
        {
            using JsonDocument document = JsonDocument.Parse(routesJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement route in document.RootElement.EnumerateArray())
            {
                string? ruleName = route.TryGetProperty("name", out JsonElement nameElement)
                    && nameElement.ValueKind is JsonValueKind.String
                    ? nameElement.GetString()
                    : null;

                JsonElement properties = route;

                if (route.TryGetProperty("properties", out JsonElement nestedProperties)
                    && nestedProperties.ValueKind is JsonValueKind.Object)
                {
                    properties = nestedProperties;
                }

                string? nextHop = null;

                if (properties.TryGetProperty("nextHop", out JsonElement nextHopElement)
                    && nextHopElement.ValueKind is JsonValueKind.String)
                {
                    nextHop = nextHopElement.GetString();
                }

                if (string.IsNullOrWhiteSpace(nextHop))
                {
                    continue;
                }

                AddRow(
                    rows,
                    keys,
                    routeTableId,
                    nextHop.Trim(),
                    AzureInventoryRelationshipAssociationTypes.HubRouteToNextHop,
                    ruleName);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddApplicationGatewayKeyVaultAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("applicationGateways", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AddApplicationGatewayKeyVaultRowsFromCertificatesJson(resource, rows, keys);
        AddApplicationGatewayKeyVaultRowsFromListenersJson(resource, rows, keys);
    }

    private static void AddApplicationGatewayKeyVaultRowsFromCertificatesJson(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        string? sslCertificatesJson = TryReadProperty(resource.Properties, "sslCertificates");

        if (string.IsNullOrWhiteSpace(sslCertificatesJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(sslCertificatesJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement certificate in document.RootElement.EnumerateArray())
            {
                AddApplicationGatewayKeyVaultRowFromSecretId(resource.ResourceId, certificate, rows, keys);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddApplicationGatewayKeyVaultRowsFromListenersJson(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        string? listenersJson = TryReadProperty(resource.Properties, "httpListeners");

        if (string.IsNullOrWhiteSpace(listenersJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(listenersJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement listener in document.RootElement.EnumerateArray())
            {
                AddApplicationGatewayKeyVaultRowFromSecretId(resource.ResourceId, listener, rows, keys);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddApplicationGatewayKeyVaultRowFromSecretId(
        string applicationGatewayId,
        JsonElement element,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        JsonElement properties = element;

        if (element.TryGetProperty("properties", out JsonElement nestedProperties)
            && nestedProperties.ValueKind is JsonValueKind.Object)
        {
            properties = nestedProperties;
        }

        string? secretId = TryReadNestedArmId(properties, "keyVaultSecretId");

        if (string.IsNullOrWhiteSpace(secretId))
        {
            secretId = TryReadNestedArmId(element, "keyVaultSecretId");
        }

        string? keyVaultId = TryInferKeyVaultArmIdFromUri(applicationGatewayId, secretId);

        if (string.IsNullOrWhiteSpace(keyVaultId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            applicationGatewayId,
            keyVaultId,
            AzureInventoryRelationshipAssociationTypes.ApplicationGatewayToKeyVault);
    }

    private static string? TryInferKeyVaultArmIdFromUri(string anchorResourceId, string? secretOrVaultUri)
    {
        if (string.IsNullOrWhiteSpace(secretOrVaultUri))
        {
            return null;
        }

        if (secretOrVaultUri.StartsWith("/", StringComparison.Ordinal)
            && secretOrVaultUri.Contains("/Microsoft.KeyVault/", StringComparison.OrdinalIgnoreCase))
        {
            return secretOrVaultUri.Trim();
        }

        (string? host, _) = AzureInventoryAppSettingHostRedactor.TryParseKeyVaultReference(secretOrVaultUri);

        if (string.IsNullOrWhiteSpace(host))
        {
            _ = AzureInventoryAppSettingHostRedactor.TryParseHttpsHost(secretOrVaultUri, out host);
        }

        if (string.IsNullOrWhiteSpace(host))
        {
            return null;
        }

        string vaultName = host;
        int dotIndex = host.IndexOf('.', StringComparison.Ordinal);

        if (dotIndex > 0)
        {
            vaultName = host[..dotIndex];
        }

        if (!ResourceIdentifier.TryParse(anchorResourceId.Trim(), out ResourceIdentifier? identifier)
            || identifier is null
            || string.IsNullOrWhiteSpace(identifier.SubscriptionId)
            || string.IsNullOrWhiteSpace(identifier.ResourceGroupName))
        {
            return null;
        }

        return
            $"/subscriptions/{identifier.SubscriptionId}/resourceGroups/{identifier.ResourceGroupName}/providers/Microsoft.KeyVault/vaults/{vaultName}";
    }

    private static string? TryInferStorageAccountArmIdFromUri(string anchorResourceId, string? storageUri)
    {
        if (string.IsNullOrWhiteSpace(storageUri))
        {
            return null;
        }

        if (storageUri.StartsWith("/", StringComparison.Ordinal)
            && storageUri.Contains("/Microsoft.Storage/storageAccounts/", StringComparison.OrdinalIgnoreCase))
        {
            return storageUri.Trim();
        }

        string? host = AzureInventoryAppSettingHostRedactor.TryParseHttpsHost(storageUri, out _);

        if (string.IsNullOrWhiteSpace(host))
        {
            return null;
        }

        string accountName = host;
        int dotIndex = host.IndexOf('.', StringComparison.Ordinal);

        if (dotIndex > 0)
        {
            accountName = host[..dotIndex];
        }

        if (!ResourceIdentifier.TryParse(anchorResourceId.Trim(), out ResourceIdentifier? identifier)
            || identifier is null
            || string.IsNullOrWhiteSpace(identifier.SubscriptionId)
            || string.IsNullOrWhiteSpace(identifier.ResourceGroupName))
        {
            return null;
        }

        return
            $"/subscriptions/{identifier.SubscriptionId}/resourceGroups/{identifier.ResourceGroupName}/providers/Microsoft.Storage/storageAccounts/{accountName}";
    }

    private static void AddVirtualMachineDataDiskAssociations(
        string virtualMachineId,
        string dataDisksJson,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(dataDisksJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement dataDisk in document.RootElement.EnumerateArray())
            {
                string? diskId = TryReadNestedArmId(dataDisk, "managedDisk", "id");

                if (string.IsNullOrWhiteSpace(diskId))
                {
                    diskId = TryReadNestedArmId(dataDisk, "properties", "managedDisk", "id");
                }

                if (string.IsNullOrWhiteSpace(diskId))
                {
                    continue;
                }

                AddRow(
                    rows,
                    keys,
                    virtualMachineId,
                    diskId,
                    AzureInventoryRelationshipAssociationTypes.VmToManagedDisk);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddDiskAndSnapshotAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (resource.ResourceType.Equals("Microsoft.Compute/disks", StringComparison.OrdinalIgnoreCase)
            || resource.ResourceType.Equals("Microsoft.Compute/snapshots", StringComparison.OrdinalIgnoreCase))
        {
            string? encryptionJson = TryReadProperty(resource.Properties, "encryption");
            string? desId = TryReadDiskEncryptionSetIdFromEncryptionJson(encryptionJson);

            if (!string.IsNullOrWhiteSpace(desId))
            {
                AddRow(
                    rows,
                    keys,
                    resource.ResourceId,
                    desId,
                    AzureInventoryRelationshipAssociationTypes.DiskToDiskEncryptionSet);
            }
        }

        if (!resource.ResourceType.Equals("Microsoft.Compute/snapshots", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? creationDataJson = TryReadProperty(resource.Properties, "creationData");
        string? sourceId = TryReadCreationDataSourceResourceId(creationDataJson);

        if (string.IsNullOrWhiteSpace(sourceId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            sourceId,
            AzureInventoryRelationshipAssociationTypes.SnapshotToSource);
    }

    private static string? TryReadDiskEncryptionSetIdFromEncryptionJson(string? encryptionJson)
    {
        if (string.IsNullOrWhiteSpace(encryptionJson))
        {
            return null;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(encryptionJson);
            JsonElement root = document.RootElement;

            string? desId = TryReadNestedArmId(root, "diskEncryptionSetId");

            if (!string.IsNullOrWhiteSpace(desId))
            {
                return desId;
            }

            return TryReadNestedArmId(root, "diskEncryptionSet", "id");
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? TryReadCreationDataSourceResourceId(string? creationDataJson)
    {
        if (string.IsNullOrWhiteSpace(creationDataJson))
        {
            return null;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(creationDataJson);
            JsonElement root = document.RootElement;

            string? sourceId = TryReadNestedArmId(root, "sourceResourceId");

            if (!string.IsNullOrWhiteSpace(sourceId))
            {
                return sourceId;
            }

            return TryReadNestedArmId(root, "sourceURI");
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static void AddStorageAccountVirtualNetworkRuleAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Storage/storageAccounts", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AddVirtualNetworkRuleSubnetAssociations(
            resource,
            rows,
            keys,
            AzureInventoryRelationshipAssociationTypes.StorageAccountToVirtualNetworkRuleSubnet,
            "networkAcls");
    }

    private static void AddKeyVaultResourceVirtualNetworkRuleAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.KeyVault/vaults", StringComparison.OrdinalIgnoreCase)
            && !resource.ResourceType.Equals("Microsoft.KeyVault/managedHSMs", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AddVirtualNetworkRuleSubnetAssociations(
            resource,
            rows,
            keys,
            AzureInventoryRelationshipAssociationTypes.KeyVaultToVirtualNetworkRuleSubnet,
            "networkAcls");
    }

    private static void AddCosmosVirtualNetworkRuleAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("databaseAccounts", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AddVirtualNetworkRuleSubnetAssociations(
            resource,
            rows,
            keys,
            AzureInventoryRelationshipAssociationTypes.CosmosToVirtualNetworkRuleSubnet,
            "virtualNetworkRules");
    }

    private static void AddCognitiveServicesVirtualNetworkRuleAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.CognitiveServices/accounts", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AddVirtualNetworkRuleSubnetAssociations(
            resource,
            rows,
            keys,
            AzureInventoryRelationshipAssociationTypes.CognitiveServicesToVirtualNetworkRuleSubnet,
            "networkAcls");
    }

    private static void AddMessagingNamespaceVirtualNetworkRuleAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.ServiceBus/namespaces", StringComparison.OrdinalIgnoreCase)
            && !resource.ResourceType.Equals("Microsoft.EventHub/namespaces", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AddVirtualNetworkRuleSubnetAssociations(
            resource,
            rows,
            keys,
            AzureInventoryRelationshipAssociationTypes.MessagingNamespaceToVirtualNetworkRuleSubnet,
            "networkRuleSets",
            "networkRuleSet");
    }

    private static void AddVirtualNetworkRuleSubnetAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys,
        string associationType,
        params string[] propertyKeys)
    {
        foreach (string propertyKey in propertyKeys)
        {
            string? rulesContainerJson = TryReadProperty(resource.Properties, propertyKey);

            if (string.IsNullOrWhiteSpace(rulesContainerJson))
            {
                continue;
            }

            AddVirtualNetworkRuleSubnetRowsFromContainerJson(
                resource.ResourceId,
                rulesContainerJson,
                rows,
                keys,
                associationType);
        }
    }

    private static void AddVirtualNetworkRuleSubnetRowsFromContainerJson(
        string fromResourceId,
        string containerJson,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys,
        string associationType)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(containerJson);
            JsonElement root = document.RootElement;

            if (root.ValueKind is JsonValueKind.Array)
            {
                AddVirtualNetworkRuleSubnetRowsFromRulesArray(fromResourceId, root, rows, keys, associationType);

                return;
            }

            if (root.ValueKind is not JsonValueKind.Object)
            {
                return;
            }

            if (root.TryGetProperty("virtualNetworkRules", out JsonElement virtualNetworkRules)
                && virtualNetworkRules.ValueKind is JsonValueKind.Array)
            {
                AddVirtualNetworkRuleSubnetRowsFromRulesArray(fromResourceId, virtualNetworkRules, rows, keys, associationType);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddVirtualNetworkRuleSubnetRowsFromRulesArray(
        string fromResourceId,
        JsonElement rulesArray,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys,
        string associationType)
    {
        foreach (JsonElement rule in rulesArray.EnumerateArray())
        {
            string? subnetId = TryReadNestedArmId(rule, "id");

            if (string.IsNullOrWhiteSpace(subnetId))
            {
                subnetId = TryReadNestedArmId(rule, "virtualNetworkResourceId");
            }

            if (string.IsNullOrWhiteSpace(subnetId))
            {
                subnetId = TryReadNestedArmId(rule, "properties", "id");
            }

            if (string.IsNullOrWhiteSpace(subnetId))
            {
                subnetId = TryReadNestedArmId(rule, "properties", "virtualNetworkResourceId");
            }

            if (string.IsNullOrWhiteSpace(subnetId))
            {
                continue;
            }

            AddRow(rows, keys, fromResourceId, subnetId, associationType);
        }
    }

    private static void AddContainerRegistryKeyVaultAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.ContainerRegistry/registries", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AddCustomerManagedKeyVaultAssociationFromEncryptionJson(
            resource,
            rows,
            keys,
            AzureInventoryRelationshipAssociationTypes.ContainerRegistryToKeyVault);
    }

    private static void AddAppConfigurationKeyVaultAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.AppConfiguration/configurationStores", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AddCustomerManagedKeyVaultAssociationFromEncryptionJson(
            resource,
            rows,
            keys,
            AzureInventoryRelationshipAssociationTypes.AppConfigurationToKeyVault);
    }

    private static void AddCognitiveServicesKeyVaultAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.CognitiveServices/accounts", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AddCustomerManagedKeyVaultAssociationFromEncryptionJson(
            resource,
            rows,
            keys,
            AzureInventoryRelationshipAssociationTypes.CognitiveServicesToKeyVault);
    }

    private static void AddCustomerManagedKeyVaultAssociationFromEncryptionJson(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys,
        string associationType)
    {
        string? encryptionJson = TryReadProperty(resource.Properties, "encryption");

        if (string.IsNullOrWhiteSpace(encryptionJson))
        {
            return;
        }

        string? keyUri = TryReadKeyVaultUriFromEncryptionJson(encryptionJson);

        string? keyVaultId = TryInferKeyVaultArmIdFromUri(resource.ResourceId, keyUri);

        if (string.IsNullOrWhiteSpace(keyVaultId))
        {
            return;
        }

        AddRow(rows, keys, resource.ResourceId, keyVaultId, associationType);
    }

    private static string? TryReadKeyVaultUriFromEncryptionJson(string encryptionJson)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(encryptionJson);
            JsonElement root = document.RootElement;

            string? keyIdentifier = TryReadNestedArmId(root, "keyVaultProperties", "keyIdentifier");

            if (!string.IsNullOrWhiteSpace(keyIdentifier))
            {
                return keyIdentifier;
            }

            return TryReadNestedArmId(root, "keyVaultProperties", "keyVaultUri");
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static void AddCosmosAccountKeyVaultAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("databaseAccounts", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? keyUri = TryReadProperty(resource.Properties, "keyVaultKeyUri");

        string? keyVaultId = TryInferKeyVaultArmIdFromUri(resource.ResourceId, keyUri);

        if (string.IsNullOrWhiteSpace(keyVaultId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            keyVaultId,
            AzureInventoryRelationshipAssociationTypes.CosmosAccountToKeyVault);
    }

    private static void AddSynapseWorkspaceStorageAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Synapse/workspaces", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? defaultStorageJson = TryReadProperty(resource.Properties, "defaultDataLakeStorage");

        if (string.IsNullOrWhiteSpace(defaultStorageJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(defaultStorageJson);
            JsonElement root = document.RootElement;
            string? storageId = TryReadNestedArmId(root, "resourceId");

            if (string.IsNullOrWhiteSpace(storageId))
            {
                return;
            }

            AddRow(
                rows,
                keys,
                resource.ResourceId,
                storageId,
                AzureInventoryRelationshipAssociationTypes.SynapseWorkspaceToStorage);
        }
        catch (JsonException)
        {
        }
    }

    private static void AddMachineLearningWorkspaceLinkedResourceAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.MachineLearningServices/workspaces", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string propertyKey in new[] { "keyVault", "storageAccount", "applicationInsights" })
        {
            string? targetId = TryReadProperty(resource.Properties, propertyKey);

            if (string.IsNullOrWhiteSpace(targetId))
            {
                targetId = TryReadProperty(resource.Properties, $"{propertyKey}.id");
            }

            if (string.IsNullOrWhiteSpace(targetId))
            {
                continue;
            }

            AddRow(
                rows,
                keys,
                resource.ResourceId,
                targetId,
                AzureInventoryRelationshipAssociationTypes.MachineLearningWorkspaceToLinkedResource);
        }
    }

    private static void AddVirtualNetworkGatewayPublicIpAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("virtualNetworkGateways", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string publicIpId in ReadDelimitedIds(resource.Properties, "ipConfiguration.publicIPAddress.id"))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                publicIpId,
                AzureInventoryRelationshipAssociationTypes.VirtualNetworkGatewayToPublicIp);
        }
    }

    private static void AddFirewallVirtualHubAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("azureFirewalls", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? virtualHubId = TryReadProperty(resource.Properties, "virtualHub.id", "virtualHub");

        if (string.IsNullOrWhiteSpace(virtualHubId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            virtualHubId,
            AzureInventoryRelationshipAssociationTypes.FirewallToVirtualHub);
    }

    private static void AddHubConnectionRouteTableAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceId.Contains("/hubVirtualNetworkConnections/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? routingJson = TryReadProperty(resource.Properties, "routingConfiguration");

        if (string.IsNullOrWhiteSpace(routingJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(routingJson);
            JsonElement root = document.RootElement;
            string? routeTableId = TryReadNestedArmId(root, "associatedRouteTable", "id");

            if (string.IsNullOrWhiteSpace(routeTableId))
            {
                routeTableId = TryReadNestedArmId(root, "associatedRouteTable");
            }

            if (string.IsNullOrWhiteSpace(routeTableId))
            {
                return;
            }

            AddRow(
                rows,
                keys,
                resource.ResourceId,
                routeTableId,
                AzureInventoryRelationshipAssociationTypes.HubConnectionToRouteTable);
        }
        catch (JsonException)
        {
        }
    }

    private static void AddSqlFailoverGroupPartnerAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceId.Contains("/failoverGroups/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? partnersJson = TryReadProperty(resource.Properties, "partnerServers");

        if (string.IsNullOrWhiteSpace(partnersJson))
        {
            return;
        }

        string failoverGroupId = resource.ResourceId;
        int groupIndex = failoverGroupId.IndexOf("/failoverGroups/", StringComparison.OrdinalIgnoreCase);

        if (groupIndex > 0)
        {
            failoverGroupId = failoverGroupId[..groupIndex];
        }

        AddPartnerServerRowsFromJson(
            failoverGroupId,
            partnersJson,
            rows,
            keys,
            AzureInventoryRelationshipAssociationTypes.SqlFailoverGroupToPartner);
    }

    private static void AddServiceBusDisasterRecoveryPartnerAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceId.Contains("/disasterRecoveryConfigs/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string aliasId = resource.ResourceId;
        int configIndex = aliasId.IndexOf("/disasterRecoveryConfigs/", StringComparison.OrdinalIgnoreCase);

        if (configIndex > 0)
        {
            aliasId = aliasId[..configIndex];
        }

        if (!aliasId.Contains("/Microsoft.ServiceBus/namespaces/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? partnerNamespaceId = TryReadProperty(
            resource.Properties,
            "partnerNamespace.id",
            "partnerNamespace",
            "partnerArmResourceId");

        if (string.IsNullOrWhiteSpace(partnerNamespaceId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            aliasId,
            partnerNamespaceId,
            AzureInventoryRelationshipAssociationTypes.ServiceBusDisasterRecoveryToPartner);
    }

    private static void AddSearchSharedPrivateLinkAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceId.Contains("/sharedPrivateLinkResources/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? targetId = TryReadProperty(resource.Properties, "privateLinkResourceId.id", "privateLinkResourceId");

        if (string.IsNullOrWhiteSpace(targetId))
        {
            return;
        }

        string searchServiceId = resource.ResourceId;
        int resourceIndex = searchServiceId.IndexOf("/sharedPrivateLinkResources/", StringComparison.OrdinalIgnoreCase);

        if (resourceIndex > 0)
        {
            searchServiceId = searchServiceId[..resourceIndex];
        }

        AddRow(
            rows,
            keys,
            searchServiceId,
            targetId,
            AzureInventoryRelationshipAssociationTypes.SearchSharedPrivateLinkToTarget);
    }

    private static void AddVirtualWanHubAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Network/virtualWans", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? hubsJson = TryReadProperty(resource.Properties, "virtualHubs");

        if (string.IsNullOrWhiteSpace(hubsJson))
        {
            return;
        }

        AddArmIdRowsFromReferenceArrayJson(
            resource.ResourceId,
            hubsJson,
            rows,
            keys,
            AzureInventoryRelationshipAssociationTypes.VirtualWanToHub);
    }

    private static void AddVpnSiteVirtualWanAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Network/vpnSites", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? virtualWanId = TryReadProperty(resource.Properties, "virtualWan.id", "virtualWan");

        if (string.IsNullOrWhiteSpace(virtualWanId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            virtualWanId,
            AzureInventoryRelationshipAssociationTypes.VpnSiteToVirtualWan);
    }

    private static void AddAppServiceEnvironmentAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("hostingEnvironments", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? subnetId = TryReadProperty(resource.Properties, "vnetSubnetId", "virtualNetwork.id", "virtualNetwork");

        if (string.IsNullOrWhiteSpace(subnetId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            subnetId,
            AzureInventoryRelationshipAssociationTypes.AppServiceEnvironmentToSubnet);
    }

    private static void AddVmssLoadBalancerBackendPoolAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("virtualMachineScaleSets", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string poolId in ReadDelimitedIds(resource.Properties, "loadBalancerBackendAddressPool.id"))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                poolId,
                AzureInventoryRelationshipAssociationTypes.VmssToLoadBalancerBackendPool);
        }
    }

    private static void AddFrontDoorSecretKeyVaultAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("frontDoors", StringComparison.OrdinalIgnoreCase)
            && !resource.ResourceType.Contains("Microsoft.Cdn/profiles", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? secretsJson = TryReadProperty(resource.Properties, "secrets");

        if (string.IsNullOrWhiteSpace(secretsJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(secretsJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement secret in document.RootElement.EnumerateArray())
            {
                JsonElement properties = secret;

                if (secret.TryGetProperty("properties", out JsonElement nestedProperties)
                    && nestedProperties.ValueKind is JsonValueKind.Object)
                {
                    properties = nestedProperties;
                }

                string? secretUri = TryReadNestedArmId(properties, "secretSource");

                if (string.IsNullOrWhiteSpace(secretUri))
                {
                    secretUri = TryReadNestedArmId(properties, "keyVaultCertificate");
                }

                if (string.IsNullOrWhiteSpace(secretUri))
                {
                    secretUri = TryReadNestedArmId(properties, "parameters", "keyVaultCertificate");
                }

                string? keyVaultId = TryInferKeyVaultArmIdFromUri(resource.ResourceId, secretUri);

                if (string.IsNullOrWhiteSpace(keyVaultId))
                {
                    continue;
                }

                AddRow(
                    rows,
                    keys,
                    resource.ResourceId,
                    keyVaultId,
                    AzureInventoryRelationshipAssociationTypes.FrontDoorSecretToKeyVault);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddEventHubNamespaceClusterAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.EventHub/namespaces", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? clusterId = TryReadProperty(resource.Properties, "clusterArmId");

        if (string.IsNullOrWhiteSpace(clusterId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            clusterId,
            AzureInventoryRelationshipAssociationTypes.EventHubNamespaceToCluster);
    }

    private static void AddFlexibleServerSourceAndKeyVaultAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.DBforPostgreSQL/flexibleServers", StringComparison.OrdinalIgnoreCase)
            && !resource.ResourceType.Equals("Microsoft.DBforMySQL/flexibleServers", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? sourceServerId = TryReadProperty(resource.Properties, "sourceServerResourceId");

        if (!string.IsNullOrWhiteSpace(sourceServerId))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                sourceServerId,
                AzureInventoryRelationshipAssociationTypes.FlexibleServerToSourceServer);
        }

        string? encryptionJson = TryReadProperty(resource.Properties, "dataEncryption");

        if (string.IsNullOrWhiteSpace(encryptionJson))
        {
            return;
        }

        string? keyUri = TryReadFlexibleServerKeyVaultUriFromEncryptionJson(encryptionJson);
        string? keyVaultId = TryInferKeyVaultArmIdFromUri(resource.ResourceId, keyUri);

        if (string.IsNullOrWhiteSpace(keyVaultId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            keyVaultId,
            AzureInventoryRelationshipAssociationTypes.FlexibleServerToKeyVault);
    }

    private static string? TryReadFlexibleServerKeyVaultUriFromEncryptionJson(string encryptionJson)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(encryptionJson);
            JsonElement root = document.RootElement;

            string? uri = TryReadNestedArmId(root, "primaryKeyURI");

            if (!string.IsNullOrWhiteSpace(uri))
            {
                return uri;
            }

            uri = TryReadNestedArmId(root, "keyVaultKeyUri");

            if (!string.IsNullOrWhiteSpace(uri))
            {
                return uri;
            }

            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static void AddIotHubEndpointAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Devices/IotHubs", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? routingJson = TryReadProperty(resource.Properties, "routing");

        if (string.IsNullOrWhiteSpace(routingJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(routingJson);
            JsonElement root = document.RootElement;

            if (!root.TryGetProperty("endpoints", out JsonElement endpoints)
                || endpoints.ValueKind is not JsonValueKind.Object)
            {
                return;
            }

            AddIotHubEndpointRows(resource.ResourceId, endpoints, "serviceBusEndpoints", rows, keys);
            AddIotHubEndpointRows(resource.ResourceId, endpoints, "eventHubEndpoints", rows, keys);
            AddIotHubEndpointRows(resource.ResourceId, endpoints, "storageContainerEndpoints", rows, keys);
        }
        catch (JsonException)
        {
        }
    }

    private static void AddIotHubEndpointRows(
        string iotHubId,
        JsonElement endpoints,
        string endpointCollectionName,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!endpoints.TryGetProperty(endpointCollectionName, out JsonElement endpointArray)
            || endpointArray.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        foreach (JsonElement endpoint in endpointArray.EnumerateArray())
        {
            string? destinationId = TryReadNestedArmId(endpoint, "resourceId");

            if (string.IsNullOrWhiteSpace(destinationId))
            {
                destinationId = TryReadNestedArmId(endpoint, "connectionString");
            }

            if (string.IsNullOrWhiteSpace(destinationId) || !destinationId.StartsWith("/", StringComparison.Ordinal))
            {
                continue;
            }

            AddRow(
                rows,
                keys,
                iotHubId,
                destinationId.Trim(),
                AzureInventoryRelationshipAssociationTypes.IotHubEndpointToDestination);
        }
    }

    private static void AddManagedClusterLogAnalyticsAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("managedClusters", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? addonProfilesJson = TryReadProperty(resource.Properties, "addonProfiles");

        if (string.IsNullOrWhiteSpace(addonProfilesJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(addonProfilesJson);
            JsonElement root = document.RootElement;

            foreach (string profileName in new[] { "omsagent", "azureMonitor" })
            {
                if (!root.TryGetProperty(profileName, out JsonElement profile)
                    || profile.ValueKind is not JsonValueKind.Object)
                {
                    continue;
                }

                JsonElement config = profile;

                if (profile.TryGetProperty("config", out JsonElement nestedConfig)
                    && nestedConfig.ValueKind is JsonValueKind.Object)
                {
                    config = nestedConfig;
                }

                string? workspaceId = TryReadNestedArmId(config, "logAnalyticsWorkspaceResourceID");

                if (string.IsNullOrWhiteSpace(workspaceId))
                {
                    workspaceId = TryReadNestedArmId(config, "logAnalyticsWorkspaceResourceId");
                }

                if (string.IsNullOrWhiteSpace(workspaceId))
                {
                    continue;
                }

                AddRow(
                    rows,
                    keys,
                    resource.ResourceId,
                    workspaceId.Trim(),
                    AzureInventoryRelationshipAssociationTypes.ManagedClusterToLogAnalytics);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddAppServiceCertificateKeyVaultAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Web/certificates", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? keyVaultId = TryReadProperty(resource.Properties, "keyVaultId");

        if (string.IsNullOrWhiteSpace(keyVaultId))
        {
            string? secretId = TryReadProperty(resource.Properties, "keyVaultSecretName");

            keyVaultId = TryInferKeyVaultArmIdFromUri(resource.ResourceId, secretId);
        }

        if (string.IsNullOrWhiteSpace(keyVaultId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            keyVaultId,
            AzureInventoryRelationshipAssociationTypes.AppServiceCertificateToKeyVault);
    }

    private static void AddContainerAppKeyVaultAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.App/containerApps", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? configurationJson = TryReadProperty(resource.Properties, "configuration");

        if (string.IsNullOrWhiteSpace(configurationJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(configurationJson);

            if (!document.RootElement.TryGetProperty("secrets", out JsonElement secrets)
                || secrets.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement secret in secrets.EnumerateArray())
            {
                string? keyVaultUrl = TryReadNestedArmId(secret, "keyVaultUrl");

                string? keyVaultId = TryInferKeyVaultArmIdFromUri(resource.ResourceId, keyVaultUrl);

                if (string.IsNullOrWhiteSpace(keyVaultId))
                {
                    continue;
                }

                AddRow(
                    rows,
                    keys,
                    resource.ResourceId,
                    keyVaultId,
                    AzureInventoryRelationshipAssociationTypes.ContainerAppToKeyVault);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddBatchAccountStorageAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Batch/batchAccounts", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? autoStorageJson = TryReadProperty(resource.Properties, "autoStorage");

        if (string.IsNullOrWhiteSpace(autoStorageJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(autoStorageJson);
            string? storageId = TryReadNestedArmId(document.RootElement, "storageAccountId");

            if (string.IsNullOrWhiteSpace(storageId))
            {
                return;
            }

            AddRow(
                rows,
                keys,
                resource.ResourceId,
                storageId,
                AzureInventoryRelationshipAssociationTypes.BatchAccountToStorage);
        }
        catch (JsonException)
        {
        }
    }

    private static void AddApiManagementAdditionalLocationAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.ApiManagement/service", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? locationsJson = TryReadProperty(resource.Properties, "additionalLocations");

        if (string.IsNullOrWhiteSpace(locationsJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(locationsJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement location in document.RootElement.EnumerateArray())
            {
                JsonElement properties = location;

                if (location.TryGetProperty("properties", out JsonElement nestedProperties)
                    && nestedProperties.ValueKind is JsonValueKind.Object)
                {
                    properties = nestedProperties;
                }

                string? subnetId = TryReadNestedArmId(properties, "virtualNetworkConfiguration", "subnetResourceId");

                if (string.IsNullOrWhiteSpace(subnetId))
                {
                    subnetId = TryReadNestedArmId(location, "virtualNetworkConfiguration", "subnetResourceId");
                }

                if (string.IsNullOrWhiteSpace(subnetId))
                {
                    continue;
                }

                AddRow(
                    rows,
                    keys,
                    resource.ResourceId,
                    subnetId,
                    AzureInventoryRelationshipAssociationTypes.ApiManagementLocationToSubnet);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddNicBackendAttachmentAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("networkInterfaces", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string poolId in ReadDelimitedIds(resource.Properties, "loadBalancerBackendAddressPool.id"))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                poolId,
                AzureInventoryRelationshipAssociationTypes.NicToLoadBalancerBackendPool);
        }

        foreach (string poolId in ReadDelimitedIds(resource.Properties, "applicationGatewayBackendAddressPool.id"))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                poolId,
                AzureInventoryRelationshipAssociationTypes.NicToApplicationGatewayBackendPool);
        }

        foreach (string gatewayId in ReadDelimitedIds(resource.Properties, "gatewayLoadBalancer.id"))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                gatewayId,
                AzureInventoryRelationshipAssociationTypes.NicToGatewayLoadBalancer);
        }
    }

    private static void AddDiskDiskAccessAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Compute/disks", StringComparison.OrdinalIgnoreCase)
            && !resource.ResourceType.Equals("Microsoft.Compute/snapshots", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? diskAccessId = TryReadProperty(resource.Properties, "diskAccessId.id", "diskAccessId");

        if (string.IsNullOrWhiteSpace(diskAccessId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            diskAccessId,
            AzureInventoryRelationshipAssociationTypes.DiskToDiskAccess);
    }

    private static void AddRestorePointCollectionAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Compute/restorePointCollections", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? virtualMachineId = TryReadProperty(resource.Properties, "source.id", "source");

        if (string.IsNullOrWhiteSpace(virtualMachineId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            virtualMachineId,
            AzureInventoryRelationshipAssociationTypes.RestorePointCollectionToVirtualMachine);
    }

    private static void AddHostingPlanAppServiceEnvironmentAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("serverfarms", StringComparison.OrdinalIgnoreCase)
            && !resource.ResourceType.Contains("serverFarms", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? hostingEnvironmentId = TryReadProperty(
            resource.Properties,
            "hostingEnvironmentProfile.id",
            "hostingEnvironmentProfile");

        if (string.IsNullOrWhiteSpace(hostingEnvironmentId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            hostingEnvironmentId,
            AzureInventoryRelationshipAssociationTypes.HostingPlanToAppServiceEnvironment);
    }

    private static void AddDnsResolverVirtualNetworkAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Network/dnsResolvers", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? virtualNetworkId = TryReadProperty(resource.Properties, "virtualNetwork.id", "virtualNetwork");

        if (string.IsNullOrWhiteSpace(virtualNetworkId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            virtualNetworkId,
            AzureInventoryRelationshipAssociationTypes.DnsResolverToVirtualNetwork);
    }

    private static void AddDnsForwardingRulesetOutboundEndpointAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("dnsForwardingRulesets", StringComparison.OrdinalIgnoreCase)
            || resource.ResourceType.Contains("/virtualNetworkLinks", StringComparison.OrdinalIgnoreCase)
            || resource.ResourceType.Contains("/forwardingRules/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? outboundEndpointsJson = TryReadProperty(resource.Properties, "dnsResolverOutboundEndpoints");

        if (string.IsNullOrWhiteSpace(outboundEndpointsJson))
        {
            return;
        }

        AddArmIdRowsFromReferenceArrayJson(
            resource.ResourceId,
            outboundEndpointsJson,
            rows,
            keys,
            AzureInventoryRelationshipAssociationTypes.DnsForwardingRulesetToOutboundEndpoint);
    }

    private static void AddRoutingIntentNextHopAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceId.Contains("/routingIntent", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? routingPoliciesJson = TryReadProperty(resource.Properties, "routingPolicies");

        if (string.IsNullOrWhiteSpace(routingPoliciesJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(routingPoliciesJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            string hubId = resource.ResourceId;
            int intentIndex = hubId.IndexOf("/routingIntent", StringComparison.OrdinalIgnoreCase);

            if (intentIndex > 0)
            {
                hubId = hubId[..intentIndex];
            }

            foreach (JsonElement policy in document.RootElement.EnumerateArray())
            {
                string? nextHopId = TryReadNestedArmId(policy, "nextHop", "id");

                if (string.IsNullOrWhiteSpace(nextHopId))
                {
                    nextHopId = TryReadNestedArmId(policy, "nextHopResourceId");
                }

                if (string.IsNullOrWhiteSpace(nextHopId))
                {
                    nextHopId = TryReadNestedArmId(policy, "nextHop");
                }

                if (string.IsNullOrWhiteSpace(nextHopId))
                {
                    continue;
                }

                AddRow(
                    rows,
                    keys,
                    hubId,
                    nextHopId.Trim(),
                    AzureInventoryRelationshipAssociationTypes.RoutingIntentToNextHop);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddEventHubDisasterRecoveryPartnerAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceId.Contains("/disasterRecoveryConfigs/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string aliasId = resource.ResourceId;
        int configIndex = aliasId.IndexOf("/disasterRecoveryConfigs/", StringComparison.OrdinalIgnoreCase);

        if (configIndex > 0)
        {
            aliasId = aliasId[..configIndex];
        }

        if (!aliasId.Contains("/Microsoft.EventHub/namespaces/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? partnerNamespaceId = TryReadProperty(
            resource.Properties,
            "partnerNamespace.id",
            "partnerNamespace",
            "partnerArmResourceId");

        if (string.IsNullOrWhiteSpace(partnerNamespaceId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            aliasId,
            partnerNamespaceId,
            AzureInventoryRelationshipAssociationTypes.EventHubDisasterRecoveryToPartner);
    }

    private static void AddManagedClusterApplicationGatewayAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("managedClusters", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? addonProfilesJson = TryReadProperty(resource.Properties, "addonProfiles");

        if (string.IsNullOrWhiteSpace(addonProfilesJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(addonProfilesJson);

            if (!document.RootElement.TryGetProperty("ingressApplicationGateway", out JsonElement addon)
                || addon.ValueKind is not JsonValueKind.Object)
            {
                return;
            }

            JsonElement config = addon;

            if (addon.TryGetProperty("config", out JsonElement nestedConfig)
                && nestedConfig.ValueKind is JsonValueKind.Object)
            {
                config = nestedConfig;
            }

            string? applicationGatewayId = TryReadNestedArmId(config, "applicationGatewayId");

            if (string.IsNullOrWhiteSpace(applicationGatewayId))
            {
                applicationGatewayId = TryReadNestedArmId(config, "applicationGatewayResourceId");
            }

            if (string.IsNullOrWhiteSpace(applicationGatewayId))
            {
                return;
            }

            AddRow(
                rows,
                keys,
                resource.ResourceId,
                applicationGatewayId.Trim(),
                AzureInventoryRelationshipAssociationTypes.ManagedClusterToApplicationGateway);
        }
        catch (JsonException)
        {
        }
    }

    private static void AddResourceUserAssignedIdentityAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        string? identityJson = TryReadProperty(resource.Properties, "identity");

        if (string.IsNullOrWhiteSpace(identityJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(identityJson);
            JsonElement root = document.RootElement;

            if (!root.TryGetProperty("userAssignedIdentities", out JsonElement userAssignedIdentities)
                || userAssignedIdentities.ValueKind is not JsonValueKind.Object)
            {
                return;
            }

            foreach (JsonProperty identityProperty in userAssignedIdentities.EnumerateObject())
            {
                string identityId = identityProperty.Name.Trim();

                if (!identityId.StartsWith("/", StringComparison.Ordinal))
                {
                    continue;
                }

                AddRow(
                    rows,
                    keys,
                    resource.ResourceId,
                    identityId,
                    AzureInventoryRelationshipAssociationTypes.ResourceToUserAssignedIdentity);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddSqlReplicationLinkPartnerAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceId.Contains("/replicationLinks/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string linkId = resource.ResourceId;
        string? partnerDatabaseId = TryReadProperty(resource.Properties, "partnerDatabase.id", "partnerDatabase");
        string? partnerServerId = TryReadProperty(resource.Properties, "partnerServer.id", "partnerServer");
        string toResourceId = !string.IsNullOrWhiteSpace(partnerDatabaseId)
            ? partnerDatabaseId
            : partnerServerId ?? string.Empty;

        if (string.IsNullOrWhiteSpace(toResourceId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            linkId,
            toResourceId,
            AzureInventoryRelationshipAssociationTypes.SqlReplicationLinkToPartner);
    }

    private static void AddRedisLinkedServerAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceId.Contains("/linkedServers/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string linkedServerId = resource.ResourceId;
        int childIndex = linkedServerId.IndexOf("/linkedServers/", StringComparison.OrdinalIgnoreCase);
        string fromCacheId = childIndex > 0 ? linkedServerId[..childIndex] : linkedServerId;

        string? linkedRedisCacheId = TryReadProperty(
            resource.Properties,
            "linkedRedisCacheId",
            "linkedRedisCache.id");

        if (string.IsNullOrWhiteSpace(linkedRedisCacheId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            fromCacheId,
            linkedRedisCacheId,
            AzureInventoryRelationshipAssociationTypes.RedisToLinkedServer);
    }

    private static void AddApplicationInsightsWorkspaceAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Insights/components", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? workspaceId = TryReadProperty(resource.Properties, "WorkspaceResourceId");

        if (string.IsNullOrWhiteSpace(workspaceId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            workspaceId,
            AzureInventoryRelationshipAssociationTypes.ApplicationInsightsToWorkspace);
    }

    private static void AddDataCollectionRuleDestinationAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Insights/dataCollectionRules", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? destinationsJson = TryReadProperty(resource.Properties, "destinations");

        if (string.IsNullOrWhiteSpace(destinationsJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(destinationsJson);
            JsonElement root = document.RootElement;

            if (root.ValueKind is not JsonValueKind.Object)
            {
                return;
            }

            AddDataCollectionRuleDestinationRows(resource.ResourceId, root, "logAnalytics", rows, keys);
            AddDataCollectionRuleDestinationRows(resource.ResourceId, root, "azureMonitorMetrics", rows, keys);
            AddDataCollectionRuleDestinationRows(resource.ResourceId, root, "storageAccounts", rows, keys);
            AddDataCollectionRuleDestinationRows(resource.ResourceId, root, "eventHubs", rows, keys);
        }
        catch (JsonException)
        {
        }
    }

    private static void AddDataCollectionRuleDestinationRows(
        string ruleId,
        JsonElement destinationsRoot,
        string destinationCollectionName,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!destinationsRoot.TryGetProperty(destinationCollectionName, out JsonElement destinationArray)
            || destinationArray.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        foreach (JsonElement destination in destinationArray.EnumerateArray())
        {
            string? targetId = TryReadNestedArmId(destination, "workspaceResourceId");

            if (string.IsNullOrWhiteSpace(targetId))
            {
                targetId = TryReadNestedArmId(destination, "storageAccountResourceId");
            }

            if (string.IsNullOrWhiteSpace(targetId))
            {
                targetId = TryReadNestedArmId(destination, "eventHubResourceId");
            }

            if (string.IsNullOrWhiteSpace(targetId))
            {
                targetId = TryReadNestedArmId(destination, "resourceId");
            }

            if (string.IsNullOrWhiteSpace(targetId))
            {
                continue;
            }

            AddRow(
                rows,
                keys,
                ruleId,
                targetId.Trim(),
                AzureInventoryRelationshipAssociationTypes.DataCollectionRuleToDestination);
        }
    }

    private static void AddDatabricksAccessConnectorStorageAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("accessConnectors", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? storageAccountId = TryReadProperty(
            resource.Properties,
            "storageAccountResourceId",
            "targetResourceId",
            "externalResourceId");

        if (string.IsNullOrWhiteSpace(storageAccountId)
            || !storageAccountId.Contains("/Microsoft.Storage/storageAccounts/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            storageAccountId,
            AzureInventoryRelationshipAssociationTypes.DatabricksAccessConnectorToStorage);
    }

    private static void AddPartnerServerRowsFromJson(
        string fromResourceId,
        string partnersJson,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys,
        string associationType)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(partnersJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement partner in document.RootElement.EnumerateArray())
            {
                string? partnerId = TryReadNestedArmId(partner, "id");

                if (string.IsNullOrWhiteSpace(partnerId))
                {
                    partnerId = TryReadNestedArmId(partner, "properties", "id");
                }

                if (string.IsNullOrWhiteSpace(partnerId))
                {
                    continue;
                }

                AddRow(rows, keys, fromResourceId, partnerId, associationType);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddArmIdRowsFromReferenceArrayJson(
        string fromResourceId,
        string arrayJson,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys,
        string associationType)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(arrayJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement item in document.RootElement.EnumerateArray())
            {
                string? armId = TryReadNestedArmId(item, "id");

                if (string.IsNullOrWhiteSpace(armId))
                {
                    armId = TryReadNestedArmId(item, "properties", "id");
                }

                if (string.IsNullOrWhiteSpace(armId))
                {
                    continue;
                }

                AddRow(rows, keys, fromResourceId, armId, associationType);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddFrontendIpConfigurationAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys,
        string publicIpAssociationType,
        string? subnetAssociationType)
    {
        IReadOnlyDictionary<string, string> stringProperties = ToStringProperties(resource.Properties);

        foreach (string publicIpId in AzureInventoryPublicIpReferenceParser.Parse(stringProperties))
        {
            AddRow(rows, keys, resource.ResourceId, publicIpId, publicIpAssociationType);
        }

        string? frontendJson = TryReadProperty(resource.Properties, "frontendIPConfigurations");

        if (string.IsNullOrWhiteSpace(frontendJson) || string.IsNullOrWhiteSpace(subnetAssociationType))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(frontendJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement frontend in document.RootElement.EnumerateArray())
            {
                string? subnetId = TryReadNestedArmId(frontend, "properties", "subnet", "id");

                if (string.IsNullOrWhiteSpace(subnetId))
                {
                    subnetId = TryReadNestedArmId(frontend, "subnet", "id");
                }

                if (!string.IsNullOrWhiteSpace(subnetId))
                {
                    AddRow(rows, keys, resource.ResourceId, subnetId, subnetAssociationType);
                }
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddSqlServerVirtualNetworkRuleAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Sql/servers", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? rulesJson = TryReadProperty(resource.Properties, "virtualNetworkRules");

        if (string.IsNullOrWhiteSpace(rulesJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(rulesJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement rule in document.RootElement.EnumerateArray())
            {
                string? subnetId = TryReadNestedArmId(rule, "properties", "virtualNetworkSubnetId");

                if (string.IsNullOrWhiteSpace(subnetId))
                {
                    subnetId = TryReadNestedArmId(rule, "virtualNetworkSubnetId");
                }

                if (string.IsNullOrWhiteSpace(subnetId))
                {
                    continue;
                }

                AddRow(
                    rows,
                    keys,
                    resource.ResourceId,
                    subnetId,
                    AzureInventoryRelationshipAssociationTypes.SqlServerToVirtualNetworkRuleSubnet);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddVirtualNetworkDdosProtectionAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!AzureInventoryVnetPeeringParser.IsVirtualNetworkResourceType(resource.ResourceType)
            || resource.ResourceType.Contains("virtualNetworkLinks", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? planId = TryReadProperty(resource.Properties, "ddosProtectionPlan.id", "ddosProtectionPlan");

        if (string.IsNullOrWhiteSpace(planId))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            resource.ResourceId,
            planId,
            AzureInventoryRelationshipAssociationTypes.VirtualNetworkToDdosProtectionPlan);
    }

    private static void AddFlowLogAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("networkWatchers", StringComparison.OrdinalIgnoreCase)
            || !resource.ResourceType.Contains("/flowLogs", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? storageId = TryReadProperty(resource.Properties, "storageId.id", "storageId");

        if (!string.IsNullOrWhiteSpace(storageId))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                storageId,
                AzureInventoryRelationshipAssociationTypes.FlowLogToStorage);
        }

        string? targetResourceId = TryReadProperty(resource.Properties, "targetResourceId.id", "targetResourceId");

        if (!string.IsNullOrWhiteSpace(targetResourceId))
        {
            AddRow(
                rows,
                keys,
                resource.ResourceId,
                targetResourceId,
                AzureInventoryRelationshipAssociationTypes.FlowLogToTarget);
        }
    }

    private static void AddVirtualHubGatewayAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("virtualHubs/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? segment = TryReadVirtualHubParentId(resource.ResourceId, "/vpnGateways/");
        segment ??= TryReadVirtualHubParentId(resource.ResourceId, "/p2sVpnGateways/");
        segment ??= TryReadVirtualHubParentId(resource.ResourceId, "/expressRouteGateways/");

        if (string.IsNullOrWhiteSpace(segment))
        {
            return;
        }

        AddRow(
            rows,
            keys,
            segment,
            resource.ResourceId,
            AzureInventoryRelationshipAssociationTypes.VirtualHubToGateway);
    }

    private static string? TryReadVirtualHubParentId(string resourceId, string childSegment)
    {
        int childIndex = resourceId.IndexOf(childSegment, StringComparison.OrdinalIgnoreCase);

        if (childIndex <= 0)
        {
            return null;
        }

        return resourceId[..childIndex];
    }

    private static void AddExpressRouteGatewayConnectionAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("expressRouteGateways/", StringComparison.OrdinalIgnoreCase)
            || !resource.ResourceType.Contains("/expressRouteConnections/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? circuitId = TryReadProperty(resource.Properties, "expressRouteCircuitPeering.id");

        if (string.IsNullOrWhiteSpace(circuitId))
        {
            circuitId = TryReadProperty(resource.Properties, "expressRouteCircuit.id", "expressRouteCircuit");
        }

        if (string.IsNullOrWhiteSpace(circuitId))
        {
            return;
        }

        int connectionIndex = resource.ResourceId.IndexOf("/expressRouteConnections/", StringComparison.OrdinalIgnoreCase);

        if (connectionIndex <= 0)
        {
            return;
        }

        string gatewayId = resource.ResourceId[..connectionIndex];

        AddRow(
            rows,
            keys,
            gatewayId,
            circuitId,
            AzureInventoryRelationshipAssociationTypes.ExpressRouteGatewayConnectionToCircuit);
    }

    private static void AddDnsForwardingRuleAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("dnsForwardingRulesets", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string rulesetId = resource.ResourceId;
        int ruleIndex = rulesetId.IndexOf("/forwardingRules/", StringComparison.OrdinalIgnoreCase);

        if (ruleIndex > 0)
        {
            rulesetId = rulesetId[..ruleIndex];
            AddDnsForwardingRuleDestinationRows(resource.Properties, rulesetId, rows, keys);

            return;
        }

        string? forwardingRulesJson = TryReadProperty(resource.Properties, "forwardingRules");

        if (string.IsNullOrWhiteSpace(forwardingRulesJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(forwardingRulesJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement rule in document.RootElement.EnumerateArray())
            {
                AddDnsForwardingRuleDestinationFromElement(rule, rulesetId, rows, keys);
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddDnsForwardingRuleDestinationRows(
        IReadOnlyDictionary<string, object?>? properties,
        string rulesetId,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        string? targetDnsServersJson = TryReadProperty(properties, "targetDnsServers");

        if (string.IsNullOrWhiteSpace(targetDnsServersJson))
        {
            return;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(targetDnsServersJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement server in document.RootElement.EnumerateArray())
            {
                string? destination = ReadDnsForwardingTarget(server);

                if (!string.IsNullOrWhiteSpace(destination))
                {
                    AddRow(
                        rows,
                        keys,
                        rulesetId,
                        destination,
                        AzureInventoryRelationshipAssociationTypes.DnsForwardingRuleToDestination);
                }
            }
        }
        catch (JsonException)
        {
        }
    }

    private static void AddDnsForwardingRuleDestinationFromElement(
        JsonElement rule,
        string rulesetId,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!rule.TryGetProperty("properties", out JsonElement properties)
            || properties.ValueKind is not JsonValueKind.Object)
        {
            properties = rule;
        }

        if (!properties.TryGetProperty("targetDnsServers", out JsonElement servers)
            || servers.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        foreach (JsonElement server in servers.EnumerateArray())
        {
            string? destination = ReadDnsForwardingTarget(server);

            if (!string.IsNullOrWhiteSpace(destination))
            {
                AddRow(
                    rows,
                    keys,
                    rulesetId,
                    destination,
                    AzureInventoryRelationshipAssociationTypes.DnsForwardingRuleToDestination);
            }
        }
    }

    private static string? ReadDnsForwardingTarget(JsonElement server)
    {
        if (server.ValueKind is JsonValueKind.String)
        {
            return server.GetString()?.Trim();
        }

        if (server.ValueKind is JsonValueKind.Object
            && server.TryGetProperty("ipAddress", out JsonElement ipAddress)
            && ipAddress.ValueKind is JsonValueKind.String)
        {
            return ipAddress.GetString()?.Trim();
        }

        return null;
    }

    private static IReadOnlyDictionary<string, string> ToStringProperties(IReadOnlyDictionary<string, object?>? properties)
    {
        if (properties is null)
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        Dictionary<string, string> values = new(StringComparer.OrdinalIgnoreCase);

        foreach (KeyValuePair<string, object?> property in properties)
        {
            string? text = property.Value?.ToString();

            if (!string.IsNullOrWhiteSpace(text))
            {
                values[property.Key] = text;
            }
        }

        return values;
    }

    private static void AddRow(
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys,
        string fromResourceId,
        string toResourceId,
        string associationType,
        string? ruleName = null)
    {
        string key = $"{fromResourceId}|{associationType}|{toResourceId}|{ruleName}";

        if (!keys.Add(key))
        {
            return;
        }

        rows.Add(new HostedAzureArmNetworkAssociationRecord(
            fromResourceId,
            toResourceId,
            associationType,
            ruleName));
    }

    private static string? TryReadProperty(
        IReadOnlyDictionary<string, object?>? properties,
        params string[] propertyKeys)
    {
        if (properties is null)
        {
            return null;
        }

        foreach (string propertyKey in propertyKeys)
        {
            if (!properties.TryGetValue(propertyKey, out object? value) || value is null)
            {
                continue;
            }

            string? text = value.ToString();

            if (!string.IsNullOrWhiteSpace(text))
            {
                return text;
            }
        }

        return null;
    }

    private static string? TryResolveAssociatedResourceFromIpConfiguration(string ipConfigurationId)
    {
        string normalized = ipConfigurationId.Trim();
        int ipConfigurationsIndex = normalized.IndexOf("/ipConfigurations/", StringComparison.OrdinalIgnoreCase);

        if (ipConfigurationsIndex <= 0)
        {
            return null;
        }

        return normalized[..ipConfigurationsIndex];
    }
}
