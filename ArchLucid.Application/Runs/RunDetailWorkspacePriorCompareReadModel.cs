using ArchLucid.Persistence.Coordination.Compare;

namespace ArchLucid.Application.Runs;

/// <summary>Prior committed run comparison payload for the workspace-context bundle.</summary>
public sealed class RunDetailWorkspacePriorCompareReadModel
{
    public RunComparisonResult? Comparison
    {
        get;
        init;
    }

    public string? BlockedReason
    {
        get;
        init;
    }
}