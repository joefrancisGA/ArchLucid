using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class AzureInventoryPrivateEndpointConnectionMaterializerTests
{
    [Fact]
    public void Materialize_emits_private_endpoint_edge_from_connections_json_without_flat_private_endpoint_id()
    {
        const string storageArmId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/st";
        const string privateEndpointArmId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateEndpoints/pe-storage";
        AzureExtractorExtendedResourceRow storage = new()
        {
            ResourceType = "Microsoft.Storage/storageAccounts",
            AzureResourceId = storageArmId,
            Properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["privateEndpointConnections"] = $$"""
                    [
                      {
                        "id": "{{storageArmId}}/privateEndpointConnections/conn1",
                        "properties": {
                          "privateLinkServiceConnectionState": { "status": "Approved" },
                          "privateEndpoint": { "id": "{{privateEndpointArmId}}" }
                        }
                      }
                    ]
                    """,
            },
        };

        AzureInventorySecurityEdgeMaterializeResult materialized = AzureInventorySecurityEdgeMaterializer.Materialize(
            [storage],
            [],
            [],
            [],
            [],
            [],
            federatedCredentialsFilePresent: false,
            [],
            entraGroupMembershipsFilePresent: false,
            [],
            effectiveNetworkControlsFilePresent: false);

        materialized.Relationships.Should().ContainSingle(relationship =>
            relationship.InferenceSource == GraphEdgeInferenceSources.InventoryPrivateEndpoint
            && relationship.FromAzureResourceId.Equals(privateEndpointArmId, StringComparison.OrdinalIgnoreCase)
            && relationship.ToAzureResourceId.Equals(storageArmId, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Materialize_emits_private_endpoint_edge_for_key_vault_connections_json()
    {
        const string vaultArmId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.KeyVault/vaults/kv";
        const string privateEndpointArmId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateEndpoints/pe-kv";
        AzureExtractorExtendedResourceRow vault = new()
        {
            ResourceType = "Microsoft.KeyVault/vaults",
            AzureResourceId = vaultArmId,
            Properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["privateEndpointConnections"] = $$"""
                    [
                      {
                        "id": "{{vaultArmId}}/privateEndpointConnections/conn1",
                        "properties": {
                          "privateLinkServiceConnectionState": { "status": "Approved" },
                          "privateEndpoint": { "id": "{{privateEndpointArmId}}" }
                        }
                      }
                    ]
                    """,
            },
        };

        AzureInventorySecurityEdgeMaterializeResult materialized = AzureInventorySecurityEdgeMaterializer.Materialize(
            [vault],
            [],
            [],
            [],
            [],
            [],
            federatedCredentialsFilePresent: false,
            [],
            entraGroupMembershipsFilePresent: false,
            [],
            effectiveNetworkControlsFilePresent: false);

        materialized.Relationships.Should().ContainSingle(relationship =>
            relationship.InferenceSource == GraphEdgeInferenceSources.InventoryPrivateEndpoint
            && relationship.FromAzureResourceId.Equals(privateEndpointArmId, StringComparison.OrdinalIgnoreCase)
            && relationship.ToAzureResourceId.Equals(vaultArmId, StringComparison.OrdinalIgnoreCase));
    }
}