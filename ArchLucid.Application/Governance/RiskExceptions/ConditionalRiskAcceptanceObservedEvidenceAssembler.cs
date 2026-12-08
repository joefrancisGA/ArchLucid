using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;

namespace ArchLucid.Application.Governance;

/// <summary>
/// Best-effort observed evidence for FND-138 offline evaluation until a dedicated producer exists.
/// Uses recorded basis plus optional inventory-bound operational dependency graph neighborhood.
/// </summary>
internal static class ConditionalRiskAcceptanceObservedEvidenceAssembler
{
    internal static ConditionalRiskAcceptanceConditionValidity.ObservedEvidence? TryAssemble(
        OperationalDependencyGraph? inventoryGraph,
        RiskExceptionConditionalApprovalBasis basis)
    {
        ArgumentNullException.ThrowIfNull(basis);

        HashSet<string> surfaces = new(
            ConditionalRiskAcceptanceSurfaceTokens.FromOriginalExposure(basis.OriginalExposure),
            StringComparer.Ordinal);

        ExpandSurfacesFromInventoryGraph(inventoryGraph, basis.ResourceId, surfaces);

        if (surfaces.Count == 0)
            return null;

        int risk = MapSeverityToRiskScore(basis.OriginalSeverity);

        return new ConditionalRiskAcceptanceConditionValidity.ObservedEvidence(
            surfaces.OrderBy(static token => token, StringComparer.Ordinal).ToArray(),
            risk,
            Array.Empty<bool>(),
            ControlValidUntilTick: null);
    }

    private static void ExpandSurfacesFromInventoryGraph(
        OperationalDependencyGraph? inventoryGraph,
        Guid resourceId,
        HashSet<string> surfaces)
    {
        if (inventoryGraph is null || resourceId == Guid.Empty)
            return;

        string resourceToken = resourceId.ToString("D");

        foreach (OperationalDependencyEdge edge in inventoryGraph.Edges)
        {
            if (!TouchesResource(edge, resourceToken))
                continue;

            AddSurfaceToken(surfaces, edge.DependentId);
            AddSurfaceToken(surfaces, edge.DependencyId);
        }
    }

    private static bool TouchesResource(OperationalDependencyEdge edge, string resourceToken) =>
        string.Equals(edge.DependentId, resourceToken, StringComparison.OrdinalIgnoreCase)
        || string.Equals(edge.DependencyId, resourceToken, StringComparison.OrdinalIgnoreCase);

    private static void AddSurfaceToken(HashSet<string> surfaces, string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return;

        surfaces.Add(token.Trim());
    }

    internal static int MapSeverityToRiskScore(FindingSeverity severity) =>
        severity switch
        {
            FindingSeverity.Info => 0,
            FindingSeverity.Warning => 10,
            FindingSeverity.Error => 20,
            FindingSeverity.Critical => 30,
            _ => 0,
        };
}