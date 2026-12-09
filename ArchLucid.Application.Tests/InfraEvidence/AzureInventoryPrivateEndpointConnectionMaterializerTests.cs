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

    [Fact]
    public void Materialize_emits_private_endpoint_edge_for_container_registry_connections_json()
    {
        const string registryArmId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ContainerRegistry/registries/acr1";
        const string privateEndpointArmId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateEndpoints/pe-acr";
        AzureExtractorExtendedResourceRow registry = CreatePeConnectionResource(
            "Microsoft.ContainerRegistry/registries",
            registryArmId,
            privateEndpointArmId);

        AssertPrivateEndpointEdge(registry, registryArmId, privateEndpointArmId);
    }

    [Fact]
    public void Materialize_emits_private_endpoint_edge_for_storage_account_table_connections_json()
    {
        const string storageArmId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/st1";
        const string privateEndpointArmId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateEndpoints/pe-st-table";
        AzureExtractorExtendedResourceRow storage = CreatePeConnectionResource(
            "Microsoft.Storage/storageAccounts",
            storageArmId,
            privateEndpointArmId,
            groupId: "table");

        AssertPrivateEndpointEdge(storage, storageArmId, privateEndpointArmId);
    }

    [Fact]
    public void Materialize_emits_private_endpoint_edge_for_redis_cache_connections_json()
    {
        const string redisArmId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Cache/redis/rd1";
        const string privateEndpointArmId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateEndpoints/pe-redis";
        AzureExtractorExtendedResourceRow redis = CreatePeConnectionResource(
            "Microsoft.Cache/redis",
            redisArmId,
            privateEndpointArmId);

        AssertPrivateEndpointEdge(redis, redisArmId, privateEndpointArmId);
    }

    [Fact]
    public void Materialize_emits_private_endpoint_edge_for_cognitive_account_connections_json()
    {
        const string accountArmId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/cog1";
        const string privateEndpointArmId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateEndpoints/pe-cog";
        AzureExtractorExtendedResourceRow account = CreatePeConnectionResource(
            "Microsoft.CognitiveServices/accounts",
            accountArmId,
            privateEndpointArmId);

        AssertPrivateEndpointEdge(account, accountArmId, privateEndpointArmId);
    }

    private static AzureExtractorExtendedResourceRow CreatePeConnectionResource(
        string resourceType,
        string resourceArmId,
        string privateEndpointArmId,
        string? groupId = null)
    {
        string groupIdJson = string.IsNullOrWhiteSpace(groupId)
            ? string.Empty
            : $$""", "groupIds": [ "{{groupId}}" ]""";

        return new AzureExtractorExtendedResourceRow
        {
            ResourceType = resourceType,
            AzureResourceId = resourceArmId,
            Properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["privateEndpointConnections"] = $$"""
                    [
                      {
                        "id": "{{resourceArmId}}/privateEndpointConnections/conn1",
                        "properties": {
                          "privateLinkServiceConnectionState": { "status": "Approved" },
                          "privateEndpoint": { "id": "{{privateEndpointArmId}}" }{{groupIdJson}}
                        }
                      }
                    ]
                    """,
            },
        };
    }

    private static void AssertPrivateEndpointEdge(
        AzureExtractorExtendedResourceRow resource,
        string resourceArmId,
        string privateEndpointArmId)
    {
        AzureInventorySecurityEdgeMaterializeResult materialized = AzureInventorySecurityEdgeMaterializer.Materialize(
            [resource],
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
            && relationship.ToAzureResourceId.Equals(resourceArmId, StringComparison.OrdinalIgnoreCase));
    }
}