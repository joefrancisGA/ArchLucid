namespace ArchLucid.Core.InfraEvidence.Temporal;

/// <summary>Order refresh targets so higher-impact subjects are tried first within the attempt budget.</summary>
public static class TemporalRecollectionImpactOrdering
{
    public static IReadOnlyList<TemporalRequirement> OrderForImpact(
        IReadOnlyList<TemporalRequirement> requirements,
        IReadOnlyDictionary<Guid, int>? hopOrdinalByResourceId = null)
    {
        ArgumentNullException.ThrowIfNull(requirements);

        if (requirements.Count <= 1)
            return requirements;

        return requirements
            .OrderByDescending(r => hopOrdinalByResourceId is not null && hopOrdinalByResourceId.TryGetValue(r.ResourceId, out int ordinal)
                ? ordinal
                : 0)
            .ThenBy(r => r.ResourceId)
            .ThenBy(r => r.AssertionKey, StringComparer.Ordinal)
            .ToArray();
    }
}