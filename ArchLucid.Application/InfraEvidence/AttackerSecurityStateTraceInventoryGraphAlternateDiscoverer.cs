using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-154 — reachability-only alternates from inventory-graph sibling data-plane edges.</summary>
public static class AttackerSecurityStateTraceInventoryGraphAlternateDiscoverer
{
    public static void Apply(
        AttackerSecurityStateTraceResponse witnessTrace,
        SecurityEvidencePathRecord path,
        IReadOnlyList<SecurityEvidencePathHopRecord> witnessHops,
        ProjectScopeKey scope,
        InventoryPrivilegePathGraphSnapshot graph)
    {
        ArgumentNullException.ThrowIfNull(witnessTrace);
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(witnessHops);
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(graph);

        if (witnessTrace.Transitions.Count == 0)
        {
            return;
        }

        List<SecurityEvidencePathHopRecord> ordered = witnessHops
            .OrderBy(static hop => hop.HopOrdinal)
            .ToList();

        if (ordered.Count != witnessTrace.Transitions.Count)
        {
            return;
        }

        HashSet<string> existingKeys = AttackerSecurityStateTraceAlternateTransitionDiscoverer
            .BuildReachabilityKeys(witnessTrace);

        for (int index = 0; index < ordered.Count; index++)
        {
            if (witnessTrace.AlternateTransitions.Count
                >= AttackerSecurityStateTraceAlternateTransitionDiscoverer.MaxAlternateTransitions)
            {
                return;
            }

            SecurityEvidencePathHopRecord hop = ordered[index];

            if (!IsDataPlaneHop(hop))
            {
                continue;
            }

            if (!graph.OutgoingEdges.TryGetValue(hop.FromNodeId, out List<PrivilegePathEdge>? outgoing)
                || outgoing is null)
            {
                continue;
            }

            foreach (PrivilegePathEdge edge in outgoing)
            {
                if (!IsSiblingDataPlaneEdge(hop, edge))
                {
                    continue;
                }

                SecurityEvidencePathHopRecord alternateHop = MaterializeAlternateHop(hop, edge);
                List<SecurityEvidencePathHopRecord> alternatePathHops = ordered.ToList();
                alternatePathHops[index] = alternateHop;

                AttackerSecurityStateTraceResponse alternateTrace =
                    AttackerSecurityStateTraceProjector.Project(path, alternatePathHops, scope);

                if (index >= alternateTrace.Transitions.Count)
                {
                    continue;
                }

                AttackerSecurityStateTransition alternateTransition = alternateTrace.Transitions[index];

                if (!TryAddGraphAlternate(
                        witnessTrace,
                        alternateTransition,
                        edge.EdgeType,
                        index,
                        existingKeys))
                {
                    return;
                }
            }
        }
    }

    private static bool TryAddGraphAlternate(
        AttackerSecurityStateTraceResponse witnessTrace,
        AttackerSecurityStateTransition alternateTransition,
        string edgeType,
        int hopIndex,
        HashSet<string> existingKeys)
    {
        if (witnessTrace.AlternateTransitions.Count
            >= AttackerSecurityStateTraceAlternateTransitionDiscoverer.MaxAlternateTransitions)
        {
            return false;
        }

        string key = $"{AttackerSecurityStateTraceAlternateTransitionDiscoverer.ReachabilityKeyFor(alternateTransition)}\u001f{edgeType}";

        if (!existingKeys.Add(key))
        {
            return true;
        }

        string transitionId = $"graph-alt-{edgeType}-{hopIndex}";
        witnessTrace.AlternateTransitions.Add(
            AttackerSecurityStateTraceAlternateTransitionDiscoverer.CloneWithTransitionId(
                alternateTransition,
                transitionId));

        return true;
    }

    private static bool IsDataPlaneHop(SecurityEvidencePathHopRecord hop) =>
        hop.EdgeType.Equals(GraphEdgeTypes.CanRead, StringComparison.OrdinalIgnoreCase)
        || hop.EdgeType.Equals(GraphEdgeTypes.CanWrite, StringComparison.OrdinalIgnoreCase);

    private static bool IsSiblingDataPlaneEdge(SecurityEvidencePathHopRecord witnessHop, PrivilegePathEdge edge) =>
        (edge.EdgeType.Equals(GraphEdgeTypes.CanRead, StringComparison.OrdinalIgnoreCase)
         || edge.EdgeType.Equals(GraphEdgeTypes.CanWrite, StringComparison.OrdinalIgnoreCase))
        && string.Equals(edge.ToNodeId, witnessHop.ToNodeId, StringComparison.OrdinalIgnoreCase)
        && !edge.EdgeType.Equals(witnessHop.EdgeType, StringComparison.OrdinalIgnoreCase);

    private static SecurityEvidencePathHopRecord MaterializeAlternateHop(
        SecurityEvidencePathHopRecord witnessHop,
        PrivilegePathEdge edge) =>
        new()
        {
            HopRowId = witnessHop.HopRowId,
            PathId = witnessHop.PathId,
            TenantId = witnessHop.TenantId,
            HopOrdinal = witnessHop.HopOrdinal,
            FromNodeId = edge.FromNodeId,
            ToNodeId = edge.ToNodeId,
            EdgeType = edge.EdgeType,
            ProvenanceKind = edge.ProvenanceKind,
            HopConfidenceBand = witnessHop.HopConfidenceBand,
            InferenceSource = edge.InferenceSource ?? witnessHop.InferenceSource,
            EvidenceReference = witnessHop.EvidenceReference,
        };
}