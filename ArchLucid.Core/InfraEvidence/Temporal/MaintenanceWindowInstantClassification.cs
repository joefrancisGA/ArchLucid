namespace ArchLucid.Core.InfraEvidence.Temporal;

/// <summary>Half-open [from, to) placement of an assessment instant against authorized maintenance windows.</summary>
public static class MaintenanceWindowInstantClassification
{
    public enum Placement
    {
        OutsideAllWindows,
        InsideSingleWindow,
        AmbiguousOverlap,
    }

    public sealed record WindowBounds(DateTimeOffset FromUtc, DateTimeOffset ToUtc);

    public static Placement Classify(IReadOnlyList<WindowBounds> windows, DateTimeOffset instantUtc)
    {
        if (instantUtc == default || instantUtc.Offset != TimeSpan.Zero)
            return Placement.OutsideAllWindows;

        if (windows is null || windows.Count == 0)
            return Placement.OutsideAllWindows;

        int containing = 0;

        foreach (WindowBounds window in windows)
        {
            if (window is null)
                continue;

            if (!IsHalfOpenWindow(window.FromUtc, window.ToUtc))
                continue;

            if (window.FromUtc <= instantUtc && instantUtc < window.ToUtc)
                containing++;
        }

        return containing switch
        {
            0 => Placement.OutsideAllWindows,
            1 => Placement.InsideSingleWindow,
            _ => Placement.AmbiguousOverlap,
        };
    }

    private static bool IsHalfOpenWindow(DateTimeOffset fromUtc, DateTimeOffset toUtc) =>
        fromUtc != default && toUtc != default && fromUtc.Offset == TimeSpan.Zero && toUtc.Offset == TimeSpan.Zero &&
        fromUtc < toUtc;
}