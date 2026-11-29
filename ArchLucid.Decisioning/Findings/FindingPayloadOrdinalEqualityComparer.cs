using ArchLucid.Contracts.Findings;

namespace ArchLucid.Decisioning.Findings;

/// <summary>
///     Payload equality used by confluent merge, including ordered remediation recommendations.
/// </summary>
internal sealed class FindingPayloadOrdinalEqualityComparer : IEqualityComparer<Finding>
{
    public static FindingPayloadOrdinalEqualityComparer Instance { get; } = new();

    public bool Equals(Finding? x, Finding? y)
    {
        if (ReferenceEquals(x, y))
            return true;

        if (x is null || y is null)
            return false;

        return string.Equals(x.FindingType, y.FindingType, StringComparison.Ordinal)
               && string.Equals(x.Title, y.Title, StringComparison.Ordinal)
               && x.Severity == y.Severity
               && string.Equals(x.Rationale, y.Rationale, StringComparison.Ordinal)
               && string.Equals(x.Category, y.Category, StringComparison.Ordinal)
               && x.RecommendedActions.SequenceEqual(y.RecommendedActions, StringComparer.Ordinal);
    }

    public int GetHashCode(Finding obj)
    {
        ArgumentNullException.ThrowIfNull(obj);

        HashCode hash = new();
        hash.Add(obj.FindingType, StringComparer.Ordinal);
        hash.Add(obj.Title, StringComparer.Ordinal);
        hash.Add(obj.Severity);
        hash.Add(obj.Rationale, StringComparer.Ordinal);
        hash.Add(obj.Category, StringComparer.Ordinal);
        foreach (string action in obj.RecommendedActions)
            hash.Add(action, StringComparer.Ordinal);

        return hash.ToHashCode();
    }
}
