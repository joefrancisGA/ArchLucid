using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Xunit;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class AzureInventoryIngestRelationshipPolicyTests
{
    [Fact]
    public void ExcludeHumanDeclaredOnlyEdges_removes_influenced_by_from_collector_output()
    {
        IReadOnlyList<AzureInventoryResourceRelationshipWrite> relationships =
        [
            new()
            {
                FromAzureResourceId = "influence://declared-source/test",
                ToAzureResourceId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/a",
                RelationshipType = GraphEdgeTypes.InfluencedBy,
                ProvenanceKind = ProvenanceKind.ObservedFact,
            },
            new()
            {
                FromAzureResourceId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa",
                ToAzureResourceId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.KeyVault/vaults/kv",
                RelationshipType = GraphEdgeTypes.CanRead,
                ProvenanceKind = ProvenanceKind.ObservedFact,
            },
        ];

        IReadOnlyList<AzureInventoryResourceRelationshipWrite> filtered =
            AzureInventoryIngestRelationshipPolicy.ExcludeHumanDeclaredOnlyEdges(relationships);

        filtered.Should().ContainSingle(relationship => relationship.RelationshipType == GraphEdgeTypes.CanRead);
    }
}