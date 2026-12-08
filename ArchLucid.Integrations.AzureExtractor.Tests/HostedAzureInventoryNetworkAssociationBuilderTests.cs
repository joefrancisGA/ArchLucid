using System.IO.Compression;
using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

using Xunit;

namespace ArchLucid.Integrations.AzureExtractor.Tests;

[Trait("Category", "Unit")]
public sealed class HostedAzureInventoryNetworkAssociationBuilderTests
{
    [Fact]
    public void BuildZip_network_associations_include_nic_subnet_and_public_ip_rows()
    {
        HostedAzureArmResourceRecord nic = new(
            ResourceType: "Microsoft.Network/networkInterfaces",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkInterfaces/nic1",
            Name: "nic1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["ipConfiguration.subnet.id"] =
                    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/default",
            });

        HostedAzureArmResourceRecord publicIp = new(
            ResourceType: "Microsoft.Network/publicIPAddresses",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/publicIPAddresses/pip1",
            Name: "pip1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["ipConfiguration.id"] =
                    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkInterfaces/nic1/ipConfigurations/ipconfig1",
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([nic, publicIp]);

        Assert.Equal(2, associations.Count);
        Assert.Contains(
            associations,
            row => row.AssociationType == "nicToSubnet"
                   && row.FromResourceId == nic.ResourceId);
        Assert.Contains(
            associations,
            row => row.AssociationType == "publicIpToNic"
                   && row.FromResourceId == publicIp.ResourceId);
    }

    [Fact]
    public void Build_public_ip_to_vmss_nic_association_strips_ip_configuration_suffix()
    {
        const string vmssNic =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachineScaleSets/aks/virtualMachines/0/networkInterfaces/aks-nic";
        HostedAzureArmResourceRecord publicIp = new(
            ResourceType: "Microsoft.Network/publicIPAddresses",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/publicIPAddresses/pip-aks",
            Name: "pip-aks",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["ipConfiguration.id"] = vmssNic + "/ipConfigurations/ipconfig1",
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([publicIp]);

        Assert.Contains(
            associations,
            row => row.AssociationType == "publicIpToNic"
                   && row.FromResourceId == publicIp.ResourceId
                   && row.ToResourceId == vmssNic);
    }

    [Fact]
    public void Build_emits_bastion_to_subnet_row()
    {
        HostedAzureArmResourceRecord bastion = new(
            ResourceType: "Microsoft.Network/bastionHosts",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/bastionHosts/bastion1",
            Name: "bastion1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["ipConfiguration.subnet.id"] =
                    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/AzureBastionSubnet",
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([bastion]);

        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.BastionToSubnet
                   && row.FromResourceId == bastion.ResourceId);
    }

    [Fact]
    public void Build_emits_vmss_to_subnet_row_with_vmss_association_type()
    {
        HostedAzureArmResourceRecord vmss = new(
            ResourceType: "Microsoft.Compute/virtualMachineScaleSets",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachineScaleSets/scale-set-1",
            Name: "scale-set-1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["ipConfiguration.subnet.id[0]"] =
                    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/default",
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([vmss]);

        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VmssToSubnet
                   && row.FromResourceId == vmss.ResourceId);
    }

    [Fact]
    public void Build_emits_vm_to_nic_and_two_nic_to_subnet_rows_for_multi_ipconfig_nic()
    {
        HostedAzureArmResourceRecord vm = new(
            ResourceType: "Microsoft.Compute/virtualMachines",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm1",
            Name: "vm1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["networkProfile.networkInterfaces[0]"] =
                    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkInterfaces/nic1",
                ["networkProfile.networkInterfaces[1]"] =
                    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkInterfaces/nic2",
            });

        HostedAzureArmResourceRecord nic = new(
            ResourceType: "Microsoft.Network/networkInterfaces",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkInterfaces/nic1",
            Name: "nic1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["ipConfiguration.subnet.id[0]"] =
                    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/a",
                ["ipConfiguration.subnet.id[1]"] =
                    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/b",
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([vm, nic]);

        Assert.Equal(4, associations.Count);
        Assert.Equal(2, associations.Count(row => row.AssociationType == "vmToNic"));
        Assert.Equal(2, associations.Count(row => row.AssociationType == "nicToSubnet"));
    }

    [Fact]
    public void Build_emits_pe_subnet_and_two_private_link_targets()
    {
        const string subnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/default";
        const string targetOne =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";
        const string targetTwo =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Sql/servers/sql1";

        HostedAzureArmResourceRecord privateEndpoint = new(
            ResourceType: "Microsoft.Network/privateEndpoints",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateEndpoints/pe1",
            Name: "pe1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["subnet.id"] = subnetId,
                ["privateLinkServiceId[0]"] = targetOne,
                ["privateLinkServiceId[1]"] = targetTwo,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([privateEndpoint]);

        Assert.Equal(3, associations.Count);
        Assert.Single(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.PeToSubnet);
        Assert.Equal(2, associations.Count(row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.PrivateEndpointTarget));
        Assert.Contains(associations, row => row.ToResourceId == targetOne);
        Assert.Contains(associations, row => row.ToResourceId == targetTwo);
    }

    [Fact]
    public void Build_emits_private_endpoint_to_nic_association()
    {
        HostedAzureArmResourceRecord privateEndpoint = new(
            ResourceType: "Microsoft.Network/privateEndpoints",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateEndpoints/pe1",
            Name: "pe1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["networkInterfaces[0]"] =
                    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkInterfaces/pe-nic",
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([privateEndpoint]);

        Assert.Single(associations);
        Assert.Equal("peToNic", associations[0].AssociationType);
        Assert.Contains("privateEndpoints/pe1", associations[0].FromResourceId, StringComparison.Ordinal);
        Assert.Contains("networkInterfaces/pe-nic", associations[0].ToResourceId, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_emits_private_dns_vnet_link_association()
    {
        HostedAzureArmResourceRecord link = new(
            ResourceType: "Microsoft.Network/privateDnsZones/virtualNetworkLinks",
            ResourceId:
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateDnsZones/zone1/virtualNetworkLinks/link1",
            Name: "link1",
            Location: "global",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["privateDnsZoneId"] =
                    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateDnsZones/zone1",
                ["virtualNetwork.id"] =
                    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1",
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([link]);

        Assert.Single(associations);
        Assert.Equal("privateDnsVnetLink", associations[0].AssociationType);
        Assert.Contains("privateDnsZones/zone1", associations[0].FromResourceId, StringComparison.Ordinal);
        Assert.Contains("virtualNetworks/vnet1", associations[0].ToResourceId, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildZip_omits_virtual_network_links_from_resources_json_but_keeps_associations()
    {
        HostedAzureArmResourceRecord storage = new(
            ResourceType: "Microsoft.Storage/storageAccounts",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1",
            Name: "sa1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>());

        HostedAzureArmResourceRecord link = new(
            ResourceType: "Microsoft.Network/privateDnsZones/virtualNetworkLinks",
            ResourceId:
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateDnsZones/zone1/virtualNetworkLinks/link1",
            Name: "link1",
            Location: "global",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["privateDnsZoneId"] =
                    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateDnsZones/zone1",
                ["virtualNetwork.id"] =
                    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1",
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([storage, link]);

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            [storage, link],
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            networkAssociations: associations.ToList());

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);

        using Stream resourcesStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.Resources)!.Open();
        using JsonDocument resourcesDocument = JsonDocument.Parse(resourcesStream);

        Assert.Equal(1, resourcesDocument.RootElement.GetArrayLength());
        Assert.Equal(
            "Microsoft.Storage/storageAccounts",
            resourcesDocument.RootElement[0].GetProperty("resourceType").GetString());

        using Stream manifestStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.Manifest)!.Open();
        using JsonDocument manifestDocument = JsonDocument.Parse(manifestStream);

        Assert.Equal(1, manifestDocument.RootElement.GetProperty("resourceCount").GetInt32());

        using Stream networkStream = archive.GetEntry(AzureExtractorPackageZipEntryNames.NetworkAssociations)!.Open();
        using JsonDocument networkDocument = JsonDocument.Parse(networkStream);

        Assert.Equal("privateDnsVnetLink", networkDocument.RootElement[0].GetProperty("associationType").GetString());
    }

    [Fact]
    public void BuildZip_writes_role_assignments_and_network_associations_entries()
    {
        HostedAzureArmRoleAssignmentRecord roleAssignment = new(
            Scope: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1",
            PrincipalId: "11111111-1111-1111-1111-111111111111",
            PrincipalType: "User",
            RoleDefinitionId:
            "/subscriptions/sub/providers/Microsoft.Authorization/roleDefinitions/b24988ac-6180-42a0-ab88-20f7382dd24c");

        HostedAzureArmNetworkAssociationRecord networkAssociation = new(
            FromResourceId:
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkInterfaces/nic1",
            ToResourceId:
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/default",
            AssociationType: "nicToSubnet");

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "11111111-1111-1111-1111-111111111111",
            [],
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-05-21T12:00:00Z"),
            entraGroupMemberships: null,
            roleAssignments: [roleAssignment],
            networkAssociations: [networkAssociation]);

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);

        ZipArchiveEntry? roleAssignmentsEntry = archive.GetEntry(AzureExtractorPackageZipEntryNames.RoleAssignments);
        ZipArchiveEntry? networkAssociationsEntry = archive.GetEntry(AzureExtractorPackageZipEntryNames.NetworkAssociations);

        Assert.NotNull(roleAssignmentsEntry);
        Assert.NotNull(networkAssociationsEntry);

        using Stream roleStream = roleAssignmentsEntry!.Open();
        using JsonDocument roleDocument = JsonDocument.Parse(roleStream);

        Assert.Equal(JsonValueKind.Array, roleDocument.RootElement.ValueKind);
        Assert.Equal(
            "11111111-1111-1111-1111-111111111111",
            roleDocument.RootElement[0].GetProperty("principalId").GetString());
        Assert.Equal("standing", roleDocument.RootElement[0].GetProperty("pimEligibilityKind").GetString());

        using Stream networkStream = networkAssociationsEntry!.Open();
        using JsonDocument networkDocument = JsonDocument.Parse(networkStream);

        Assert.Equal("nicToSubnet", networkDocument.RootElement[0].GetProperty("associationType").GetString());
    }

    [Fact]
    public void Build_emits_vnet_peering_when_subnets_json_is_missing()
    {
        HostedAzureArmResourceRecord vnet = new(
            ResourceType: "Microsoft.Network/virtualNetworks",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet-a",
            Name: "vnet-a",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["virtualNetworkPeerings"] = """
                    [{"name":"peer-to-b","properties":{"remoteVirtualNetwork":{"id":"/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet-b"}}}]
                    """,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([vnet]);

        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VnetPeering
                   && row.FromResourceId == vnet.ResourceId
                   && row.ToResourceId.Contains("virtualNetworks/vnet-b", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Build_emits_vnet_peering_from_peering_child_resource()
    {
        HostedAzureArmResourceRecord peering = new(
            ResourceType: "Microsoft.Network/virtualNetworks/virtualNetworkPeerings",
            ResourceId:
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet-a/virtualNetworkPeerings/peer-to-b",
            Name: "peer-to-b",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["remoteVirtualNetwork.id"] =
                    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet-b",
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([peering]);

        Assert.Single(associations);
        Assert.Equal(AzureInventoryRelationshipAssociationTypes.VnetPeering, associations[0].AssociationType);
        Assert.Contains("virtualNetworks/vnet-a", associations[0].FromResourceId, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("virtualNetworks/vnet-b", associations[0].ToResourceId, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Build_skips_peering_child_without_remote_vnet_id()
    {
        HostedAzureArmResourceRecord peering = new(
            ResourceType: "Microsoft.Network/virtualNetworks/virtualNetworkPeerings",
            ResourceId:
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet-a/virtualNetworkPeerings/peer-to-b",
            Name: "peer-to-b",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>());

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([peering]);

        Assert.Empty(associations);
    }

    [Fact]
    public void Build_emits_nat_gateway_to_subnet_association()
    {
        HostedAzureArmResourceRecord natGateway = new(
            ResourceType: "Microsoft.Network/natGateways",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/natGateways/nat1",
            Name: "nat1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["subnets"] =
                    """
                    [
                      {
                        "id": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/default"
                      }
                    ]
                    """,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([natGateway]);

        Assert.Single(associations);
        Assert.Equal(AzureInventoryRelationshipAssociationTypes.NatGatewayToSubnet, associations[0].AssociationType);
    }

    [Fact]
    public void Build_does_not_fall_back_to_pipe_delimited_companion_when_indexed_slots_are_empty()
    {
        const string nicAt2 =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkInterfaces/nic-2";
        const string nicAt10 =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkInterfaces/nic-10";
        HostedAzureArmResourceRecord vm = new(
            ResourceType: "Microsoft.Compute/virtualMachines",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm1",
            Name: "vm1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["networkProfile.networkInterfaces[2]"] = string.Empty,
                ["networkProfile.networkInterfaces[10]"] = "   ",
                ["networkProfile.networkInterfaces"] = $"{nicAt2}|{nicAt10}",
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([vm]);

        Assert.DoesNotContain(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VmToNic);
    }

    [Fact]
    public void Build_ignores_pipe_delimited_network_interface_companion_when_indexed_ids_exist()
    {
        const string nicAt2 =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkInterfaces/nic-2";
        const string nicAt10 =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkInterfaces/nic-10";
        HostedAzureArmResourceRecord vm = new(
            ResourceType: "Microsoft.Compute/virtualMachines",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm1",
            Name: "vm1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["networkProfile.networkInterfaces[2]"] = nicAt2,
                ["networkProfile.networkInterfaces[10]"] = nicAt10,
                ["networkProfile.networkInterfaces"] = $"{nicAt2}|{nicAt10}",
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([vm]);

        Assert.Equal(2, associations.Count(row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VmToNic));
        Assert.DoesNotContain(associations, row => row.ToResourceId.Contains('|', StringComparison.Ordinal));
    }

    [Fact]
    public void Build_ignores_private_link_service_id_property_key_prefix_collisions()
    {
        const string targetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";
        HostedAzureArmResourceRecord privateEndpoint = new(
            ResourceType: "Microsoft.Network/privateEndpoints",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateEndpoints/pe1",
            Name: "pe1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["privateLinkServiceId[0]"] = targetId,
                ["privateLinkServiceIdNotes"] = "not-an-arm-id",
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([privateEndpoint]);

        Assert.Single(associations);
        Assert.Equal(AzureInventoryRelationshipAssociationTypes.PrivateEndpointTarget, associations[0].AssociationType);
        Assert.Equal(targetId, associations[0].ToResourceId);
    }

    [Fact]
    public void Build_emits_private_endpoint_dns_zone_group_association()
    {
        HostedAzureArmResourceRecord privateEndpoint = new(
            ResourceType: "Microsoft.Network/privateEndpoints",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateEndpoints/pe1",
            Name: "pe1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["privateDnsZoneGroups"] =
                    """
                    [
                      {
                        "properties": {
                          "privateDnsZoneConfigs": [
                            {
                              "properties": {
                                "privateDnsZoneId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateDnsZones/privatelink.blob.core.windows.net"
                              }
                            }
                          ]
                        }
                      }
                    ]
                    """,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([privateEndpoint]);

        Assert.Single(associations);
        Assert.Equal(AzureInventoryRelationshipAssociationTypes.PeDnsZoneGroup, associations[0].AssociationType);
    }

    [Fact]
    public void Build_emits_private_endpoint_dns_zone_association_from_custom_dns_configs()
    {
        HostedAzureArmResourceRecord privateEndpoint = new(
            ResourceType: "Microsoft.Network/privateEndpoints",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateEndpoints/pe1",
            Name: "pe1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["customDnsConfigs"] =
                    """
                    [
                      {
                        "properties": {
                          "privateDnsZoneId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateDnsZones/privatelink.database.windows.net"
                        }
                      }
                    ]
                    """,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([privateEndpoint]);

        Assert.Single(associations);
        Assert.Equal(AzureInventoryRelationshipAssociationTypes.PeDnsZoneGroup, associations[0].AssociationType);
    }

    [Fact]
    public void Build_emits_container_app_to_environment_association()
    {
        const string environmentId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.App/managedEnvironments/env1";

        HostedAzureArmResourceRecord containerApp = new(
            ResourceType: "Microsoft.App/containerApps",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.App/containerApps/app1",
            Name: "app1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["managedEnvironmentId"] = environmentId,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([containerApp]);

        Assert.Single(associations);
        Assert.Equal(AzureInventoryRelationshipAssociationTypes.ContainerAppToEnv, associations[0].AssociationType);
        Assert.Equal(environmentId, associations[0].ToResourceId);
    }

    [Fact]
    public void Build_emits_databricks_workspace_to_subnet_association()
    {
        const string vnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1";
        const string subnetId = $"{vnetId}/subnets/private-subnet";

        HostedAzureArmResourceRecord workspace = new(
            ResourceType: "Microsoft.Databricks/workspaces",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Databricks/workspaces/dbx1",
            Name: "dbx1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["parameters.customVirtualNetworkId"] = vnetId,
                ["parameters.customPrivateSubnetName"] = "private-subnet",
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([workspace]);

        Assert.Single(associations);
        Assert.Equal(
            AzureInventoryRelationshipAssociationTypes.DatabricksWorkspaceToSubnet,
            associations[0].AssociationType);
        Assert.Equal(subnetId, associations[0].ToResourceId);
    }

    [Fact]
    public void Build_emits_network_security_perimeter_to_resource_association()
    {
        const string perimeterId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkSecurityPerimeters/databricks-nsp";
        const string storageId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";
        const string associationId = $"{perimeterId}/resourceAssociations/storage-1";

        HostedAzureArmResourceRecord association = new(
            ResourceType: "Microsoft.Network/networkSecurityPerimeters/resourceAssociations",
            ResourceId: associationId,
            Name: "storage-1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["privateLinkResource.id"] = storageId,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([association]);

        Assert.Single(associations);
        Assert.Equal(
            AzureInventoryRelationshipAssociationTypes.NetworkSecurityPerimeterToResource,
            associations[0].AssociationType);
        Assert.Equal(perimeterId, associations[0].FromResourceId);
        Assert.Equal(storageId, associations[0].ToResourceId);
    }

    [Fact]
    public void Build_emits_network_security_perimeter_to_resource_from_resource_id_member()
    {
        const string perimeterId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkSecurityPerimeters/databricks-nsp";
        const string storageId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";
        const string associationId = $"{perimeterId}/resourceAssociations/storage-1";

        HostedAzureArmResourceRecord association = new(
            ResourceType: "Microsoft.Network/networkSecurityPerimeters/resourceAssociations",
            ResourceId: associationId,
            Name: "storage-1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["resource.id"] = storageId,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([association]);

        Assert.Single(associations);
        Assert.Equal(storageId, associations[0].ToResourceId);
    }

    [Fact]
    public void Build_emits_subnet_service_endpoint_policy_association()
    {
        const string vnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1";
        const string subnetId = $"{vnetId}/subnets/data";
        const string policyId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/serviceEndpointPolicies/sepol1";
        const string subnetsJson = $$"""
            [
              {
                "name": "data",
                "id": "{{subnetId}}",
                "properties": {
                  "serviceEndpointPolicies": [ { "id": "{{policyId}}" } ]
                }
              }
            ]
            """;

        HostedAzureArmResourceRecord vnet = new(
            ResourceType: "Microsoft.Network/virtualNetworks",
            ResourceId: vnetId,
            Name: "vnet1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["subnets"] = subnetsJson,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([vnet]);

        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SubnetToServiceEndpointPolicy
                   && row.FromResourceId == subnetId
                   && row.ToResourceId == policyId);
    }

    [Fact]
    public void Build_emits_databricks_nsg_association_from_parameters()
    {
        const string workspaceId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Databricks/workspaces/dbx1";
        const string nsgId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkSecurityGroups/dbx-nsg";

        HostedAzureArmResourceRecord workspace = new(
            ResourceType: "Microsoft.Databricks/workspaces",
            ResourceId: workspaceId,
            Name: "dbx1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["parameters.customNsgId"] = nsgId,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([workspace]);

        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DatabricksWorkspaceToNsg
                   && row.ToResourceId == nsgId);
    }

    [Fact]
    public void Build_emits_ampls_embedded_scoped_resource_associations()
    {
        const string scopeId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Insights/privateLinkScopes/pls1";
        const string componentId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Insights/components/app1";
        const string scopedResourcesJson = $$"""
            [
              {
                "properties": {
                  "linkedResourceId": "{{componentId}}"
                }
              }
            ]
            """;

        HostedAzureArmResourceRecord scope = new(
            ResourceType: "Microsoft.Insights/privateLinkScopes",
            ResourceId: scopeId,
            Name: "pls1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["scopedResources"] = scopedResourcesJson,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([scope]);

        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.MonitorPrivateLinkScopeToScopedResource
                   && row.FromResourceId == scopeId
                   && row.ToResourceId == componentId);
    }

    [Fact]
    public void Build_emits_batch21_gateway_route_des_route_filter_and_traffic_manager_associations()
    {
        const string gatewayId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworkGateways/vpngw1";
        const string gatewaySubnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/GatewaySubnet";
        const string firewallId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/azureFirewalls/fw1";
        const string bastionId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/bastionHosts/bastion1";
        const string publicIpId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/publicIPAddresses/pip1";
        const string prefixId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/publicIPPrefixes/prefix1";
        const string routeTableId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/routeTables/rt1";
        const string nsgId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkSecurityGroups/nsg1";
        const string asgId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/applicationSecurityGroups/asg1";
        const string keyVaultId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.KeyVault/vaults/kv1";
        const string desId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/diskEncryptionSets/des1";
        const string profileId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/trafficmanagerprofiles/tm1";
        const string peeringId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/expressRouteCircuits/er1/peerings/AzurePrivatePeering";
        const string routeFilterId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/routeFilters/rf1";
        const string routesJson = """
            [
              {
                "name": "to-fw",
                "properties": { "nextHopIpAddress": "10.0.1.4" }
              }
            ]
            """;
        const string securityRulesJson = $$"""
            [
              {
                "name": "allow-asg",
                "properties": {
                  "destinationApplicationSecurityGroups": [ { "id": "{{asgId}}" } ]
                }
              }
            ]
            """;

        HostedAzureArmResourceRecord[] resources =
        [
            new(
                ResourceType: "Microsoft.Network/virtualNetworkGateways",
                ResourceId: gatewayId,
                Name: "vpngw1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["ipConfiguration.subnet.id"] = gatewaySubnetId }),
            new(
                ResourceType: "Microsoft.Network/azureFirewalls",
                ResourceId: firewallId,
                Name: "fw1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["ipConfiguration.publicIPAddress.id[0]"] = publicIpId }),
            new(
                ResourceType: "Microsoft.Network/bastionHosts",
                ResourceId: bastionId,
                Name: "bastion1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["ipConfiguration.publicIPAddress.id[0]"] = publicIpId }),
            new(
                ResourceType: "Microsoft.Network/publicIPAddresses",
                ResourceId: publicIpId,
                Name: "pip1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["publicIPPrefix.id"] = prefixId }),
            new(
                ResourceType: "Microsoft.Network/routeTables",
                ResourceId: routeTableId,
                Name: "rt1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["routes"] = routesJson }),
            new(
                ResourceType: "Microsoft.Network/networkSecurityGroups",
                ResourceId: nsgId,
                Name: "nsg1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["securityRules"] = securityRulesJson }),
            new(
                ResourceType: "Microsoft.Compute/diskEncryptionSets",
                ResourceId: desId,
                Name: "des1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["sourceVault.id"] = keyVaultId }),
            new(
                ResourceType: "Microsoft.Network/trafficmanagerprofiles/endpoints/ep1",
                ResourceId: $"{profileId}/endpoints/ep1",
                Name: "ep1",
                Location: "global",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["target"] = "app.example.com" }),
            new(
                ResourceType: "Microsoft.Network/expressRouteCircuits/peerings",
                ResourceId: peeringId,
                Name: "AzurePrivatePeering",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["routeFilter.id"] = routeFilterId }),
        ];

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build(resources);

        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VirtualNetworkGatewayToSubnet);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.FirewallToPublicIp);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.BastionToPublicIp);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.PublicIpToPublicIpPrefix);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.RouteToNextHop);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.NsgRuleToApplicationSecurityGroup);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DiskEncryptionSetToKeyVault);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.TrafficManagerToEndpoint);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ExpressRoutePeeringToRouteFilter);
    }

    [Fact]
    public void Build_emits_batch22_cmk_router_vpn_eventgrid_nat_synapse_hubroute_agw_associations()
    {
        const string subscriptionId = "00000000-0000-0000-0000-000000000001";
        const string keyVaultId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.KeyVault/vaults/kv1";
        const string sqlServerId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Sql/servers/sql1";
        const string encryptionProtectorId = $"{sqlServerId}/encryptionProtector/current";
        const string storageId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/st1";
        const string routerId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/virtualRouters/vr1";
        const string routerSubnetId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/RouterSubnet";
        const string vpnConnectionId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/vpnGateways/vpngw1/vpnConnections/conn1";
        const string vpnSiteId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/vpnSites/site1";
        const string systemTopicId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.EventGrid/systemTopics/topic1";
        const string eventSourceId = storageId;
        const string vnetId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1";
        const string subnetId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/data";
        const string natGatewayId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/natGateways/nat1";
        const string synapseWorkspaceId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Synapse/workspaces/syn1";
        const string synapseMpeId =
            $"{synapseWorkspaceId}/managedPrivateEndpoints/mpe1";
        const string synapseTargetId = sqlServerId;
        const string hubRouteTableId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/virtualHubs/hub1/hubRouteTables/default";
        const string applicationGatewayId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/applicationGateways/agw1";
        const string hubRoutesJson = """
            [
              {
                "name": "default-route",
                "properties": { "nextHop": "10.0.0.4" }
              }
            ]
            """;
        const string sslCertificatesJson = $$"""
            [
              {
                "properties": {
                  "keyVaultSecretId": "https://kv1.vault.azure.net/secrets/cert1"
                }
              }
            ]
            """;
        const string subnetsJson = $$"""
            [
              {
                "id": "{{subnetId}}",
                "properties": {
                  "natGateway": { "id": "{{natGatewayId}}" }
                }
              }
            ]
            """;

        HostedAzureArmResourceRecord[] resources =
        [
            new(
                ResourceType: "Microsoft.Sql/servers/encryptionProtector",
                ResourceId: encryptionProtectorId,
                Name: "current",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?>
                {
                    ["serverKeyType"] = "AzureKeyVault",
                    ["uri"] = "https://kv1.vault.azure.net/keys/sql-tde-key",
                }),
            new(
                ResourceType: "Microsoft.Storage/storageAccounts",
                ResourceId: storageId,
                Name: "st1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?>
                {
                    ["encryption.keyVaultProperties.keyVaultUri"] = "https://kv1.vault.azure.net/",
                }),
            new(
                ResourceType: "Microsoft.Network/virtualRouters",
                ResourceId: routerId,
                Name: "vr1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["ipConfiguration.subnet.id"] = routerSubnetId }),
            new(
                ResourceType: "Microsoft.Network/vpnConnections",
                ResourceId: vpnConnectionId,
                Name: "conn1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["remoteVpnSite.id"] = vpnSiteId }),
            new(
                ResourceType: "Microsoft.EventGrid/systemTopics",
                ResourceId: systemTopicId,
                Name: "topic1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["source"] = eventSourceId }),
            new(
                ResourceType: "Microsoft.Network/virtualNetworks",
                ResourceId: vnetId,
                Name: "vnet1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["subnets"] = subnetsJson }),
            new(
                ResourceType: "Microsoft.Synapse/workspaces/managedPrivateEndpoints",
                ResourceId: synapseMpeId,
                Name: "mpe1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["privateLinkResourceId"] = synapseTargetId }),
            new(
                ResourceType: "Microsoft.Network/virtualHubs/hubRouteTables",
                ResourceId: hubRouteTableId,
                Name: "default",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["routes"] = hubRoutesJson }),
            new(
                ResourceType: "Microsoft.Network/applicationGateways",
                ResourceId: applicationGatewayId,
                Name: "agw1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["sslCertificates"] = sslCertificatesJson }),
        ];

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build(resources);

        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SqlEncryptionProtectorToKeyVault
                   && row.FromResourceId == sqlServerId
                   && row.ToResourceId == keyVaultId);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.StorageAccountToKeyVault
                   && row.ToResourceId == keyVaultId);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VirtualRouterToSubnet
                   && row.ToResourceId == routerSubnetId);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VpnConnectionToVpnSite
                   && row.ToResourceId == vpnSiteId);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.EventGridSystemTopicToSource
                   && row.ToResourceId == eventSourceId);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SubnetToNatGateway
                   && row.FromResourceId == subnetId
                   && row.ToResourceId == natGatewayId);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SynapseManagedPrivateEndpointToTarget
                   && row.FromResourceId == synapseWorkspaceId
                   && row.ToResourceId == synapseTargetId);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.HubRouteToNextHop
                   && row.FromResourceId == hubRouteTableId
                   && row.ToResourceId == "10.0.0.4");
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ApplicationGatewayToKeyVault
                   && row.ToResourceId == keyVaultId);
    }

    [Fact]
    public void Build_emits_batch23_plan_subnet_disk_cmk_and_hub_associations()
    {
        const string subscriptionId = "00000000-0000-0000-0000-000000000002";
        const string keyVaultId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.KeyVault/vaults/kv1";
        const string planId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Web/serverfarms/plan1";
        const string siteId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Web/sites/app1";
        const string aksSubnetId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/aks";
        const string aksId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.ContainerService/managedClusters/aks1";
        const string caeSubnetId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/cae";
        const string caeId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.App/managedEnvironments/env1";
        const string vmId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm1";
        const string osDiskId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Compute/disks/os1";
        const string dataDiskId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Compute/disks/data1";
        const string desId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Compute/diskEncryptionSets/des1";
        const string snapshotId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Compute/snapshots/snap1";
        const string storageId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/st1";
        const string ruleSubnetId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/storage";
        const string cosmosId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.DocumentDB/databaseAccounts/cosmos1";
        const string sbId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.ServiceBus/namespaces/sb1";
        const string acrId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.ContainerRegistry/registries/acr1";
        const string synapseId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Synapse/workspaces/syn1";
        const string mlId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.MachineLearningServices/workspaces/ml1";
        const string pipId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/publicIPAddresses/pip1";
        const string vpngwId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/virtualNetworkGateways/gw1";
        const string hubId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/virtualHubs/hub1";
        const string fwId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/azureFirewalls/fw1";
        const string hubConnId =
            $"{hubId}/hubVirtualNetworkConnections/conn1";
        const string routeTableId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/virtualHubs/hub1/hubRouteTables/rt1";
        const string networkAclsJson = $$"""
            {
              "virtualNetworkRules": [ { "id": "{{ruleSubnetId}}" } ]
            }
            """;
        const string virtualNetworkRulesJson = $$"""
            [ { "id": "{{ruleSubnetId}}" } ]
            """;
        const string networkRuleSetsJson = $$"""
            {
              "virtualNetworkRules": [ { "id": "{{ruleSubnetId}}" } ]
            }
            """;
        const string encryptionJson = $$"""
            {
              "keyVaultProperties": {
                "keyIdentifier": "https://kv1.vault.azure.net/keys/key1"
              }
            }
            """;
        const string diskEncryptionJson = $$"""
            { "diskEncryptionSetId": "{{desId}}" }
            """;
        const string creationDataJson = $$"""
            { "sourceResourceId": "{{osDiskId}}" }
            """;
        const string dataDisksJson = $$"""
            [ { "managedDisk": { "id": "{{dataDiskId}}" } } ]
            """;
        const string defaultDataLakeJson = $$"""
            { "resourceId": "{{storageId}}" }
            """;
        const string routingConfigurationJson = $$"""
            { "associatedRouteTable": { "id": "{{routeTableId}}" } }
            """;
        const string agentPoolsJson = $$"""
            [ { "vnetSubnetID": "{{aksSubnetId}}" } ]
            """;

        HostedAzureArmResourceRecord[] resources =
        [
            new(
                ResourceType: "Microsoft.Web/sites",
                ResourceId: siteId,
                Name: "app1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["serverFarmId"] = planId }),
            new(
                ResourceType: "Microsoft.ContainerService/managedClusters",
                ResourceId: aksId,
                Name: "aks1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["agentPoolProfiles"] = agentPoolsJson }),
            new(
                ResourceType: "Microsoft.App/managedEnvironments",
                ResourceId: caeId,
                Name: "env1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?>
                {
                    ["vnetConfiguration.infrastructureSubnetId"] = caeSubnetId,
                }),
            new(
                ResourceType: "Microsoft.Compute/virtualMachines",
                ResourceId: vmId,
                Name: "vm1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?>
                {
                    ["storageProfile.osDisk.managedDisk.id"] = osDiskId,
                    ["dataDisks"] = dataDisksJson,
                }),
            new(
                ResourceType: "Microsoft.Compute/disks",
                ResourceId: osDiskId,
                Name: "os1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["encryption"] = diskEncryptionJson }),
            new(
                ResourceType: "Microsoft.Compute/snapshots",
                ResourceId: snapshotId,
                Name: "snap1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["creationData"] = creationDataJson }),
            new(
                ResourceType: "Microsoft.Storage/storageAccounts",
                ResourceId: storageId,
                Name: "st1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["networkAcls"] = networkAclsJson }),
            new(
                ResourceType: "Microsoft.KeyVault/vaults",
                ResourceId: keyVaultId,
                Name: "kv1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["networkAcls"] = networkAclsJson }),
            new(
                ResourceType: "Microsoft.DocumentDB/databaseAccounts",
                ResourceId: cosmosId,
                Name: "cosmos1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?>
                {
                    ["virtualNetworkRules"] = virtualNetworkRulesJson,
                    ["keyVaultKeyUri"] = "https://kv1.vault.azure.net/keys/cosmos-key",
                }),
            new(
                ResourceType: "Microsoft.CognitiveServices/accounts",
                ResourceId: $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/cog1",
                Name: "cog1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?>
                {
                    ["networkAcls"] = networkAclsJson,
                    ["encryption"] = encryptionJson,
                }),
            new(
                ResourceType: "Microsoft.ServiceBus/namespaces",
                ResourceId: sbId,
                Name: "sb1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["networkRuleSets"] = networkRuleSetsJson }),
            new(
                ResourceType: "Microsoft.ContainerRegistry/registries",
                ResourceId: acrId,
                Name: "acr1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["encryption"] = encryptionJson }),
            new(
                ResourceType: "Microsoft.AppConfiguration/configurationStores",
                ResourceId: $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.AppConfiguration/configurationStores/appconfig1",
                Name: "appconfig1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["encryption"] = encryptionJson }),
            new(
                ResourceType: "Microsoft.Synapse/workspaces",
                ResourceId: synapseId,
                Name: "syn1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["defaultDataLakeStorage"] = defaultDataLakeJson }),
            new(
                ResourceType: "Microsoft.MachineLearningServices/workspaces",
                ResourceId: mlId,
                Name: "ml1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?>
                {
                    ["keyVault"] = keyVaultId,
                    ["storageAccount"] = storageId,
                }),
            new(
                ResourceType: "Microsoft.Network/virtualNetworkGateways",
                ResourceId: vpngwId,
                Name: "gw1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?>
                {
                    ["ipConfiguration.publicIPAddress.id[0]"] = pipId,
                }),
            new(
                ResourceType: "Microsoft.Network/azureFirewalls",
                ResourceId: fwId,
                Name: "fw1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["virtualHub.id"] = hubId }),
            new(
                ResourceType: "Microsoft.Network/virtualHubs/hubVirtualNetworkConnections",
                ResourceId: hubConnId,
                Name: "conn1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["routingConfiguration"] = routingConfigurationJson }),
        ];

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build(resources);

        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.AppServiceToHostingPlan && row.ToResourceId == planId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ManagedClusterToSubnet && row.ToResourceId == aksSubnetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ContainerAppEnvironmentToSubnet && row.ToResourceId == caeSubnetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VmToManagedDisk && row.ToResourceId == dataDiskId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DiskToDiskEncryptionSet && row.ToResourceId == desId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SnapshotToSource && row.ToResourceId == osDiskId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.StorageAccountToVirtualNetworkRuleSubnet && row.ToResourceId == ruleSubnetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.KeyVaultToVirtualNetworkRuleSubnet && row.ToResourceId == ruleSubnetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.CosmosToVirtualNetworkRuleSubnet && row.ToResourceId == ruleSubnetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.CognitiveServicesToVirtualNetworkRuleSubnet && row.ToResourceId == ruleSubnetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.MessagingNamespaceToVirtualNetworkRuleSubnet && row.ToResourceId == ruleSubnetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ContainerRegistryToKeyVault && row.ToResourceId == keyVaultId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.AppConfigurationToKeyVault && row.ToResourceId == keyVaultId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.CognitiveServicesToKeyVault && row.ToResourceId == keyVaultId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.CosmosAccountToKeyVault && row.ToResourceId == keyVaultId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SynapseWorkspaceToStorage && row.ToResourceId == storageId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.MachineLearningWorkspaceToLinkedResource && row.ToResourceId == keyVaultId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VirtualNetworkGatewayToPublicIp && row.ToResourceId == pipId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.FirewallToVirtualHub && row.ToResourceId == hubId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.HubConnectionToRouteTable && row.ToResourceId == routeTableId);
    }

    [Fact]
    public void BuildDiagnosticSettingAssociations_emits_storage_workspace_and_event_hub_rows()
    {
        const string targetId =
            "/subscriptions/00000000-0000-0000-0000-000000000003/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/st1";
        const string storageId =
            "/subscriptions/00000000-0000-0000-0000-000000000003/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/diag";
        const string workspaceId =
            "/subscriptions/00000000-0000-0000-0000-000000000003/resourceGroups/rg/providers/Microsoft.OperationalInsights/workspaces/law";
        const string eventHubRuleId =
            "/subscriptions/00000000-0000-0000-0000-000000000003/resourceGroups/rg/providers/Microsoft.EventHub/namespaces/eh1/authorizationRules/send";

        HostedAzureArmDiagnosticSettingRecord[] settings =
        [
            new(targetId, "diag1", workspaceId, storageId, eventHubRuleId),
        ];

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.BuildDiagnosticSettingAssociations(settings);

        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DiagnosticSettingToStorage && row.ToResourceId == storageId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DiagnosticSettingToWorkspace && row.ToResourceId == workspaceId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DiagnosticSettingToEventHub && row.ToResourceId == eventHubRuleId);
    }

    [Fact]
    public void Build_emits_batch29_monitor_backup_and_governance_associations()
    {
        const string subscriptionId = "00000000-0000-0000-0000-000000000008";
        string Arm(string rest) => $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/{rest}";
        string vaultId = Arm("Microsoft.KeyVault/vaults/kv1");
        string logicAppId = Arm("Microsoft.Logic/workflows/wf1");
        string functionId = Arm("Microsoft.Web/sites/func1");
        string automationId = Arm("Microsoft.Automation/automationAccounts/aa1");
        string actionGroupId = Arm("Microsoft.Insights/actionGroups/ag1");
        string vmId = Arm("Microsoft.Compute/virtualMachines/vm1");
        string workspaceId = Arm("Microsoft.OperationalInsights/workspaces/law1");
        string endpointId = Arm("Microsoft.Insights/dataCollectionEndpoints/dce1");
        string storageId = Arm("Microsoft.Storage/storageAccounts/audit");
        string configurationId = Arm("Microsoft.Maintenance/maintenanceConfigurations/cfg1");
        string policyId = Arm("Microsoft.DataProtection/backupVaults/bv1/backupPolicies/pol1");
        string eventHubId = Arm("Microsoft.EventHub/namespaces/eh1");
        string insightsId = Arm("Microsoft.Insights/components/ai1");
        string storeId = Arm("Microsoft.AppConfiguration/configurationStores/appcs1");
        string scopeId = $"/subscriptions/{subscriptionId}";
        string assignmentId = $"{scopeId}/providers/Microsoft.Authorization/policyAssignments/assign1";
        string recordScopeId = $"/subscriptions/{subscriptionId}/resourceGroups/rg";
        string recordAssignmentId = $"{recordScopeId}/providers/Microsoft.Authorization/policyAssignments/assign2";
        string logicReceivers = $$"""[ { "resourceId": "{{logicAppId}}" } ]""";
        string functionReceivers = $$"""[ { "functionAppResourceId": "{{functionId}}" } ]""";
        string automationReceivers = $$"""[ { "automationAccountId": "{{automationId}}" } ]""";
        string alertActions = $$"""{ "actionGroups": [ { "actionGroupId": "{{actionGroupId}}" } ] }""";
        string alertScopes = $$"""[ "{{vmId}}" ]""";
        string queryActions = $$"""{ "actionGroups": [ "{{actionGroupId}}" ] }""";
        string querySource = $$"""{ "dataSourceId": "{{workspaceId}}" }""";
        string queryScopes = $$"""[ "{{workspaceId}}", "{{vmId}}" ]""";
        string destination = $$"""{ "resourceId": "{{storageId}}" }""";
        string processingScopes = $$"""[ "{{vmId}}" ]""";
        string policyInfo = $$"""{ "policyId": "{{policyId}}" }""";
        string keyVault = """{ "secretIdentifier": "https://kv1.vault.azure.net/secrets/cert" }""";
        string maintenanceId = $"{vmId}/providers/Microsoft.Maintenance/configurationAssignments/assign1";
        string exportId = $"{workspaceId}/dataExports/export1";
        string replicaId = $"{storeId}/replicas/rep1";

        HostedAzureArmResourceRecord[] resources =
        [
            new("Microsoft.ApiManagement/service/certificates", Arm("Microsoft.ApiManagement/service/apim1/certificates/cert1"), "cert1", "eastus", null, null, new Dictionary<string, object?> { ["keyVault"] = keyVault }),
            new("Microsoft.Insights/actionGroups", Arm("Microsoft.Insights/actionGroups/ag1"), "ag1", "eastus", null, null, new Dictionary<string, object?> { ["logicAppReceivers"] = logicReceivers, ["azureFunctionReceivers"] = functionReceivers, ["automationRunbookReceivers"] = automationReceivers }),
            new("Microsoft.Insights/activityLogAlerts", Arm("Microsoft.Insights/activityLogAlerts/ala1"), "ala1", "eastus", null, null, new Dictionary<string, object?> { ["actions"] = alertActions, ["scopes"] = alertScopes }),
            new("Microsoft.Insights/scheduledQueryRules", Arm("Microsoft.Insights/scheduledQueryRules/sqr1"), "sqr1", "eastus", null, null, new Dictionary<string, object?> { ["actions"] = queryActions, ["source"] = querySource, ["scopes"] = queryScopes }),
            new("Microsoft.Insights/dataCollectionRules", Arm("Microsoft.Insights/dataCollectionRules/dcr1"), "dcr1", "eastus", null, null, new Dictionary<string, object?> { ["dataCollectionEndpointId"] = endpointId }),
            new("Microsoft.OperationalInsights/workspaces/dataExports", exportId, "export1", "eastus", null, null, new Dictionary<string, object?> { ["destination"] = destination }),
            new("Microsoft.AlertsManagement/alertProcessingRules", Arm("Microsoft.AlertsManagement/alertProcessingRules/apr1"), "apr1", "eastus", null, null, new Dictionary<string, object?> { ["scopes"] = processingScopes }),
            new("Microsoft.Maintenance/configurationAssignments", maintenanceId, "assign1", "eastus", null, null, new Dictionary<string, object?> { ["maintenanceConfigurationId"] = configurationId }),
            new("Microsoft.DataProtection/backupVaults/backupInstances", Arm("Microsoft.DataProtection/backupVaults/bv1/backupInstances/bi1"), "bi1", "eastus", null, null, new Dictionary<string, object?> { ["policyInfo"] = policyInfo }),
            new("Microsoft.StorageSync/storageSyncServices/syncGroups/cloudEndpoints", Arm("Microsoft.StorageSync/storageSyncServices/ss1/syncGroups/sg1/cloudEndpoints/ce1"), "ce1", "eastus", null, null, new Dictionary<string, object?> { ["storageAccountResourceId"] = storageId }),
            new("Microsoft.Sql/servers/vulnerabilityAssessments", Arm("Microsoft.Sql/servers/sql1/vulnerabilityAssessments/default"), "default", "eastus", null, null, new Dictionary<string, object?> { ["storageContainerPath"] = "https://audit.blob.core.windows.net/vulnerability-assessment" }),
            new("Microsoft.Authorization/policyAssignments", assignmentId, "assign1", "eastus", null, null, new Dictionary<string, object?> { ["scope"] = scopeId }),
            new("Microsoft.AppConfiguration/configurationStores/replicas", replicaId, "rep1", "eastus", null, null, new Dictionary<string, object?>()),
            new("Microsoft.DigitalTwins/digitalTwinsInstances/endpoints", Arm("Microsoft.DigitalTwins/digitalTwinsInstances/dt1/endpoints/eh"), "eh", "eastus", null, null, new Dictionary<string, object?> { ["eventHubResourceId"] = eventHubId }),
            new("Microsoft.BotService/botServices", Arm("Microsoft.BotService/botServices/bot1"), "bot1", "eastus", null, null, new Dictionary<string, object?> { ["applicationInsightsResourceId"] = insightsId }),
        ];

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build(resources);
        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> policyRows =
            HostedAzureInventoryNetworkAssociationBuilder.BuildPolicyAssignmentScopeAssociations(
            [
                new HostedAzureArmPolicyAssignmentRecord(recordScopeId, Arm("Microsoft.Authorization/policyDefinitions/def1"), "assign2", recordAssignmentId),
            ]);

        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ApimCertificateToKeyVault && row.ToResourceId == vaultId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ActionGroupToArmReceiver && row.ToResourceId == logicAppId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ActionGroupToArmReceiver && row.ToResourceId == functionId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ActionGroupToArmReceiver && row.ToResourceId == automationId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ActivityLogAlertToActionGroup && row.ToResourceId == actionGroupId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ActivityLogAlertToScope && row.ToResourceId == vmId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ScheduledQueryRuleToActionGroup && row.ToResourceId == actionGroupId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ScheduledQueryRuleToWorkspace && row.ToResourceId == workspaceId);
        Assert.DoesNotContain(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ScheduledQueryRuleToWorkspace && row.ToResourceId == vmId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DataCollectionRuleToEndpoint && row.ToResourceId == endpointId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.LogAnalyticsDataExportToDestination && row.FromResourceId == workspaceId && row.ToResourceId == storageId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.AlertProcessingRuleToScope && row.ToResourceId == vmId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.MaintenanceAssignmentToConfiguration && row.FromResourceId == vmId && row.ToResourceId == configurationId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.BackupInstanceToPolicy && row.ToResourceId == policyId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.StorageSyncCloudEndpointToStorage && row.ToResourceId == storageId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SqlVulnerabilityAssessmentToStorage && row.ToResourceId == storageId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.PolicyAssignmentToScope && row.FromResourceId == assignmentId && row.ToResourceId == scopeId);
        Assert.Contains(policyRows, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.PolicyAssignmentToScope && row.FromResourceId == recordAssignmentId && row.ToResourceId == recordScopeId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.AppConfigurationReplicaToStore && row.ToResourceId == storeId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DigitalTwinsToEventHub && row.ToResourceId == eventHubId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.BotServiceToApplicationInsights && row.ToResourceId == insightsId);
    }

    [Fact]
    public void Build_emits_batch28_data_platform_and_edge_associations()
    {
        const string subscriptionId = "00000000-0000-0000-0000-000000000007";
        string Arm(string rest) => $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/{rest}";
        string subnetId = Arm("Microsoft.Network/virtualNetworks/vnet1/subnets/s1");
        string storageId = Arm("Microsoft.Storage/storageAccounts/store1");
        string eventHubId = Arm("Microsoft.EventHub/namespaces/eh1");
        string iotHubId = Arm("Microsoft.Devices/IotHubs/hub1");
        string builtHubId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Devices/IotHubs/hub2";
        string connectorId = Arm("Microsoft.Databricks/accessConnectors/ac1");
        string computeId = Arm("Microsoft.MachineLearningServices/workspaces/ws1/computes/cpu");
        string vaultId = Arm("Microsoft.KeyVault/vaults/kv1");
        string integrationAccountId = Arm("Microsoft.Logic/integrationAccounts/ia1");
        string relayId = Arm("Microsoft.Relay/namespaces/relay1/hybridConnections/hc1");
        string runtimeSubnetId = Arm("Microsoft.Network/virtualNetworks/vnet1/subnets/runtime");
        string appSubnetId = Arm("Microsoft.Network/virtualNetworks/vnet1/subnets/apps");
        string privateLinkId = Arm("Microsoft.Network/privateLinkServices/pls1");
        string originGroupId = Arm("Microsoft.Cdn/profiles/afd1/originGroups/og1");
        string workspaceId = Arm("Microsoft.OperationalInsights/workspaces/law1");
        string functionId = Arm("Microsoft.Web/sites/func1");
        const string customerId = "11111111-2222-3333-4444-555555555555";
        string typeProperties = $$"""{ "computeProperties": { "customerVirtualNetwork": { "subnetId": "{{subnetId}}" } } }""";
        string computeProfile = $$"""{ "roles": [ { "virtualNetworkProfile": { "subnet": "{{subnetId}}" } } ] }""";
        string storageProfile = $$"""{ "storageaccounts": [ { "resourceId": "{{storageId}}" } ] }""";
        string outputDatasource = $$"""{ "properties": { "resourceId": "{{storageId}}" } }""";
        string inputDatasource = $$"""{ "properties": { "eventHubResourceId": "{{eventHubId}}" } }""";
        string managedResources = $$"""{ "storageAccount": "{{storageId}}", "eventHubNamespace": "{{eventHubId}}" }""";
        string iotHubs = $$"""[ { "resourceId": "{{iotHubId}}" }, { "subscriptionId": "{{subscriptionId}}", "resourceGroup": "rg", "name": "hub2" } ]""";
        string keyVaultProperties = """{ "keyUri": "https://kv1.vault.azure.net/keys/k" }""";
        string networkProfile = $$"""{ "serviceRuntimeSubnetId": "{{runtimeSubnetId}}", "appSubnetId": "{{appSubnetId}}" }""";
        string privateLink = $$"""{ "privateLink": { "id": "{{privateLinkId}}" } }""";

        HostedAzureArmResourceRecord[] resources =
        [
            new("Microsoft.Synapse/workspaces/integrationRuntimes", Arm("Microsoft.Synapse/workspaces/syn1/integrationRuntimes/ir1"), "ir1", "eastus", null, null, new Dictionary<string, object?> { ["typeProperties"] = typeProperties }),
            new("Microsoft.HDInsight/clusters", Arm("Microsoft.HDInsight/clusters/hdi1"), "hdi1", "eastus", null, null, new Dictionary<string, object?> { ["computeProfile"] = computeProfile, ["storageProfile"] = storageProfile }),
            new("Microsoft.StreamAnalytics/streamingjobs/outputs", Arm("Microsoft.StreamAnalytics/streamingjobs/job1/outputs/out1"), "out1", "eastus", null, null, new Dictionary<string, object?> { ["datasource"] = outputDatasource }),
            new("Microsoft.StreamAnalytics/streamingjobs/inputs", Arm("Microsoft.StreamAnalytics/streamingjobs/job1/inputs/in1"), "in1", "eastus", null, null, new Dictionary<string, object?> { ["datasource"] = inputDatasource }),
            new("Microsoft.Purview/accounts", Arm("Microsoft.Purview/accounts/pv1"), "pv1", "eastus", null, null, new Dictionary<string, object?> { ["managedResources"] = managedResources }),
            new("Microsoft.Devices/provisioningServices", Arm("Microsoft.Devices/provisioningServices/dps1"), "dps1", "eastus", null, null, new Dictionary<string, object?> { ["iotHubs"] = iotHubs }),
            new("Microsoft.Databricks/workspaces", Arm("Microsoft.Databricks/workspaces/dbw1"), "dbw1", "eastus", null, null, new Dictionary<string, object?> { ["accessConnector.id"] = connectorId }),
            new("Microsoft.MachineLearningServices/workspaces/onlineEndpoints", Arm("Microsoft.MachineLearningServices/workspaces/ws1/onlineEndpoints/ep1"), "ep1", "eastus", null, null, new Dictionary<string, object?> { ["compute"] = computeId }),
            new("Microsoft.Storage/storageAccounts/encryptionScopes", Arm("Microsoft.Storage/storageAccounts/store1/encryptionScopes/scope1"), "scope1", "eastus", null, null, new Dictionary<string, object?> { ["keyVaultProperties"] = keyVaultProperties }),
            new("Microsoft.Logic/workflows", Arm("Microsoft.Logic/workflows/wf1"), "wf1", "eastus", null, null, new Dictionary<string, object?> { ["integrationAccount.id"] = integrationAccountId }),
            new("Microsoft.Web/sites/hybridConnectionNamespaces/relays", Arm("Microsoft.Web/sites/app1/hybridConnectionNamespaces/relay1/relays/hc1"), "hc1", "eastus", null, null, new Dictionary<string, object?> { ["relayArmUri"] = relayId }),
            new("Microsoft.AppPlatform/Spring", Arm("Microsoft.AppPlatform/Spring/spring1"), "spring1", "eastus", null, null, new Dictionary<string, object?> { ["networkProfile"] = networkProfile }),
            new("Microsoft.ServiceFabric/managedClusters", Arm("Microsoft.ServiceFabric/managedClusters/sf1"), "sf1", "eastus", null, null, new Dictionary<string, object?> { ["subnetId"] = subnetId }),
            new("Microsoft.OperationalInsights/workspaces", workspaceId, "law1", "eastus", null, null, new Dictionary<string, object?> { ["customerId"] = customerId }),
            new("Microsoft.App/managedEnvironments", Arm("Microsoft.App/managedEnvironments/env1"), "env1", "eastus", null, null, new Dictionary<string, object?> { ["appLogsConfiguration.logAnalyticsConfiguration.customerId"] = customerId }),
            new("Microsoft.Cdn/profiles/originGroups/origins", Arm("Microsoft.Cdn/profiles/afd1/originGroups/og1/origins/origin1"), "origin1", "eastus", null, null, new Dictionary<string, object?> { ["sharedPrivateLinkResource"] = privateLink }),
            new("Microsoft.Cdn/profiles/afdEndpoints/routes", Arm("Microsoft.Cdn/profiles/afd1/afdEndpoints/ep1/routes/route1"), "route1", "eastus", null, null, new Dictionary<string, object?> { ["originGroup.id"] = originGroupId }),
            new("Microsoft.ApiManagement/service/backends", Arm("Microsoft.ApiManagement/service/apim1/backends/be1"), "be1", "eastus", null, null, new Dictionary<string, object?> { ["resourceId"] = functionId }),
        ];

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build(resources);

        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SynapseIntegrationRuntimeToSubnet && row.ToResourceId == subnetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.HdInsightToSubnet && row.ToResourceId == subnetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.HdInsightToStorage && row.ToResourceId == storageId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.StreamAnalyticsOutputToTarget && row.ToResourceId == storageId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.StreamAnalyticsInputToSource && row.ToResourceId == eventHubId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.PurviewToStorage && row.ToResourceId == storageId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.PurviewToEventHub && row.ToResourceId == eventHubId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ProvisioningServiceToIotHub && row.ToResourceId == iotHubId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ProvisioningServiceToIotHub && row.ToResourceId == builtHubId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DatabricksWorkspaceToAccessConnector && row.ToResourceId == connectorId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.MlOnlineEndpointToCompute && row.ToResourceId == computeId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.EncryptionScopeToKeyVault && row.ToResourceId == vaultId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.LogicWorkflowToIntegrationAccount && row.ToResourceId == integrationAccountId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.HybridConnectionToRelay && row.ToResourceId == relayId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SpringToRuntimeSubnet && row.ToResourceId == runtimeSubnetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SpringToAppSubnet && row.ToResourceId == appSubnetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ServiceFabricToSubnet && row.ToResourceId == subnetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ContainerAppEnvironmentToLogAnalytics && row.ToResourceId == workspaceId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.FrontDoorOriginToPrivateLink && row.ToResourceId == privateLinkId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.AfdRouteToOriginGroup && row.ToResourceId == originGroupId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ApimBackendToResource && row.ToResourceId == functionId);
    }

    [Fact]
    public void Build_emits_batch27_compute_network_and_data_associations()
    {
        const string subscriptionId = "00000000-0000-0000-0000-000000000006";
        string Arm(string rest) => $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/{rest}";
        string diskId = Arm("Microsoft.Compute/disks/disk1");
        string sourceDiskId = Arm("Microsoft.Compute/disks/source");
        string vmssId = Arm("Microsoft.Compute/virtualMachineScaleSets/vmss1");
        string ppgId = Arm("Microsoft.Compute/proximityPlacementGroups/ppg1");
        string vmId = Arm("Microsoft.Compute/virtualMachines/vm1");
        string hostId = Arm("Microsoft.Compute/hostGroups/hg1/hosts/host1");
        string hostGroupId = Arm("Microsoft.Compute/hostGroups/hg1");
        string versionId = Arm("Microsoft.Compute/galleries/gal/images/img/versions/1.0.0");
        string imageId = Arm("Microsoft.Compute/images/image1");
        string templateId = Arm("Microsoft.VirtualMachineImages/imageTemplates/tmpl");
        string pipId = Arm("Microsoft.Network/publicIPAddresses/pip1");
        string ddosId = Arm("Microsoft.Network/ddosProtectionPlans/ddos1");
        string lbId = Arm("Microsoft.Network/loadBalancers/lb1");
        string poolId = $"{lbId}/backendAddressPools/pool1";
        string frontendId = $"{lbId}/frontendIPConfigurations/fe1";
        string agwId = Arm("Microsoft.Network/applicationGateways/agw1");
        string agwFrontendId = $"{agwId}/frontendIPConfigurations/fe1";
        string portId = Arm("Microsoft.Network/expressRoutePorts/port1");
        string circuitId = Arm("Microsoft.Network/expressRouteCircuits/er1");
        string monitorId = Arm("Microsoft.Network/networkWatchers/nw1/connectionMonitors/cm1");
        string captureId = Arm("Microsoft.Network/networkWatchers/nw1/packetCaptures/cap1");
        string memberId = Arm("Microsoft.Network/networkManagers/nm1/networkGroups/ng1/staticMembers/m1");
        string vnetId = Arm("Microsoft.Network/virtualNetworks/vnet1");
        string p2sId = Arm("Microsoft.Network/p2sVpnGateways/p2s1");
        string vpnConfigId = Arm("Microsoft.Network/vpnServerConfigurations/cfg1");
        string dbId = Arm("Microsoft.Sql/servers/sql1/databases/db1");
        string poolSqlId = Arm("Microsoft.Sql/servers/sql1/elasticPools/pool1");
        string mysqlId = Arm("Microsoft.DBforMySQL/servers/mysql1");
        string subnetId = $"{vnetId}/subnets/db";
        string redisId = Arm("Microsoft.Cache/redisEnterprise/re1");
        string miId = Arm("Microsoft.Sql/managedInstances/mi1");
        string zoneId = Arm("Microsoft.Network/privateDnsZones/privatelink.database.windows.net");
        string irId = Arm("Microsoft.DataFactory/factories/adf1/integrationRuntimes/ssis");
        const string creationJson = """{ "sourceResourceId": "PLACE" }""";
        string creation = creationJson.Replace("PLACE", sourceDiskId, StringComparison.Ordinal);
        string storageProfile = $$"""{ "source": { "id": "{{imageId}}" } }""";
        string ddos = $$"""{ "ddosProtectionPlan": { "id": "{{ddosId}}" } }""";
        string outbound = $$"""[ { "properties": { "backendAddressPool": { "id": "{{poolId}}" } } } ]""";
        string inbound = $$"""[ { "properties": { "frontendIPConfiguration": { "id": "{{frontendId}}" } } } ]""";
        string listeners = $$"""[ { "properties": { "frontendIPConfiguration": { "id": "{{agwFrontendId}}" } } } ]""";
        string circuits = $$"""[ { "id": "{{circuitId}}" } ]""";
        string endpoints = $$"""[ { "resourceId": "{{vmId}}" } ]""";
        string typeProperties = $$"""{ "customerVirtualNetwork": { "subnetId": "{{subnetId}}" } }""";

        HostedAzureArmResourceRecord[] resources =
        [
            new("Microsoft.Compute/disks", diskId, "disk1", "eastus", null, null, new Dictionary<string, object?> { ["creationData"] = creation }),
            new("Microsoft.Compute/virtualMachineScaleSets", vmssId, "vmss1", "eastus", null, null, new Dictionary<string, object?> { ["proximityPlacementGroup.id"] = ppgId }),
            new("Microsoft.Compute/virtualMachines", vmId, "vm1", "eastus", null, null, new Dictionary<string, object?> { ["host.id"] = hostId }),
            new("Microsoft.Compute/hostGroups/hosts", hostId, "host1", "eastus", null, null, new Dictionary<string, object?>()),
            new("Microsoft.Compute/galleries/images/versions", versionId, "1.0.0", "eastus", null, null, new Dictionary<string, object?> { ["storageProfile"] = storageProfile }),
            new("Microsoft.VirtualMachineImages/imageTemplates", templateId, "tmpl", "eastus", null, null, new Dictionary<string, object?> { ["source.id"] = imageId }),
            new("Microsoft.Network/publicIPAddresses", pipId, "pip1", "eastus", null, null, new Dictionary<string, object?> { ["ddosSettings"] = ddos }),
            new("Microsoft.Network/loadBalancers", lbId, "lb1", "eastus", null, null, new Dictionary<string, object?> { ["outboundRules"] = outbound, ["inboundNatRules"] = inbound }),
            new("Microsoft.Network/applicationGateways", agwId, "agw1", "eastus", null, null, new Dictionary<string, object?> { ["httpListeners"] = listeners }),
            new("Microsoft.Network/expressRoutePorts", portId, "port1", "eastus", null, null, new Dictionary<string, object?> { ["circuits"] = circuits }),
            new("Microsoft.Network/networkWatchers/connectionMonitors", monitorId, "cm1", "eastus", null, null, new Dictionary<string, object?> { ["endpoints"] = endpoints }),
            new("Microsoft.Network/networkWatchers/packetCaptures", captureId, "cap1", "eastus", null, null, new Dictionary<string, object?> { ["target"] = vmId }),
            new("Microsoft.Network/networkManagers/networkGroups/staticMembers", memberId, "m1", "eastus", null, null, new Dictionary<string, object?> { ["resourceId"] = vnetId }),
            new("Microsoft.Network/p2sVpnGateways", p2sId, "p2s1", "eastus", null, null, new Dictionary<string, object?> { ["vpnServerConfiguration.id"] = vpnConfigId }),
            new("Microsoft.Sql/servers/databases", dbId, "db1", "eastus", null, null, new Dictionary<string, object?> { ["elasticPoolId"] = poolSqlId }),
            new("Microsoft.DBforMySQL/servers", mysqlId, "mysql1", "eastus", null, null, new Dictionary<string, object?> { ["virtualNetworkSubnetId"] = subnetId }),
            new("Microsoft.Cache/redisEnterprise", redisId, "re1", "eastus", null, null, new Dictionary<string, object?> { ["subnetId"] = subnetId }),
            new("Microsoft.Sql/managedInstances", miId, "mi1", "eastus", null, null, new Dictionary<string, object?> { ["privateDnsZoneId"] = zoneId }),
            new("Microsoft.DataFactory/factories/integrationRuntimes", irId, "ssis", "eastus", null, null, new Dictionary<string, object?> { ["typeProperties"] = typeProperties }),
        ];

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build(resources);

        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DiskToSource && row.ToResourceId == sourceDiskId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VmssToProximityPlacementGroup && row.ToResourceId == ppgId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VmToDedicatedHost && row.ToResourceId == hostId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DedicatedHostToHostGroup && row.ToResourceId == hostGroupId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.GalleryImageVersionToSource && row.ToResourceId == imageId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ImageTemplateToSource && row.ToResourceId == imageId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.PublicIpToDdosProtectionPlan && row.ToResourceId == ddosId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.LoadBalancerOutboundRuleToBackendPool && row.ToResourceId == poolId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.LoadBalancerInboundNatToFrontend && row.ToResourceId == frontendId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ApplicationGatewayListenerToFrontend && row.ToResourceId == agwFrontendId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ExpressRoutePortToCircuit && row.ToResourceId == circuitId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ConnectionMonitorToEndpoint && row.ToResourceId == vmId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.PacketCaptureToTarget && row.ToResourceId == vmId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.NetworkGroupStaticMemberToVirtualNetwork && row.ToResourceId == vnetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.P2sVpnGatewayToVpnServerConfiguration && row.ToResourceId == vpnConfigId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SqlDatabaseToElasticPool && row.ToResourceId == poolSqlId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SingleServerToSubnet && row.ToResourceId == subnetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.RedisEnterpriseToSubnet && row.ToResourceId == subnetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SqlManagedInstanceToPrivateDnsZone && row.ToResourceId == zoneId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.AdfIntegrationRuntimeToSubnet && row.ToResourceId == subnetId);
    }

    [Fact]
    public void Build_emits_batch26_firewall_data_monitor_and_backup_associations()
    {
        const string subscriptionId = "00000000-0000-0000-0000-000000000005";
        const string keyVaultId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.KeyVault/vaults/kv1";
        const string firewallPolicyId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/firewallPolicies/parent";
        const string childPolicyId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/firewallPolicies/child";
        const string storageId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/audit";
        const string sqlServerId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Sql/servers/sql1";
        const string miId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Sql/managedInstances/mi1";
        const string partnerMiId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Sql/managedInstances/mi2";
        const string cosmosId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.DocumentDB/databaseAccounts/cosmos1";
        const string cosmosSourceId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.DocumentDB/databaseAccounts/cosmos-source";
        const string kustoDbId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Kusto/clusters/follower/databases/db1";
        const string kustoLeaderId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Kusto/clusters/leader";
        const string batchId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Batch/batchAccounts/batch1";
        const string volumeId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.NetApp/netAppAccounts/acc/capacityPools/pool/volumes/vol1";
        const string snapshotPolicyId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.NetApp/netAppAccounts/acc/snapshotPolicies/pol1";
        const string remoteVolumeId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.NetApp/netAppAccounts/acc/capacityPools/pool/volumes/vol2";
        const string aksId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.ContainerService/managedClusters/aks1";
        const string desId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Compute/diskEncryptionSets/des1";
        const string appId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.App/containerApps/app1";
        const string registryId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.ContainerRegistry/registries/acr1";
        const string namedValueId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.ApiManagement/service/apim1/namedValues/secret";
        const string loggerId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.ApiManagement/service/apim1/loggers/eh";
        const string eventHubId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.EventHub/namespaces/eh1";
        const string alertId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Insights/metricalerts/cpu";
        const string actionGroupId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Insights/actionGroups/ag1";
        const string vmId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm1";
        const string autoscaleId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Insights/autoscalesettings/scale1";
        const string vmssId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Compute/virtualMachineScaleSets/vmss1";
        const string workspaceId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.OperationalInsights/workspaces/law";
        const string linkedStorageId = $"{workspaceId}/linkedStorageAccounts/Query";
        const string dcrId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Insights/dataCollectionRules/dcr1";
        const string dcraId = $"{vmId}/providers/Microsoft.Insights/dataCollectionRuleAssociations/assoc1";
        const string backupId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.DataProtection/backupVaults/vault1/backupInstances/disk1";
        const string diskId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Compute/disks/disk1";
        const string templateId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.VirtualMachineImages/imageTemplates/img1";
        const string galleryImageId = $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Compute/galleries/gal/images/img";
        const string transportSecurityJson = """
            { "certificateAuthority": { "keyVaultSecretId": "https://kv1.vault.azure.net/secrets/ca" } }
            """;
        const string pairsJson = $$"""
            [ { "partnerManagedInstanceId": "{{partnerMiId}}" } ]
            """;
        const string restoreJson = $$"""
            { "restoreSource": "{{cosmosSourceId}}" }
            """;
        const string encryptionJson = """
            { "keyVaultProperties": { "keyIdentifier": "https://kv1.vault.azure.net/keys/batch" } }
            """;
        const string dataProtectionJson = $$"""
            {
              "snapshot": { "snapshotPolicyId": "{{snapshotPolicyId}}" },
              "replication": { "remoteVolumeResourceId": "{{remoteVolumeId}}" }
            }
            """;
        const string poolsJson = $$"""
            [ { "diskEncryptionSetID": "{{desId}}" } ]
            """;
        const string configurationJson = """
            { "registries": [ { "server": "acr1.azurecr.io" } ] }
            """;
        const string namedValueJson = """
            { "secretIdentifier": "https://kv1.vault.azure.net/secrets/apim" }
            """;
        const string actionsJson = $$"""
            [ { "actionGroupId": "{{actionGroupId}}" } ]
            """;
        const string scopesJson = $$"""
            [ "{{vmId}}" ]
            """;
        const string storageIdsJson = $$"""
            [ "{{storageId}}" ]
            """;
        const string dataSourceJson = $$"""
            { "resourceId": "{{diskId}}" }
            """;
        const string distributeJson = $$"""
            [ { "galleryImageId": "{{galleryImageId}}" } ]
            """;

        HostedAzureArmResourceRecord[] resources =
        [
            new("Microsoft.Network/firewallPolicies", childPolicyId, "child", "eastus", null, null, new Dictionary<string, object?> { ["basePolicy.id"] = firewallPolicyId, ["transportSecurity"] = transportSecurityJson }),
            new("Microsoft.Sql/servers/auditingSettings", $"{sqlServerId}/auditingSettings/Default", "Default", "eastus", null, null, new Dictionary<string, object?> { ["storageEndpoint"] = "https://audit.blob.core.windows.net/" }),
            new("Microsoft.Sql/managedInstances/instanceFailoverGroups", $"{miId}/instanceFailoverGroups/fog", "fog", "eastus", null, null, new Dictionary<string, object?> { ["managedInstancePairs"] = pairsJson }),
            new("Microsoft.DocumentDB/databaseAccounts", cosmosId, "cosmos1", "eastus", null, null, new Dictionary<string, object?> { ["restoreParameters"] = restoreJson }),
            new("Microsoft.Kusto/clusters/databases", kustoDbId, "db1", "eastus", null, null, new Dictionary<string, object?> { ["leaderClusterResourceId"] = kustoLeaderId }),
            new("Microsoft.Batch/batchAccounts", batchId, "batch1", "eastus", null, null, new Dictionary<string, object?> { ["encryption"] = encryptionJson }),
            new("Microsoft.NetApp/netAppAccounts/capacityPools/volumes", volumeId, "vol1", "eastus", null, null, new Dictionary<string, object?> { ["dataProtection"] = dataProtectionJson }),
            new("Microsoft.ContainerService/managedClusters", aksId, "aks1", "eastus", null, null, new Dictionary<string, object?> { ["agentPoolProfiles"] = poolsJson }),
            new("Microsoft.App/containerApps", appId, "app1", "eastus", null, null, new Dictionary<string, object?> { ["configuration"] = configurationJson }),
            new("Microsoft.ApiManagement/service/namedValues", namedValueId, "secret", "eastus", null, null, new Dictionary<string, object?> { ["keyVault"] = namedValueJson }),
            new("Microsoft.ApiManagement/service/loggers", loggerId, "eh", "eastus", null, null, new Dictionary<string, object?> { ["resourceId"] = eventHubId }),
            new("Microsoft.Insights/metricalerts", alertId, "cpu", "global", null, null, new Dictionary<string, object?> { ["actions"] = actionsJson, ["scopes"] = scopesJson }),
            new("Microsoft.Insights/autoscalesettings", autoscaleId, "scale1", "eastus", null, null, new Dictionary<string, object?> { ["targetResourceUri"] = vmssId }),
            new("Microsoft.OperationalInsights/workspaces/linkedStorageAccounts", linkedStorageId, "Query", "eastus", null, null, new Dictionary<string, object?> { ["storageAccountIds"] = storageIdsJson }),
            new("Microsoft.Insights/dataCollectionRuleAssociations", dcraId, "assoc1", "eastus", null, null, new Dictionary<string, object?> { ["dataCollectionRuleId"] = dcrId }),
            new("Microsoft.DataProtection/backupVaults/backupInstances", backupId, "disk1", "eastus", null, null, new Dictionary<string, object?> { ["dataSource"] = dataSourceJson }),
            new("Microsoft.VirtualMachineImages/imageTemplates", templateId, "img1", "eastus", null, null, new Dictionary<string, object?> { ["distribute"] = distributeJson }),
        ];

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build(resources);

        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.FirewallPolicyToKeyVault && row.ToResourceId == keyVaultId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.FirewallPolicyToBasePolicy && row.ToResourceId == firewallPolicyId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SqlAuditingToStorage && row.FromResourceId == sqlServerId && row.ToResourceId == storageId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SqlManagedInstanceFailoverToPartner && row.ToResourceId == partnerMiId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.CosmosAccountToRestoreSource && row.ToResourceId == cosmosSourceId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.KustoDatabaseToLeaderCluster && row.ToResourceId == kustoLeaderId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.BatchAccountToKeyVault && row.ToResourceId == keyVaultId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.NetAppVolumeToSnapshotPolicy && row.ToResourceId == snapshotPolicyId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.NetAppVolumeToRemoteVolume && row.ToResourceId == remoteVolumeId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ManagedClusterToDiskEncryptionSet && row.ToResourceId == desId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ContainerAppToContainerRegistry && row.ToResourceId == registryId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ApimNamedValueToKeyVault && row.ToResourceId == keyVaultId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ApimLoggerToDestination && row.ToResourceId == eventHubId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.MetricAlertToActionGroup && row.ToResourceId == actionGroupId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.MetricAlertToScope && row.ToResourceId == vmId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.AutoscaleSettingToTarget && row.ToResourceId == vmssId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.LogAnalyticsLinkedStorage && row.FromResourceId == workspaceId && row.ToResourceId == storageId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DataCollectionRuleAssociationToRule && row.FromResourceId == vmId && row.ToResourceId == dcrId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.BackupInstanceToDataSource && row.ToResourceId == diskId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ImageTemplateToSharedGallery && row.ToResourceId == galleryImageId);
    }

    [Fact]
    public void Build_emits_batch25_nic_vm_dns_and_platform_associations()
    {
        const string subscriptionId = "00000000-0000-0000-0000-000000000004";
        const string keyVaultId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.KeyVault/vaults/kv1";
        const string nicId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/networkInterfaces/nic1";
        const string vmId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm1";
        const string availabilitySetId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Compute/availabilitySets/avset";
        const string proximityPlacementGroupId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Compute/proximityPlacementGroups/ppg1";
        const string bootStorageId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/bootdiag";
        const string lbPoolId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/loadBalancers/lb1/backendAddressPools/pool1";
        const string agPoolId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/applicationGateways/agw1/backendAddressPools/pool1";
        const string gatewayLbId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/loadBalancers/gwl1";
        const string diskId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Compute/disks/disk1";
        const string diskAccessId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Compute/diskAccesses/da1";
        const string rpcId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Compute/restorePointCollections/rpc1";
        const string planId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Web/serverfarms/plan1";
        const string aseId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Web/hostingEnvironments/ase1";
        const string dnsResolverId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/dnsResolvers/resolver1";
        const string vnetId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1";
        const string rulesetId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/dnsForwardingRulesets/ruleset1";
        const string outboundEndpointId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/dnsResolvers/resolver1/outboundEndpoints/out1";
        const string hubId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/virtualHubs/hub1";
        const string routingIntentId = $"{hubId}/routingIntent/default";
        const string firewallId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/azureFirewalls/fw1";
        const string ehPrimaryId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.EventHub/namespaces/eh1";
        const string ehPartnerId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.EventHub/namespaces/eh2";
        const string aksId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.ContainerService/managedClusters/aks1";
        const string applicationGatewayId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/applicationGateways/agic";
        const string uaiId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/uai1";
        const string sqlLinkId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Sql/servers/sql1/databases/db1/replicationLinks/link1";
        const string partnerDatabaseId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Sql/servers/sql2/databases/db2";
        const string redisId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Cache/redis/cache1";
        const string linkedRedisId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Cache/redis/cache2";
        const string appInsightsId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Insights/components/appi1";
        const string lawId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.OperationalInsights/workspaces/law";
        const string dcrId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Insights/dataCollectionRules/dcr1";
        const string dcrStorageId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/dcr";
        const string connectorId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Databricks/accessConnectors/connector1";
        const string identityJson = $$"""
            { "userAssignedIdentities": { "{{uaiId}}": {} } }
            """;
        const string routingPoliciesJson = $$"""
            [ { "nextHop": { "id": "{{firewallId}}" } } ]
            """;
        const string outboundEndpointsJson = $$"""
            [ { "id": "{{outboundEndpointId}}" } ]
            """;
        const string addonProfilesJson = $$"""
            {
              "ingressApplicationGateway": {
                "config": { "applicationGatewayId": "{{applicationGatewayId}}" }
              }
            }
            """;
        const string destinationsJson = $$"""
            {
              "storageAccounts": [ { "storageAccountResourceId": "{{dcrStorageId}}" } ],
              "logAnalytics": [ { "workspaceResourceId": "{{lawId}}" } ]
            }
            """;

        HostedAzureArmResourceRecord[] resources =
        [
            new(ResourceType: "Microsoft.Network/networkInterfaces", ResourceId: nicId, Name: "nic1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["loadBalancerBackendAddressPool.id[0:0]"] = lbPoolId, ["applicationGatewayBackendAddressPool.id[0:0]"] = agPoolId, ["gatewayLoadBalancer.id[0]"] = gatewayLbId }),
            new(ResourceType: "Microsoft.Compute/virtualMachines", ResourceId: vmId, Name: "vm1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["availabilitySet.id"] = availabilitySetId, ["proximityPlacementGroup.id"] = proximityPlacementGroupId, ["diagnosticsProfile.bootDiagnostics.storageUri"] = "https://bootdiag.blob.core.windows.net/", ["identity"] = identityJson }),
            new(ResourceType: "Microsoft.Compute/disks", ResourceId: diskId, Name: "disk1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["diskAccessId"] = diskAccessId }),
            new(ResourceType: "Microsoft.Compute/restorePointCollections", ResourceId: rpcId, Name: "rpc1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["source.id"] = vmId }),
            new(ResourceType: "Microsoft.Web/serverFarms", ResourceId: planId, Name: "plan1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["hostingEnvironmentProfile.id"] = aseId }),
            new(ResourceType: "Microsoft.Network/dnsResolvers", ResourceId: dnsResolverId, Name: "resolver1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["virtualNetwork.id"] = vnetId }),
            new(ResourceType: "Microsoft.Network/dnsForwardingRulesets", ResourceId: rulesetId, Name: "ruleset1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["dnsResolverOutboundEndpoints"] = outboundEndpointsJson }),
            new(ResourceType: "Microsoft.Network/virtualHubs/routingIntent", ResourceId: routingIntentId, Name: "default", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["routingPolicies"] = routingPoliciesJson }),
            new(ResourceType: "Microsoft.EventHub/namespaces/disasterRecoveryConfigs", ResourceId: $"{ehPrimaryId}/disasterRecoveryConfigs/alias", Name: "alias", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["partnerNamespace"] = ehPartnerId }),
            new(ResourceType: "Microsoft.ContainerService/managedClusters", ResourceId: aksId, Name: "aks1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["addonProfiles"] = addonProfilesJson }),
            new(ResourceType: "Microsoft.Sql/servers/databases/replicationLinks", ResourceId: sqlLinkId, Name: "link1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["partnerDatabase.id"] = partnerDatabaseId }),
            new(ResourceType: "Microsoft.Cache/redis/linkedServers", ResourceId: $"{redisId}/linkedServers/link1", Name: "link1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["linkedRedisCacheId"] = linkedRedisId }),
            new(ResourceType: "Microsoft.Insights/components", ResourceId: appInsightsId, Name: "appi1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["WorkspaceResourceId"] = lawId }),
            new(ResourceType: "Microsoft.Insights/dataCollectionRules", ResourceId: dcrId, Name: "dcr1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["destinations"] = destinationsJson }),
            new(ResourceType: "Microsoft.Databricks/accessConnectors", ResourceId: connectorId, Name: "connector1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["storageAccountResourceId"] = dcrStorageId }),
        ];

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build(resources);

        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.NicToLoadBalancerBackendPool && row.ToResourceId == lbPoolId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.NicToApplicationGatewayBackendPool && row.ToResourceId == agPoolId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.NicToGatewayLoadBalancer && row.ToResourceId == gatewayLbId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VmToAvailabilitySet && row.ToResourceId == availabilitySetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VmToProximityPlacementGroup && row.ToResourceId == proximityPlacementGroupId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VmToBootDiagnosticsStorage && row.ToResourceId == bootStorageId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DiskToDiskAccess && row.ToResourceId == diskAccessId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.RestorePointCollectionToVirtualMachine && row.ToResourceId == vmId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.HostingPlanToAppServiceEnvironment && row.ToResourceId == aseId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DnsResolverToVirtualNetwork && row.ToResourceId == vnetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DnsForwardingRulesetToOutboundEndpoint && row.ToResourceId == outboundEndpointId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.RoutingIntentToNextHop && row.ToResourceId == firewallId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.EventHubDisasterRecoveryToPartner && row.ToResourceId == ehPartnerId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ManagedClusterToApplicationGateway && row.ToResourceId == applicationGatewayId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ResourceToUserAssignedIdentity && row.ToResourceId == uaiId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SqlReplicationLinkToPartner && row.ToResourceId == partnerDatabaseId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.RedisToLinkedServer && row.ToResourceId == linkedRedisId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ApplicationInsightsToWorkspace && row.ToResourceId == lawId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DataCollectionRuleToDestination && row.ToResourceId == dcrStorageId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DataCollectionRuleToDestination && row.ToResourceId == lawId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DatabricksAccessConnectorToStorage && row.ToResourceId == dcrStorageId);
    }

    [Fact]
    public void Build_emits_batch24_diagnostic_dr_vwan_ase_and_platform_associations()
    {
        const string subscriptionId = "00000000-0000-0000-0000-000000000003";
        const string keyVaultId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.KeyVault/vaults/kv1";
        const string sqlServerId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Sql/servers/sql1";
        const string failoverGroupId = $"{sqlServerId}/failoverGroups/fg1";
        const string partnerServerId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Sql/servers/sql2";
        const string sbPrimaryId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.ServiceBus/namespaces/sb1";
        const string sbPartnerId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.ServiceBus/namespaces/sb2";
        const string searchId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Search/searchServices/search1";
        const string splId = $"{searchId}/sharedPrivateLinkResources/spl1";
        const string storageTargetId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/st1";
        const string virtualWanId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/virtualWans/vwan1";
        const string hubId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/virtualHubs/hub1";
        const string vpnSiteId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/vpnSites/site1";
        const string aseSubnetId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/ase";
        const string aseId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Web/hostingEnvironments/ase1";
        const string vmssId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Compute/virtualMachineScaleSets/vmss1";
        const string lbPoolId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/loadBalancers/lb1/backendAddressPools/pool1";
        const string afdId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Cdn/profiles/afd1";
        const string ehId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.EventHub/namespaces/eh1";
        const string clusterId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.EventHub/clusters/cluster1";
        const string flexReplicaId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.DBforPostgreSQL/flexibleServers/pg-replica";
        const string flexSourceId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.DBforPostgreSQL/flexibleServers/pg-primary";
        const string iotId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Devices/IotHubs/hub1";
        const string aksId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.ContainerService/managedClusters/aks1";
        const string lawId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.OperationalInsights/workspaces/law";
        const string certId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Web/certificates/cert1";
        const string containerAppId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.App/containerApps/app1";
        const string batchId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Batch/batchAccounts/batch1";
        const string apimId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.ApiManagement/service/apim1";
        const string apimSubnetId =
            $"/subscriptions/{subscriptionId}/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/apim-extra";
        const string partnersJson = $$"""
            [ { "id": "{{partnerServerId}}" } ]
            """;
        const string virtualHubsJson = $$"""
            [ { "id": "{{hubId}}" } ]
            """;
        const string secretsJson = $$"""
            [
              {
                "properties": {
                  "secretSource": "https://kv1.vault.azure.net/secrets/cert"
                }
              }
            ]
            """;
        const string dataEncryptionJson = """
            { "primaryKeyURI": "https://kv1.vault.azure.net/keys/pg-key" }
            """;
        const string routingJson = $$"""
            {
              "endpoints": {
                "storageContainerEndpoints": [ { "resourceId": "{{storageTargetId}}" } ]
              }
            }
            """;
        const string addonProfilesJson = $$"""
            {
              "omsagent": {
                "config": {
                  "logAnalyticsWorkspaceResourceID": "{{lawId}}"
                }
              }
            }
            """;
        const string configurationJson = $$"""
            {
              "secrets": [ { "keyVaultUrl": "https://kv1.vault.azure.net/secrets/app-secret" } ]
            }
            """;
        const string autoStorageJson = $$"""
            { "storageAccountId": "{{storageTargetId}}" }
            """;
        const string additionalLocationsJson = $$"""
            [
              {
                "properties": {
                  "virtualNetworkConfiguration": {
                    "subnetResourceId": "{{apimSubnetId}}"
                  }
                }
              }
            ]
            """;

        HostedAzureArmResourceRecord[] resources =
        [
            new(ResourceType: "Microsoft.Sql/servers/failoverGroups", ResourceId: failoverGroupId, Name: "fg1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["partnerServers"] = partnersJson }),
            new(ResourceType: "Microsoft.ServiceBus/namespaces/disasterRecoveryConfigs", ResourceId: $"{sbPrimaryId}/disasterRecoveryConfigs/alias", Name: "alias", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["partnerNamespace"] = sbPartnerId }),
            new(ResourceType: "Microsoft.Search/searchServices/sharedPrivateLinkResources", ResourceId: splId, Name: "spl1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["privateLinkResourceId"] = storageTargetId }),
            new(ResourceType: "Microsoft.Network/virtualWans", ResourceId: virtualWanId, Name: "vwan1", Location: "global", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["virtualHubs"] = virtualHubsJson }),
            new(ResourceType: "Microsoft.Network/vpnSites", ResourceId: vpnSiteId, Name: "site1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["virtualWan.id"] = virtualWanId }),
            new(ResourceType: "Microsoft.Web/hostingEnvironments", ResourceId: aseId, Name: "ase1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["vnetSubnetId"] = aseSubnetId }),
            new(ResourceType: "Microsoft.Compute/virtualMachineScaleSets", ResourceId: vmssId, Name: "vmss1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["loadBalancerBackendAddressPool.id[0:0]"] = lbPoolId, }),
            new(ResourceType: "Microsoft.Cdn/profiles", ResourceId: afdId, Name: "afd1", Location: "global", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["secrets"] = secretsJson }),
            new(ResourceType: "Microsoft.EventHub/namespaces", ResourceId: ehId, Name: "eh1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["clusterArmId"] = clusterId }),
            new(ResourceType: "Microsoft.DBforPostgreSQL/flexibleServers", ResourceId: flexReplicaId, Name: "pg-replica", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["sourceServerResourceId"] = flexSourceId, ["dataEncryption"] = dataEncryptionJson }),
            new(ResourceType: "Microsoft.Devices/IotHubs", ResourceId: iotId, Name: "hub1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["routing"] = routingJson }),
            new(ResourceType: "Microsoft.ContainerService/managedClusters", ResourceId: aksId, Name: "aks1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["addonProfiles"] = addonProfilesJson }),
            new(ResourceType: "Microsoft.Web/certificates", ResourceId: certId, Name: "cert1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["keyVaultId"] = keyVaultId }),
            new(ResourceType: "Microsoft.App/containerApps", ResourceId: containerAppId, Name: "app1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["configuration"] = configurationJson }),
            new(ResourceType: "Microsoft.Batch/batchAccounts", ResourceId: batchId, Name: "batch1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["autoStorage"] = autoStorageJson }),
            new(ResourceType: "Microsoft.ApiManagement/service", ResourceId: apimId, Name: "apim1", Location: "eastus", Sku: null, Tags: null, Properties: new Dictionary<string, object?> { ["additionalLocations"] = additionalLocationsJson }),
        ];

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build(resources);

        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SqlFailoverGroupToPartner && row.ToResourceId == partnerServerId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ServiceBusDisasterRecoveryToPartner && row.ToResourceId == sbPartnerId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SearchSharedPrivateLinkToTarget && row.ToResourceId == storageTargetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VirtualWanToHub && row.ToResourceId == hubId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VpnSiteToVirtualWan && row.ToResourceId == virtualWanId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.AppServiceEnvironmentToSubnet && row.ToResourceId == aseSubnetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VmssToLoadBalancerBackendPool && row.ToResourceId == lbPoolId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.FrontDoorSecretToKeyVault && row.ToResourceId == keyVaultId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.EventHubNamespaceToCluster && row.ToResourceId == clusterId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.FlexibleServerToSourceServer && row.ToResourceId == flexSourceId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.FlexibleServerToKeyVault && row.ToResourceId == keyVaultId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.IotHubEndpointToDestination && row.ToResourceId == storageTargetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ManagedClusterToLogAnalytics && row.ToResourceId == lawId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.AppServiceCertificateToKeyVault && row.ToResourceId == keyVaultId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ContainerAppToKeyVault && row.ToResourceId == keyVaultId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.BatchAccountToStorage && row.ToResourceId == storageTargetId);
        Assert.Contains(associations, row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ApiManagementLocationToSubnet && row.ToResourceId == apimSubnetId);
    }

    [Fact]
    public void Build_emits_batch20_vpn_sql_frontend_nat_and_flow_log_associations()
    {
        const string gatewayId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworkGateways/vpngw1";
        const string lngId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/localNetworkGateways/lng1";
        const string remoteVnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/remote1";
        const string sqlServerId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Sql/servers/sql1";
        const string subnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/data";
        const string ddosPlanId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/ddosProtectionPlans/plan1";
        const string vnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1";
        const string natId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/natGateways/nat1";
        const string publicIpId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/publicIPAddresses/pip1";
        const string loadBalancerId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/loadBalancers/lb1";
        const string nicId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkInterfaces/nic1";
        const string asgId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/applicationSecurityGroups/asg1";
        const string hubId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualHubs/hub1";
        const string hubVpnGatewayId = $"{hubId}/vpnGateways/vpngw1";
        const string storageId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/logs";
        const string nsgId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkSecurityGroups/nsg1";
        const string flowLogId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkWatchers/nw1/flowLogs/fl1";
        const string rulesetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/dnsForwardingRulesets/ruleset1";
        const string frontendJson = $$"""
            [
              {
                "properties": {
                  "publicIPAddress": { "id": "{{publicIpId}}" }
                }
              }
            ]
            """;
        const string virtualNetworkRulesJson = $$"""
            [
              { "properties": { "virtualNetworkSubnetId": "{{subnetId}}" } }
            ]
            """;

        HostedAzureArmResourceRecord[] resources =
        [
            new(
                ResourceType: "Microsoft.Network/connections",
                ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/connections/s2s1",
                Name: "s2s1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?>
                {
                    ["virtualNetworkGateway1.id"] = gatewayId,
                    ["localNetworkGateway2.id"] = lngId,
                }),
            new(
                ResourceType: "Microsoft.Network/connections",
                ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/connections/vnet2vnet1",
                Name: "vnet2vnet1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?>
                {
                    ["virtualNetworkGateway1.id"] = gatewayId,
                    ["remoteVirtualNetwork.id"] = remoteVnetId,
                }),
            new(
                ResourceType: "Microsoft.Sql/servers",
                ResourceId: sqlServerId,
                Name: "sql1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["virtualNetworkRules"] = virtualNetworkRulesJson }),
            new(
                ResourceType: "Microsoft.Network/virtualNetworks",
                ResourceId: vnetId,
                Name: "vnet1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["ddosProtectionPlan.id"] = ddosPlanId }),
            new(
                ResourceType: "Microsoft.Network/natGateways",
                ResourceId: natId,
                Name: "nat1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["publicIpAddresses.id[0]"] = publicIpId }),
            new(
                ResourceType: "Microsoft.Network/loadBalancers",
                ResourceId: loadBalancerId,
                Name: "lb1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["frontendIPConfigurations"] = frontendJson }),
            new(
                ResourceType: "Microsoft.Network/networkInterfaces",
                ResourceId: nicId,
                Name: "nic1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["ipConfiguration.applicationSecurityGroups.id[0]"] = asgId }),
            new(
                ResourceType: "Microsoft.Network/virtualHubs/vpnGateways/vpngw1",
                ResourceId: hubVpnGatewayId,
                Name: "vpngw1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?>()),
            new(
                ResourceType: "Microsoft.Network/networkWatchers/flowLogs",
                ResourceId: flowLogId,
                Name: "fl1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?>
                {
                    ["storageId.id"] = storageId,
                    ["targetResourceId.id"] = nsgId,
                }),
            new(
                ResourceType: "Microsoft.Network/dnsForwardingRulesets/forwardingRules/rule1",
                ResourceId: $"{rulesetId}/forwardingRules/rule1",
                Name: "rule1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["targetDnsServers"] = """["10.0.0.4"]""" }),
        ];

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build(resources);

        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VpnConnectionToLocalNetworkGateway);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VnetGatewayToRemoteVirtualNetwork);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SqlServerToVirtualNetworkRuleSubnet);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VirtualNetworkToDdosProtectionPlan);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.NatGatewayToPublicIp);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.LoadBalancerToPublicIp);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.NicToApplicationSecurityGroup);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VirtualHubToGateway);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.FlowLogToStorage);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DnsForwardingRuleToDestination);
    }

    [Fact]
    public void Build_emits_batch19_waf_hub_expressroute_and_policy_destination_associations()
    {
        const string agwId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/applicationGateways/agw1";
        const string wafPolicyId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/firewallPolicies/waf1";
        const string frontDoorId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Cdn/profiles/afd1";
        const string hubId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualHubs/hub1";
        const string spokeVnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/spoke1";
        const string gatewayId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworkGateways/gw1";
        const string circuitId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/expressRouteCircuits/er1";
        const string policyId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/firewallPolicies/fwp1";
        const string ruleCollectionGroupId = $"{policyId}/ruleCollectionGroups/default";
        const string securityPoliciesJson = $$"""
            [
              {
                "properties": {
                  "parameters": {
                    "wafPolicy": { "id": "{{wafPolicyId}}" }
                  }
                }
              }
            ]
            """;
        const string ruleCollectionsJson = """
            [
              {
                "rules": [
                  {
                    "ruleType": "ApplicationRule",
                    "targetFqdns": [ "storage.blob.core.windows.net" ]
                  }
                ]
              }
            ]
            """;

        HostedAzureArmResourceRecord[] resources =
        [
            new(
                ResourceType: "Microsoft.Network/applicationGateways",
                ResourceId: agwId,
                Name: "agw1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["firewallPolicy.id"] = wafPolicyId }),
            new(
                ResourceType: "Microsoft.Cdn/profiles",
                ResourceId: frontDoorId,
                Name: "afd1",
                Location: "global",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["securityPolicies"] = securityPoliciesJson }),
            new(
                ResourceType: "Microsoft.Network/virtualHubs/hubVirtualNetworkConnections/conn1",
                ResourceId: $"{hubId}/hubVirtualNetworkConnections/conn1",
                Name: "conn1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["remoteVirtualNetwork.id"] = spokeVnetId }),
            new(
                ResourceType: "Microsoft.Network/connections",
                ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/connections/erconn1",
                Name: "erconn1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?>
                {
                    ["virtualNetworkGateway1.id"] = gatewayId,
                    ["expressRouteCircuit.id"] = circuitId,
                }),
            new(
                ResourceType: "Microsoft.Network/firewallPolicies/ruleCollectionGroups",
                ResourceId: ruleCollectionGroupId,
                Name: "default",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["ruleCollections"] = ruleCollectionsJson }),
        ];

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build(resources);

        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ApplicationGatewayToFirewallPolicy);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.FrontDoorToWebApplicationFirewallPolicy);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.VirtualHubToVirtualNetwork);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ExpressRouteConnectionToCircuit);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.FirewallPolicyToDestination);
    }

    [Fact]
    public void Build_emits_batch18_network_associations_for_pls_kusto_and_firewall_policy()
    {
        const string subnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/data";
        const string loadBalancerId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/loadBalancers/lb1";
        const string plsId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateLinkServices/pls1";
        const string policyId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/firewallPolicies/fwp1";
        const string firewallId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/azureFirewalls/fw1";
        const string kustoId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Kusto/clusters/kusto1";
        const string poolId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Batch/batchAccounts/ba1/pools/pool1";
        const string containerGroupId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ContainerInstance/containerGroups/cg1";
        const string resolverEndpointId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/dnsResolvers/res1/inboundEndpoints/in1";
        const string rulesetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/dnsForwardingRulesets/rs1";
        const string vnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1";

        const string plsIpConfigurationsJson = $$"""
            [
              {
                "properties": {
                  "subnet": { "id": "{{subnetId}}" },
                  "primary": true,
                  "loadBalancerFrontendIPConfigurations": {
                    "id": "{{loadBalancerId}}/frontendIPConfigurations/fe1"
                  }
                }
              }
            ]
            """;

        HostedAzureArmResourceRecord[] resources =
        [
            new(
                ResourceType: "Microsoft.Network/privateLinkServices",
                ResourceId: plsId,
                Name: "pls1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["ipConfigurations"] = plsIpConfigurationsJson }),
            new(
                ResourceType: "Microsoft.Network/azureFirewalls",
                ResourceId: firewallId,
                Name: "fw1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["firewallPolicy.id"] = policyId }),
            new(
                ResourceType: "Microsoft.Kusto/clusters",
                ResourceId: kustoId,
                Name: "kusto1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["subnetId"] = subnetId }),
            new(
                ResourceType: "Microsoft.Batch/batchAccounts/ba1/pools",
                ResourceId: poolId,
                Name: "pool1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["subnetId"] = subnetId }),
            new(
                ResourceType: "Microsoft.ContainerInstance/containerGroups",
                ResourceId: containerGroupId,
                Name: "cg1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?>
                {
                    ["subnetIds"] = $$"""[ "{{subnetId}}" ]""",
                }),
            new(
                ResourceType: "Microsoft.Network/dnsResolvers/inboundEndpoints",
                ResourceId: resolverEndpointId,
                Name: "in1",
                Location: "eastus",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["subnet.id"] = subnetId }),
            new(
                ResourceType: "Microsoft.Network/dnsForwardingRulesets/virtualNetworkLinks",
                ResourceId: $"{rulesetId}/virtualNetworkLinks/link1",
                Name: "link1",
                Location: "global",
                Sku: null,
                Tags: null,
                Properties: new Dictionary<string, object?> { ["virtualNetwork.id"] = vnetId }),
        ];

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build(resources);

        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.PrivateLinkServiceToSubnet);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.FirewallToFirewallPolicy);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.KustoClusterToSubnet);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.BatchPoolToSubnet);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ContainerGroupToSubnet);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DnsResolverEndpointToSubnet);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.DnsForwardingRulesetToVirtualNetwork);
    }

    [Fact]
    public void Build_emits_afd_private_link_origin_association()
    {
        const string profileId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Cdn/profiles/afd1";
        const string privateLinkTarget =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/st1";
        const string originGroupsJson = $$"""
            [
              {
                "properties": {
                  "origins": [
                    {
                      "properties": {
                        "privateLink": {
                          "privateLinkServiceId": "{{privateLinkTarget}}"
                        }
                      }
                    }
                  ]
                }
              }
            ]
            """;

        HostedAzureArmResourceRecord profile = new(
            ResourceType: "Microsoft.Cdn/profiles",
            ResourceId: profileId,
            Name: "afd1",
            Location: "global",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["originGroups"] = originGroupsJson,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([profile]);

        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.FrontDoorToOrigin
                   && row.ToResourceId == privateLinkTarget);
    }

    [Fact]
    public void Build_emits_monitor_private_link_scope_to_scoped_resource_association()
    {
        const string scopeId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Insights/privateLinkScopes/extension-pls";
        const string appInsightsId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Insights/components/app1";
        const string scopedResourceId = $"{scopeId}/scopedResources/app1";

        HostedAzureArmResourceRecord scopedResource = new(
            ResourceType: "Microsoft.Insights/privateLinkScopes/scopedResources",
            ResourceId: scopedResourceId,
            Name: "app1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["linkedResourceId"] = appInsightsId,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([scopedResource]);

        Assert.Single(associations);
        Assert.Equal(
            AzureInventoryRelationshipAssociationTypes.MonitorPrivateLinkScopeToScopedResource,
            associations[0].AssociationType);
        Assert.Equal(scopeId, associations[0].FromResourceId);
        Assert.Equal(appInsightsId, associations[0].ToResourceId);
    }

    [Fact]
    public void Build_does_not_label_databricks_workspace_to_subnet_as_app_service()
    {
        const string vnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1";
        const string workspaceId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Databricks/workspaces/dbx1";

        HostedAzureArmResourceRecord workspace = new(
            ResourceType: "Microsoft.Databricks/workspaces",
            ResourceId: workspaceId,
            Name: "dbx1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["parameters.customVirtualNetworkId"] = vnetId,
                ["parameters.customPrivateSubnetName"] = "private-subnet",
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([workspace]);

        Assert.DoesNotContain(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.AppServiceToSubnet
                   && row.FromResourceId == workspaceId);
    }

    [Fact]
    public void Build_emits_managed_cluster_to_load_balancer_when_tags_match_node_resource_group()
    {
        const string clusterId =
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.ContainerService/managedClusters/myaks";
        const string taggedLoadBalancerId =
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/MC_rg_aks/providers/Microsoft.Network/loadBalancers/kubernetes";
        const string untaggedLoadBalancerId =
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/MC_rg_aks/providers/Microsoft.Network/loadBalancers/other";

        HostedAzureArmResourceRecord cluster = new(
            ResourceType: "Microsoft.ContainerService/managedClusters",
            ResourceId: clusterId,
            Name: "myaks",
            Location: "westus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["nodeResourceGroup"] = "MC_rg_aks",
            });

        HostedAzureArmResourceRecord taggedLoadBalancer = new(
            ResourceType: "Microsoft.Network/loadBalancers",
            ResourceId: taggedLoadBalancerId,
            Name: "kubernetes",
            Location: "westus",
            Sku: null,
            Tags: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [AzureInventoryKubernetesClusterLoadBalancerOwnership.KubernetesClusterNameTag] = "myaks",
            },
            Properties: new Dictionary<string, object?>());

        HostedAzureArmResourceRecord untaggedLoadBalancer = new(
            ResourceType: "Microsoft.Network/loadBalancers",
            ResourceId: untaggedLoadBalancerId,
            Name: "other",
            Location: "westus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>());

        HostedAzureArmResourceRecord otherSubscriptionLoadBalancer = taggedLoadBalancer with
        {
            ResourceId = taggedLoadBalancerId.Replace("/subscriptions/11111111-1111-1111-1111-111111111111/", "/subscriptions/22222222-2222-2222-2222-222222222222/", StringComparison.Ordinal),
        };

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build(
                [cluster, taggedLoadBalancer, untaggedLoadBalancer, otherSubscriptionLoadBalancer]);

        HostedAzureArmNetworkAssociationRecord clusterToLoadBalancer = Assert.Single(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ManagedClusterToLoadBalancer);
        Assert.Equal(clusterId, clusterToLoadBalancer.FromResourceId);
        Assert.Equal(taggedLoadBalancerId, clusterToLoadBalancer.ToResourceId);
    }

    [Fact]
    public void Build_emits_lb_to_backend_for_standard_pool_backend_addresses()
    {
        const string loadBalancerId =
            "/subscriptions/sub/resourceGroups/MC_rg/providers/Microsoft.Network/loadBalancers/kubernetes";
        const string vmssNicId =
            "/subscriptions/sub/resourceGroups/MC_rg/providers/Microsoft.Compute/virtualMachineScaleSets/aks-agentpool/virtualMachines/0/networkInterfaces/aks-agentpool-nic";
        const string vmssNicIpConfigurationId =
            "/subscriptions/sub/resourceGroups/MC_rg/providers/Microsoft.Compute/virtualMachineScaleSets/aks-agentpool/virtualMachines/0/networkInterfaces/aks-agentpool-nic/ipConfigurations/ipconfig1";

        string poolsJson =
            $$"""
            [
              {
                "properties": {
                  "loadBalancerBackendAddresses": [
                    {
                      "properties": {
                        "networkInterfaceIPConfiguration": { "id": "{{vmssNicIpConfigurationId}}" }
                      }
                    }
                  ]
                }
              }
            ]
            """;

        HostedAzureArmResourceRecord loadBalancer = new(
            ResourceType: "Microsoft.Network/loadBalancers",
            ResourceId: loadBalancerId,
            Name: "kubernetes",
            Location: "westus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["backendAddressPools"] = poolsJson,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([loadBalancer]);

        Assert.Single(associations);
        Assert.Equal(AzureInventoryRelationshipAssociationTypes.LbToBackend, associations[0].AssociationType);
        Assert.Equal(loadBalancerId, associations[0].FromResourceId);
        Assert.Equal(vmssNicId, associations[0].ToResourceId, ignoreCase: true);
    }

    [Fact]
    public void Build_emits_firewall_to_routed_subnet_when_route_virtual_appliance_matches_private_ip()
    {
        const string firewallId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/azureFirewalls/fw01";
        const string firewallSubnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/AzureFirewallSubnet";
        const string appSubnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/app";
        const string routeTableId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/routeTables/rt01";
        const string vnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1";
        const string ipConfigurationsJson = """
            [
              {
                "properties": {
                  "subnet": { "id": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/AzureFirewallSubnet" },
                  "privateIPAddress": "10.0.0.4"
                }
              }
            ]
            """;
        const string routesJson = """
            [
              {
                "properties": {
                  "nextHopType": "VirtualAppliance",
                  "nextHopIpAddress": "10.0.0.4"
                }
              },
              {
                "properties": {
                  "nextHopType": "VirtualAppliance",
                  "nextHopIpAddress": "10.0.0.5"
                }
              }
            ]
            """;
        const string subnetsJson = """
            [
              {
                "name": "AzureFirewallSubnet",
                "id": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/AzureFirewallSubnet",
                "properties": {
                  "routeTable": { "id": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/routeTables/rt01" }
                }
              },
              {
                "name": "app",
                "id": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/app",
                "properties": {
                  "routeTable": { "id": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/routeTables/rt01" }
                }
              }
            ]
            """;

        HostedAzureArmResourceRecord firewall = new(
            ResourceType: "Microsoft.Network/azureFirewalls",
            ResourceId: firewallId,
            Name: "fw01",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?> { ["ipConfigurations"] = ipConfigurationsJson });

        HostedAzureArmResourceRecord vnet = new(
            ResourceType: "Microsoft.Network/virtualNetworks",
            ResourceId: vnetId,
            Name: "vnet1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?> { ["subnets"] = subnetsJson });

        HostedAzureArmResourceRecord routeTable = new(
            ResourceType: "Microsoft.Network/routeTables",
            ResourceId: routeTableId,
            Name: "rt01",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?> { ["routes"] = routesJson });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([firewall, vnet, routeTable]);

        Assert.Contains(
            associations,
            row =>
                row.AssociationType == AzureInventoryRelationshipAssociationTypes.FirewallToSubnet
                && row.FromResourceId == firewallId
                && row.ToResourceId == firewallSubnetId);
        Assert.Contains(
            associations,
            row =>
                row.AssociationType == AzureInventoryRelationshipAssociationTypes.FirewallToSubnet
                && row.FromResourceId == firewallId
                && row.ToResourceId == appSubnetId);
        Assert.Equal(
            2,
            associations.Count(
                row =>
                    row.AssociationType == AzureInventoryRelationshipAssociationTypes.FirewallToSubnet));
    }

    [Fact]
    public void Build_emits_firewall_to_subnet_from_flattened_subnet_ids()
    {
        const string firewallId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/azureFirewalls/fw1";
        const string dataSubnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/AzureFirewallSubnet";
        const string managementSubnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/AzureFirewallManagementSubnet";

        HostedAzureArmResourceRecord firewall = new(
            ResourceType: "Microsoft.Network/azureFirewalls",
            ResourceId: firewallId,
            Name: "fw1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["ipConfiguration.subnet.id[0]"] = dataSubnetId,
                ["managementIpConfiguration.subnet.id"] = managementSubnetId,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([firewall]);

        Assert.Equal(2, associations.Count);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.FirewallToSubnet
                   && row.ToResourceId == dataSubnetId);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.FirewallToSubnet
                   && row.ToResourceId == managementSubnetId);
    }

    [Fact]
    public void Build_emits_application_gateway_to_api_management_backend_from_fqdn()
    {
        const string apimId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ApiManagement/service/apim1";
        const string agwId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/applicationGateways/agw1";
        const string backendPoolsJson = """
            [
              {
                "properties": {
                  "backendAddresses": [
                    { "fqdn": "apim1.azure-api.net" }
                  ]
                }
              }
            ]
            """;

        HostedAzureArmResourceRecord apim = new(
            ResourceType: "Microsoft.ApiManagement/service",
            ResourceId: apimId,
            Name: "apim1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>());

        HostedAzureArmResourceRecord agw = new(
            ResourceType: "Microsoft.Network/applicationGateways",
            ResourceId: agwId,
            Name: "agw1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["backendAddressPools"] = backendPoolsJson,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([apim, agw]);

        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.AgwToBackend
                   && row.FromResourceId == agwId
                   && row.ToResourceId == apimId);
    }

    [Fact]
    public void Build_emits_api_management_and_netapp_subnet_associations()
    {
        const string subnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/data";
        const string apimId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ApiManagement/service/apim1";
        const string volumeId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.NetApp/netAppAccounts/na1/capacityPools/pool1/volumes/vol1";

        HostedAzureArmResourceRecord apim = new(
            ResourceType: "Microsoft.ApiManagement/service",
            ResourceId: apimId,
            Name: "apim1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["virtualNetworkConfiguration.subnetResourceId"] = subnetId,
            });

        HostedAzureArmResourceRecord volume = new(
            ResourceType: "Microsoft.NetApp/netAppAccounts/capacityPools/volumes",
            ResourceId: volumeId,
            Name: "vol1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["subnetId"] = subnetId,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([apim, volume]);

        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.ApiManagementToSubnet
                   && row.ToResourceId == subnetId);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.NetAppVolumeToSubnet
                   && row.ToResourceId == subnetId);
    }

    [Fact]
    public void Build_emits_machine_learning_compute_to_subnet_association()
    {
        const string computeId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.MachineLearningServices/workspaces/ws1/computes/cluster1";
        const string subnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/ml";

        HostedAzureArmResourceRecord compute = new(
            ResourceType: "Microsoft.MachineLearningServices/workspaces/computes",
            ResourceId: computeId,
            Name: "cluster1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["subnetId"] = subnetId,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([compute]);

        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.MachineLearningComputeToSubnet
                   && row.FromResourceId == computeId
                   && row.ToResourceId == subnetId);
    }

    [Fact]
    public void Build_emits_flexible_server_subnet_and_private_dns_associations()
    {
        const string serverId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.DBforPostgreSQL/flexibleServers/pg1";
        const string subnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/data";
        const string zoneId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateDnsZones/privatelink.postgres.database.azure.com";

        HostedAzureArmResourceRecord server = new(
            ResourceType: "Microsoft.DBforPostgreSQL/flexibleServers",
            ResourceId: serverId,
            Name: "pg1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["delegatedSubnetResourceId"] = subnetId,
                ["privateDnsZoneArmResourceId"] = zoneId,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([server]);

        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.FlexibleServerToSubnet
                   && row.FromResourceId == serverId
                   && row.ToResourceId == subnetId);
        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.FlexibleServerToPrivateDnsZone
                   && row.FromResourceId == serverId
                   && row.ToResourceId == zoneId);
    }

    [Fact]
    public void Build_emits_logic_app_standard_subnet_from_site_config_property()
    {
        const string siteId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Web/sites/logic-standard";
        const string subnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/integration";

        HostedAzureArmResourceRecord site = new(
            ResourceType: "Microsoft.Web/sites",
            ResourceId: siteId,
            Name: "logic-standard",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["kind"] = "workflowapp",
                ["siteConfig.virtualNetworkSubnetId"] = subnetId,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([site]);

        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.AppServiceToSubnet
                   && row.FromResourceId == siteId
                   && row.ToResourceId == subnetId);
    }

    [Fact]
    public void Build_emits_subnet_service_endpoint_association_to_storage_in_resource_group()
    {
        const string subnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/data";
        const string storageId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/st1";

        HostedAzureArmResourceRecord vnet = new(
            ResourceType: "Microsoft.Network/virtualNetworks",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1",
            Name: "vnet1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["subnets"] = $$"""
                    [
                      {
                        "id": "{{subnetId}}",
                        "properties": {
                          "serviceEndpoints": [ { "service": "Microsoft.Storage" } ]
                        }
                      }
                    ]
                    """,
            });

        HostedAzureArmResourceRecord storage = new(
            ResourceType: "Microsoft.Storage/storageAccounts",
            ResourceId: storageId,
            Name: "st1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>());

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> subnetServiceRows =
            HostedAzureInventorySubnetServiceEndpointAssociationBuilder.Build([vnet, storage]);

        Assert.Contains(
            subnetServiceRows,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.SubnetServiceEndpoint
                   && row.FromResourceId == subnetId
                   && row.ToResourceId == storageId);
    }

    [Fact]
    public void Build_emits_private_dns_vnet_link_from_zone_embedded_virtual_network_links()
    {
        const string zoneId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateDnsZones/privatelink.blob.core.windows.net";
        const string vnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1";

        HostedAzureArmResourceRecord zone = new(
            ResourceType: "Microsoft.Network/privateDnsZones",
            ResourceId: zoneId,
            Name: "privatelink.blob.core.windows.net",
            Location: "global",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["virtualNetworkLinks"] = $$"""
                    [
                      {
                        "properties": {
                          "virtualNetwork": { "id": "{{vnetId}}" }
                        }
                      }
                    ]
                    """,
            });

        IReadOnlyList<HostedAzureArmNetworkAssociationRecord> associations =
            HostedAzureInventoryNetworkAssociationBuilder.Build([zone]);

        Assert.Contains(
            associations,
            row => row.AssociationType == AzureInventoryRelationshipAssociationTypes.PrivateDnsVnetLink
                   && row.FromResourceId == zoneId
                   && row.ToResourceId == vnetId);
    }
}
