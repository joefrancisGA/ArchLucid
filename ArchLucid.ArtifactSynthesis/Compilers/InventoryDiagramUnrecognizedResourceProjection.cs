using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.ArtifactSynthesis.Compilers;

/// <summary>Retains observed relationships without attributing modeled topology to unsupported inventory types.</summary>
internal static class InventoryDiagramUnrecognizedResourceProjection
{
    public static void Apply(DiagramAst ast, GraphSnapshot graph)
    {
        HashSet<string> seeds = graph.Nodes
            .Where(node => node.Properties.GetValueOrDefault(InventoryDiagramOrphanedStatePropertyKeys.UnrecognizedInventoryType) == "true")
            .Select(node => node.NodeId).ToHashSet(StringComparer.Ordinal);

        if (seeds.Count == 0)
            return;

        DiagramNode[] generic = ast.Nodes.Where(node => node.SeedNodeId is { } seed && seeds.Contains(seed)).ToArray();
        HashSet<string> nodeIds = generic.Select(node => node.NodeId).ToHashSet(StringComparer.Ordinal);
        ast.Edges.RemoveAll(edge => !edge.IsLayoutOnly
            && (nodeIds.Contains(edge.FromNodeId) || nodeIds.Contains(edge.ToNodeId))
            && edge.ProvenanceKind != nameof(ProvenanceKind.ObservedFact));

        HashSet<string> observed = ast.Edges.Where(edge => !edge.IsLayoutOnly && edge.ProvenanceKind == nameof(ProvenanceKind.ObservedFact))
            .SelectMany(edge => new[] { edge.FromNodeId, edge.ToNodeId }).ToHashSet(StringComparer.Ordinal);

        foreach (DiagramNode node in generic)
        {
            bool hasObservedLink = observed.Contains(node.NodeId);
            node.ConnectionState = hasObservedLink ? InventoryDiagramConnectionState.Connected : InventoryDiagramConnectionState.Unknown;
            node.ConnectionStateMessage = null;
            node.UnresolvedRelationshipDetails =
            [
                "Unrecognized inventory resource type. The provider's recorded type is shown.",
                hasObservedLink
                    ? "Only observed relationships are shown for this resource."
                    : "Topology is unavailable for this resource. No observed link is not proof of no connection.",
            ];
        }
    }
}
