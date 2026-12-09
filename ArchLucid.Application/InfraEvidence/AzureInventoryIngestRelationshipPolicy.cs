using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Filters collector-produced relationships that must never be persisted from Azure inventory (FND-190).</summary>
public static class AzureInventoryIngestRelationshipPolicy
{
    public static IReadOnlyList<AzureInventoryResourceRelationshipWrite> ExcludeHumanDeclaredOnlyEdges(
        IReadOnlyList<AzureInventoryResourceRelationshipWrite> relationships)
    {
        ArgumentNullException.ThrowIfNull(relationships);

        if (relationships.Count == 0)
        {
            return relationships;
        }

        List<AzureInventoryResourceRelationshipWrite> filtered = [];

        foreach (AzureInventoryResourceRelationshipWrite relationship in relationships)
        {
            if (string.Equals(relationship.RelationshipType, GraphEdgeTypes.InfluencedBy, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            filtered.Add(relationship);
        }

        return filtered;
    }
}