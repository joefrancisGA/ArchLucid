using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>FND-154 — inventory-graph alternate edge parity with privilege enumerator semantics.</summary>
internal static class InventoryPrivilegePathGraphAlternateEdgeParity
{
    public static bool IsWitnessHopEligible(SecurityEvidencePathHopRecord hop) =>
        hop.EdgeType.Equals(GraphEdgeTypes.CanRead, StringComparison.OrdinalIgnoreCase)
        || hop.EdgeType.Equals(GraphEdgeTypes.CanWrite, StringComparison.OrdinalIgnoreCase)
        || hop.EdgeType.Equals(GraphEdgeTypes.CanControlCode, StringComparison.OrdinalIgnoreCase)
        || hop.EdgeType.Equals(GraphEdgeTypes.CanAddCredential, StringComparison.OrdinalIgnoreCase);

    public static string? TryResolveRoleScopeNodeId(
        IReadOnlyList<SecurityEvidencePathHopRecord> orderedWitnessHops,
        int hopIndex)
    {
        for (int index = hopIndex - 1; index >= 0; index--)
        {
            SecurityEvidencePathHopRecord prior = orderedWitnessHops[index];

            if (prior.EdgeType.Equals(GraphEdgeTypes.HasRole, StringComparison.OrdinalIgnoreCase))
            {
                return prior.ToNodeId;
            }
        }

        return null;
    }

    public static bool IsInventoryGraphAlternateEdge(
        SecurityEvidencePathHopRecord witnessHop,
        PrivilegePathEdge edge,
        string? roleScopeNodeId)
    {
        if (!string.Equals(edge.FromNodeId, witnessHop.FromNodeId, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (edge.EdgeType.Equals(witnessHop.EdgeType, StringComparison.OrdinalIgnoreCase)
            && string.Equals(edge.ToNodeId, witnessHop.ToNodeId, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (IsSameTargetAlternateEdge(witnessHop, edge))
        {
            return true;
        }

        if (IsDescendantControlToDataAlternateEdge(witnessHop, edge, roleScopeNodeId))
        {
            return true;
        }

        return IsCredentialReadSiblingAlternateEdge(witnessHop, edge);
    }

    private static bool IsSameTargetAlternateEdge(
        SecurityEvidencePathHopRecord witnessHop,
        PrivilegePathEdge edge) =>
        string.Equals(edge.ToNodeId, witnessHop.ToNodeId, StringComparison.OrdinalIgnoreCase)
        && IsSupportedAlternateEdgeTypePair(witnessHop.EdgeType, edge.EdgeType);

    private static bool IsSupportedAlternateEdgeTypePair(string witnessEdgeType, string alternateEdgeType)
    {
        if (IsReadWritePair(witnessEdgeType, alternateEdgeType))
        {
            return true;
        }

        if (witnessEdgeType.Equals(GraphEdgeTypes.CanControlCode, StringComparison.OrdinalIgnoreCase))
        {
            return alternateEdgeType.Equals(GraphEdgeTypes.CanRead, StringComparison.OrdinalIgnoreCase)
                || alternateEdgeType.Equals(GraphEdgeTypes.CanWrite, StringComparison.OrdinalIgnoreCase);
        }

        if (alternateEdgeType.Equals(GraphEdgeTypes.CanControlCode, StringComparison.OrdinalIgnoreCase))
        {
            return witnessEdgeType.Equals(GraphEdgeTypes.CanRead, StringComparison.OrdinalIgnoreCase)
                || witnessEdgeType.Equals(GraphEdgeTypes.CanWrite, StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    private static bool IsReadWritePair(string witnessEdgeType, string alternateEdgeType) =>
        (witnessEdgeType.Equals(GraphEdgeTypes.CanRead, StringComparison.OrdinalIgnoreCase)
         && alternateEdgeType.Equals(GraphEdgeTypes.CanWrite, StringComparison.OrdinalIgnoreCase))
        || (witnessEdgeType.Equals(GraphEdgeTypes.CanWrite, StringComparison.OrdinalIgnoreCase)
            && alternateEdgeType.Equals(GraphEdgeTypes.CanRead, StringComparison.OrdinalIgnoreCase));

    private static bool IsDescendantControlToDataAlternateEdge(
        SecurityEvidencePathHopRecord witnessHop,
        PrivilegePathEdge edge,
        string? roleScopeNodeId)
    {
        if (string.IsNullOrWhiteSpace(roleScopeNodeId))
        {
            return false;
        }

        if (!IsDataPlaneEdgeType(witnessHop.EdgeType) || !IsDataPlaneEdgeType(edge.EdgeType))
        {
            return false;
        }

        if (!IsControlToDataInferenceSource(witnessHop.InferenceSource)
            && !IsControlToDataInferenceSource(edge.InferenceSource))
        {
            return false;
        }

        if (!ArmResourceIdNormalizer.IsDescendantOf(witnessHop.ToNodeId, roleScopeNodeId)
            || !ArmResourceIdNormalizer.IsDescendantOf(edge.ToNodeId, roleScopeNodeId))
        {
            return false;
        }

        return !string.Equals(edge.ToNodeId, witnessHop.ToNodeId, StringComparison.OrdinalIgnoreCase)
            || !edge.EdgeType.Equals(witnessHop.EdgeType, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsCredentialReadSiblingAlternateEdge(
        SecurityEvidencePathHopRecord witnessHop,
        PrivilegePathEdge edge)
    {
        if (!string.Equals(edge.ToNodeId, witnessHop.ToNodeId, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (witnessHop.EdgeType.Equals(GraphEdgeTypes.CanAddCredential, StringComparison.OrdinalIgnoreCase)
            && edge.EdgeType.Equals(GraphEdgeTypes.CanRead, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (edge.EdgeType.Equals(GraphEdgeTypes.CanAddCredential, StringComparison.OrdinalIgnoreCase)
            && witnessHop.EdgeType.Equals(GraphEdgeTypes.CanRead, StringComparison.OrdinalIgnoreCase)
            && IsAppSettingsConnectionStringConversion(witnessHop.InferenceSource))
        {
            return true;
        }

        return false;
    }

    private static bool IsDataPlaneEdgeType(string edgeType) =>
        edgeType.Equals(GraphEdgeTypes.CanRead, StringComparison.OrdinalIgnoreCase)
        || edgeType.Equals(GraphEdgeTypes.CanWrite, StringComparison.OrdinalIgnoreCase);

    internal static bool IsControlToDataInferenceSource(string? inferenceSource)
    {
        if (string.IsNullOrWhiteSpace(inferenceSource))
        {
            return false;
        }

        if (inferenceSource.Equals(
                GraphEdgeInferenceSources.InventoryControlToDataConversion,
                StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        string prefix = GraphEdgeInferenceSources.InventoryControlToDataConversion
            + GraphEdgeInferenceSources.InferenceSourceQualifierSeparator;

        return inferenceSource.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsAppSettingsConnectionStringConversion(string? inferenceSource)
    {
        if (!GraphEdgeInferenceSources.TrySplitQualifier(inferenceSource, out string baseSource, out string? qualifier))
        {
            return false;
        }

        return baseSource.Equals(GraphEdgeInferenceSources.InventoryControlToDataConversion, StringComparison.OrdinalIgnoreCase)
            && string.Equals(qualifier, "app-settings-connection-string", StringComparison.OrdinalIgnoreCase);
    }
}