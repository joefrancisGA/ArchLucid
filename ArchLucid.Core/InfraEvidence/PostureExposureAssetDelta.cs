namespace ArchLucid.Core.InfraEvidence;

/// <summary>Asset-level exposure delta between two comparable posture observations. Counts identities, not severities.</summary>
public static class PostureExposureAssetDelta
{
    public const string CriticalityMethodUnavailable = "unavailable";
    public const string CriticalityValueCritical = "critical";

    public sealed record Result(Guid[] NewlyExposed, Guid[] Resolved, Guid[] NewlyExposedCritical);

    public static Result Compare(PostureLedger.Exposure[] baseline, PostureLedger.Exposure[] latest)
    {
        ArgumentNullException.ThrowIfNull(baseline);
        ArgumentNullException.ThrowIfNull(latest);

        Dictionary<Guid, PostureLedger.Exposure> baselineByAsset = baseline
            .GroupBy(item => item.AssetId)
            .ToDictionary(group => group.Key, group => group.First());
        Dictionary<Guid, PostureLedger.Exposure> latestByAsset = latest
            .GroupBy(item => item.AssetId)
            .ToDictionary(group => group.Key, group => group.First());

        Guid[] newlyExposed = latestByAsset.Keys.Where(id => !baselineByAsset.ContainsKey(id)).Order().ToArray();
        Guid[] resolved = baselineByAsset.Keys.Where(id => !latestByAsset.ContainsKey(id)).Order().ToArray();
        Guid[] newlyCritical = newlyExposed
            .Where(id => IsEvidencedCritical(latestByAsset[id]))
            .ToArray();

        return new(newlyExposed, resolved, newlyCritical);
    }

    public static bool IsEvidencedCritical(PostureLedger.Exposure exposure)
    {
        ArgumentNullException.ThrowIfNull(exposure);

        if (string.IsNullOrWhiteSpace(exposure.CriticalityMethodId)
            || string.Equals(exposure.CriticalityMethodId, CriticalityMethodUnavailable, StringComparison.Ordinal))
            return false;

        return string.Equals(exposure.CriticalityValue, CriticalityValueCritical, StringComparison.OrdinalIgnoreCase);
    }
}