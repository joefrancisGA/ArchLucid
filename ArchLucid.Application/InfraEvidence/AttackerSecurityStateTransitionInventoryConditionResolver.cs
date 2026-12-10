using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>
/// FND-152 slice 2 — derive transition preconditions from inventory-backed hop inference (no live Entra calls).
/// </summary>
public static class AttackerSecurityStateTransitionInventoryConditionResolver
{
    private const string UnresolvedPrincipal = "unresolved";

    public static string ResolveConditionKind(
        SecurityEvidencePathHopRecord hop,
        string principal,
        string nextPrincipal)
    {
        ArgumentNullException.ThrowIfNull(hop);

        if (hop.HopConfidenceBand == PathConfidenceBand.InsufficientEvidence)
        {
            return AttackerSecurityStateConditionKind.Unknown;
        }

        if (string.Equals(principal, UnresolvedPrincipal, StringComparison.Ordinal)
            || string.Equals(nextPrincipal, UnresolvedPrincipal, StringComparison.Ordinal))
        {
            return AttackerSecurityStateConditionKind.Unknown;
        }

        if (hop.ProvenanceKind == ProvenanceKind.AiInference)
        {
            return AttackerSecurityStateConditionKind.Unknown;
        }

        if (string.Equals(hop.EdgeType, "unknown-role-actions", StringComparison.Ordinal))
        {
            return AttackerSecurityStateConditionKind.Unknown;
        }

        if (IsInventoryEffectiveAuthorizationHop(hop))
        {
            return hop.ProvenanceKind switch
            {
                ProvenanceKind.ObservedFact => AttackerSecurityStateConditionKind.Met,
                ProvenanceKind.DerivedFact => AttackerSecurityStateConditionKind.Met,
                _ => AttackerSecurityStateConditionKind.Unknown,
            };
        }

        return AttackerSecurityStateConditionKind.Met;
    }

    private static bool IsInventoryEffectiveAuthorizationHop(SecurityEvidencePathHopRecord hop)
    {
        string? inferenceSource = hop.InferenceSource?.Trim();

        if (string.IsNullOrEmpty(inferenceSource))
        {
            return false;
        }

        if (string.Equals(inferenceSource, GraphEdgeInferenceSources.InventoryRbacAssignment, StringComparison.Ordinal)
            || string.Equals(inferenceSource, GraphEdgeInferenceSources.InventoryRbacDataPlaneMap, StringComparison.Ordinal)
            || string.Equals(inferenceSource, GraphEdgeInferenceSources.InventoryGrantRole, StringComparison.Ordinal)
            || string.Equals(inferenceSource, GraphEdgeInferenceSources.InventoryAddCredential, StringComparison.Ordinal)
            || string.Equals(inferenceSource, GraphEdgeInferenceSources.InventoryControlToDataConversion, StringComparison.Ordinal))
        {
            return true;
        }

        return hop.EdgeType switch
        {
            GraphEdgeTypes.HasRole or GraphEdgeTypes.CanRead or GraphEdgeTypes.CanWrite or GraphEdgeTypes.CanGrantRole
                => true,
            _ => false,
        };
    }
}