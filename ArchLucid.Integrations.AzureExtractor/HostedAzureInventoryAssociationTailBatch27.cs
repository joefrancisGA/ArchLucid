using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

namespace ArchLucid.Integrations.AzureExtractor;

internal static partial class HostedAzureInventoryNetworkAssociationBuilder
{
    private static void AddAssociationTailBatch27(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        AddDiskSourceAssociations(resource, rows, keys);
        AddVmssProximityPlacementGroupAssociations(resource, rows, keys);
        AddVmDedicatedHostAssociations(resource, rows, keys);
        AddDedicatedHostHostGroupAssociations(resource, rows, keys);
        AddGalleryImageVersionSourceAssociations(resource, rows, keys);
        AddImageTemplateSourceAssociations(resource, rows, keys);
        AddPublicIpDdosProtectionPlanAssociations(resource, rows, keys);
        AddLoadBalancerOutboundRuleAssociations(resource, rows, keys);
        AddLoadBalancerInboundNatAssociations(resource, rows, keys);
        AddApplicationGatewayListenerFrontendAssociations(resource, rows, keys);
        AddExpressRoutePortCircuitAssociations(resource, rows, keys);
        AddConnectionMonitorEndpointAssociations(resource, rows, keys);
        AddPacketCaptureTargetAssociations(resource, rows, keys);
        AddNetworkGroupStaticMemberAssociations(resource, rows, keys);
        AddP2sVpnServerConfigurationAssociations(resource, rows, keys);
        AddSqlDatabaseElasticPoolAssociations(resource, rows, keys);
        AddSingleServerSubnetAssociations(resource, rows, keys);
        AddRedisEnterpriseSubnetAssociations(resource, rows, keys);
        AddSqlManagedInstancePrivateDnsZoneAssociations(resource, rows, keys);
        AddAdfIntegrationRuntimeSubnetAssociations(resource, rows, keys);
    }

    private static void AddDiskSourceAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Compute/disks", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? sourceId = FirstArmId(TryReadCreationDataSourceResourceId(TryReadProperty(resource.Properties, "creationData")));

        AddArmIdRow(rows, keys, resource.ResourceId, sourceId, AzureInventoryRelationshipAssociationTypes.DiskToSource);
    }

    private static void AddVmssProximityPlacementGroupAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("virtualMachineScaleSets", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? groupId = FirstArmId(TryReadProperty(resource.Properties, "proximityPlacementGroup.id", "proximityPlacementGroup"));

        AddArmIdRow(rows, keys, resource.ResourceId, groupId, AzureInventoryRelationshipAssociationTypes.VmssToProximityPlacementGroup);
    }

    private static void AddVmDedicatedHostAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("virtualMachines", StringComparison.OrdinalIgnoreCase)
            || resource.ResourceType.Contains("virtualMachineScaleSets", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? hostId = FirstArmId(TryReadProperty(resource.Properties, "host.id", "host"));

        AddArmIdRow(rows, keys, resource.ResourceId, hostId, AzureInventoryRelationshipAssociationTypes.VmToDedicatedHost);
    }

    private static void AddDedicatedHostHostGroupAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (resource.ResourceId.IndexOf("/hosts/", StringComparison.OrdinalIgnoreCase) < 0
            || resource.ResourceId.IndexOf("/hostGroups/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string hostGroupId = StripAtFirstMarker(resource.ResourceId, "/hosts/");

        AddArmIdRow(rows, keys, resource.ResourceId, hostGroupId, AzureInventoryRelationshipAssociationTypes.DedicatedHostToHostGroup);
    }

    private static void AddGalleryImageVersionSourceAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.Compute/galleries", StringComparison.OrdinalIgnoreCase)
            || resource.ResourceId.IndexOf("/versions/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string? sourceId = FirstArmId(TryReadJsonPath(TryReadProperty(resource.Properties, "storageProfile"), "source", "id"));

        AddArmIdRow(rows, keys, resource.ResourceId, sourceId, AzureInventoryRelationshipAssociationTypes.GalleryImageVersionToSource);
    }

    private static void AddImageTemplateSourceAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.VirtualMachineImages/imageTemplates", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? sourceId = FirstArmId(TryReadProperty(resource.Properties, "source.id", "source"));

        AddArmIdRow(rows, keys, resource.ResourceId, sourceId, AzureInventoryRelationshipAssociationTypes.ImageTemplateToSource);
    }

    private static void AddPublicIpDdosProtectionPlanAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("publicIPAddresses", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? planId = FirstArmId(TryReadJsonPath(TryReadProperty(resource.Properties, "ddosSettings"), "ddosProtectionPlan", "id"));

        AddArmIdRow(rows, keys, resource.ResourceId, planId, AzureInventoryRelationshipAssociationTypes.PublicIpToDdosProtectionPlan);
    }

    private static void AddLoadBalancerOutboundRuleAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("loadBalancers", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string poolId in ReadChildReferenceIds(TryReadProperty(resource.Properties, "outboundRules"), "backendAddressPool"))
        {
            AddArmIdRow(rows, keys, resource.ResourceId, poolId, AzureInventoryRelationshipAssociationTypes.LoadBalancerOutboundRuleToBackendPool);
        }
    }

    private static void AddLoadBalancerInboundNatAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("loadBalancers", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string frontendId in ReadChildReferenceIds(TryReadProperty(resource.Properties, "inboundNatRules"), "frontendIPConfiguration"))
        {
            AddArmIdRow(rows, keys, resource.ResourceId, frontendId, AzureInventoryRelationshipAssociationTypes.LoadBalancerInboundNatToFrontend);
        }
    }

    private static void AddApplicationGatewayListenerFrontendAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("applicationGateways", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string frontendId in ReadChildReferenceIds(TryReadProperty(resource.Properties, "httpListeners"), "frontendIPConfiguration"))
        {
            AddArmIdRow(rows, keys, resource.ResourceId, frontendId, AzureInventoryRelationshipAssociationTypes.ApplicationGatewayListenerToFrontend);
        }
    }

    private static void AddExpressRoutePortCircuitAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Network/expressRoutePorts", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string circuitId in ReadJsonArmIds(TryReadProperty(resource.Properties, "circuits")))
        {
            AddArmIdRow(rows, keys, resource.ResourceId, circuitId, AzureInventoryRelationshipAssociationTypes.ExpressRoutePortToCircuit);
        }
    }

    private static void AddConnectionMonitorEndpointAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (resource.ResourceId.IndexOf("/connectionMonitors/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        foreach (string endpointId in ReadJsonArmIds(TryReadProperty(resource.Properties, "endpoints"), "resourceId"))
        {
            AddArmIdRow(rows, keys, resource.ResourceId, endpointId, AzureInventoryRelationshipAssociationTypes.ConnectionMonitorToEndpoint);
        }
    }

    private static void AddPacketCaptureTargetAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (resource.ResourceId.IndexOf("/packetCaptures/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string? targetId = FirstArmId(TryReadProperty(resource.Properties, "target"));

        AddArmIdRow(rows, keys, resource.ResourceId, targetId, AzureInventoryRelationshipAssociationTypes.PacketCaptureToTarget);
    }

    private static void AddNetworkGroupStaticMemberAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (resource.ResourceId.IndexOf("/staticMembers/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        string? virtualNetworkId = FirstArmId(TryReadProperty(resource.Properties, "resourceId"));

        AddArmIdRow(
            rows,
            keys,
            resource.ResourceId,
            virtualNetworkId,
            AzureInventoryRelationshipAssociationTypes.NetworkGroupStaticMemberToVirtualNetwork);
    }

    private static void AddP2sVpnServerConfigurationAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("p2sVpnGateways", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? configurationId = FirstArmId(TryReadProperty(resource.Properties, "vpnServerConfiguration.id", "vpnServerConfiguration"));

        if (string.IsNullOrWhiteSpace(configurationId))
        {
            foreach (string nestedId in ReadChildReferenceIds(TryReadProperty(resource.Properties, "p2SConnectionConfigurations"), "vpnServerConfiguration"))
            {
                AddArmIdRow(
                    rows,
                    keys,
                    resource.ResourceId,
                    nestedId,
                    AzureInventoryRelationshipAssociationTypes.P2sVpnGatewayToVpnServerConfiguration);
            }

            return;
        }

        AddArmIdRow(
            rows,
            keys,
            resource.ResourceId,
            configurationId,
            AzureInventoryRelationshipAssociationTypes.P2sVpnGatewayToVpnServerConfiguration);
    }

    private static void AddSqlDatabaseElasticPoolAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.Sql/servers/databases", StringComparison.OrdinalIgnoreCase)
            || resource.ResourceId.IndexOf("/replicationLinks/", StringComparison.OrdinalIgnoreCase) >= 0
            || resource.ResourceId.IndexOf("/auditingSettings/", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return;
        }

        string? poolId = FirstArmId(TryReadProperty(resource.Properties, "elasticPoolId"));

        AddArmIdRow(rows, keys, resource.ResourceId, poolId, AzureInventoryRelationshipAssociationTypes.SqlDatabaseToElasticPool);
    }

    private static void AddSingleServerSubnetAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        bool singleServer = resource.ResourceType.Equals("Microsoft.DBforMySQL/servers", StringComparison.OrdinalIgnoreCase)
            || resource.ResourceType.Equals("Microsoft.DBforPostgreSQL/servers", StringComparison.OrdinalIgnoreCase)
            || resource.ResourceType.Equals("Microsoft.DBforMariaDB/servers", StringComparison.OrdinalIgnoreCase);
        bool vnetRule = resource.ResourceId.IndexOf("/virtualNetworkRules/", StringComparison.OrdinalIgnoreCase) >= 0
            && (resource.ResourceType.Contains("Microsoft.DBforMySQL/servers", StringComparison.OrdinalIgnoreCase)
                || resource.ResourceType.Contains("Microsoft.DBforPostgreSQL/servers", StringComparison.OrdinalIgnoreCase)
                || resource.ResourceType.Contains("Microsoft.DBforMariaDB/servers", StringComparison.OrdinalIgnoreCase))
            && !resource.ResourceType.Contains("flexibleServers", StringComparison.OrdinalIgnoreCase);

        if (!singleServer && !vnetRule)
        {
            return;
        }

        string? subnetId = FirstArmId(TryReadProperty(resource.Properties, "virtualNetworkSubnetId"));
        string fromId = vnetRule
            ? StripAtFirstMarker(resource.ResourceId, "/virtualNetworkRules/")
            : resource.ResourceId;

        AddArmIdRow(rows, keys, fromId, subnetId, AzureInventoryRelationshipAssociationTypes.SingleServerToSubnet);
    }

    private static void AddRedisEnterpriseSubnetAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Cache/redisEnterprise", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? subnetId = FirstArmId(TryReadProperty(resource.Properties, "subnetId"));

        AddArmIdRow(rows, keys, resource.ResourceId, subnetId, AzureInventoryRelationshipAssociationTypes.RedisEnterpriseToSubnet);
    }

    private static void AddSqlManagedInstancePrivateDnsZoneAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Equals("Microsoft.Sql/managedInstances", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? zoneId = FirstArmId(TryReadProperty(resource.Properties, "privateDnsZoneId"));

        AddArmIdRow(rows, keys, resource.ResourceId, zoneId, AzureInventoryRelationshipAssociationTypes.SqlManagedInstanceToPrivateDnsZone);
    }

    private static void AddAdfIntegrationRuntimeSubnetAssociations(
        HostedAzureArmResourceRecord resource,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        if (!resource.ResourceType.Contains("Microsoft.DataFactory/factories/integrationRuntimes", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string? typePropertiesJson = TryReadProperty(resource.Properties, "typeProperties");
        string? subnetId = FirstArmId(TryReadJsonPath(typePropertiesJson, "customerVirtualNetwork", "subnetId"));

        if (string.IsNullOrWhiteSpace(subnetId))
        {
            subnetId = FirstArmId(TryReadJsonPath(typePropertiesJson, "vNetProperties", "subnetId"));
        }

        AddArmIdRow(rows, keys, resource.ResourceId, subnetId, AzureInventoryRelationshipAssociationTypes.AdfIntegrationRuntimeToSubnet);
    }

    private static IEnumerable<string> ReadChildReferenceIds(string? json, string referencePropertyName)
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
            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                yield break;
            }

            foreach (JsonElement item in document.RootElement.EnumerateArray())
            {
                string? direct = FirstArmId(TryReadNestedArmId(item, referencePropertyName, "id"));

                if (string.IsNullOrWhiteSpace(direct))
                {
                    direct = FirstArmId(TryReadNestedArmId(item, "properties", referencePropertyName, "id"));
                }

                if (!string.IsNullOrWhiteSpace(direct))
                {
                    yield return direct;
                }
            }
        }
    }
}
