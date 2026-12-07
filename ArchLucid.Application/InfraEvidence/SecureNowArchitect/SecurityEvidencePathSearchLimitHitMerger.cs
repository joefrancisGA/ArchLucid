using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>
/// Continuation must not drop first-page depth/fan-out caps when the continuation page only
/// reports path-count limits. First-page MaxPaths alone is cleared when continuation finishes
/// without hitting MaxPaths again (the reason for continuing was overcome).
/// </summary>
internal static class SecurityEvidencePathSearchLimitHitMerger
{
    public static IReadOnlyList<SecurityEvidencePathSearchLimitHit> Merge(
        IReadOnlyList<SecurityEvidencePathSearchLimitHit> firstPage,
        IReadOnlyList<SecurityEvidencePathSearchLimitHit> continuationPage)
    {
        ArgumentNullException.ThrowIfNull(firstPage);
        ArgumentNullException.ThrowIfNull(continuationPage);

        Dictionary<SecurityEvidencePathSearchLimitKind, SecurityEvidencePathSearchLimitHit> byKind = new();

        foreach (SecurityEvidencePathSearchLimitHit hit in firstPage.Concat(continuationPage))
        {
            if (byKind.TryGetValue(hit.Kind, out SecurityEvidencePathSearchLimitHit? existing))
            {
                byKind[hit.Kind] = new SecurityEvidencePathSearchLimitHit
                {
                    Kind = hit.Kind,
                    LimitValue = Math.Max(existing.LimitValue, hit.LimitValue),
                    PathsEmitted = Math.Max(existing.PathsEmitted, hit.PathsEmitted),
                };
                continue;
            }

            byKind[hit.Kind] = hit;
        }

        // Continuation without MaxPaths means the first-page path cap was fully worked through.
        if (!continuationPage.Any(hit => hit.Kind == SecurityEvidencePathSearchLimitKind.MaxPaths))
            byKind.Remove(SecurityEvidencePathSearchLimitKind.MaxPaths);

        return byKind.Values
            .OrderBy(hit => hit.Kind)
            .ToArray();
    }
}
