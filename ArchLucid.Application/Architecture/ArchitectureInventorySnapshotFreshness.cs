using ArchLucid.Contracts.Common;

namespace ArchLucid.Application.Architecture;

/// <summary>
///     AS-052 stale threshold for a bound Azure inventory snapshot.
///     Warn only — never auto-collect a replacement snapshot.
/// </summary>
public static class ArchitectureInventorySnapshotFreshness
{
    /// <summary>
    ///     Snapshots whose <c>CapturedUtc</c> is this old (or older) are labeled stale on the Working desk
    ///     and career export. Seven days matches inventory collection cadence; ROI cost-evidence uses a longer window.
    /// </summary>
    public static readonly TimeSpan StaleAfter = TimeSpan.FromDays(7);

    public const int StaleAfterDays = 7;

    public static bool IsStale(DateTime? capturedUtc, DateTime utcNow)
    {
        if (capturedUtc is null)
        {
            return false;
        }

        DateTime captured = StoredUtcTimestamp.Normalize(capturedUtc.Value);
        DateTime now = StoredUtcTimestamp.Normalize(utcNow);

        return now - captured >= StaleAfter;
    }
}
