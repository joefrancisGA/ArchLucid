using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.Runs;

/// <summary>Workspace-context bundle payload after project-run visibility filtering.</summary>
public sealed class RunDetailWorkspaceContextBundleReadModel
{
    public IReadOnlyList<RunSummaryDto> RecentProjectRuns
    {
        get;
        init;
    } = [];

    public Guid? PriorCommittedRunId
    {
        get;
        init;
    }

    public DateTime? PriorCommittedRunCreatedUtc
    {
        get;
        init;
    }

    public RunDetailWorkspacePriorCompareReadModel? PriorCompare
    {
        get;
        init;
    }
}