using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.Runs;

/// <inheritdoc cref="IRunDetailWorkspaceContextBundleReadService" />
public sealed class RunDetailWorkspaceContextBundleReadService(
    IAuthorityQueryService queryService,
    IRunDetailWorkspacePriorCompareReadService workspacePriorCompareReadService) : IRunDetailWorkspaceContextBundleReadService
{
    private const int DeferredProjectRunTake = 60;

    private readonly IAuthorityQueryService _queryService =
        queryService ?? throw new ArgumentNullException(nameof(queryService));

    private readonly IRunDetailWorkspacePriorCompareReadService _workspacePriorCompareReadService =
        workspacePriorCompareReadService
        ?? throw new ArgumentNullException(nameof(workspacePriorCompareReadService));

    public async Task<RunDetailWorkspaceContextBundleReadModel?> BuildAsync(
        ScopeContext scope,
        Guid runId,
        IRunDetailPageBundleShareAccess shareAccess,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(shareAccess);

        RunSummaryDto? currentRun = await _queryService
            .GetRunSummaryAsync(scope, runId, cancellationToken)
            .ConfigureAwait(false);

        if (currentRun is null)
            return null;

        IReadOnlyList<RunSummaryDto> projectRuns = await _queryService
            .ListRunsByProjectAsync(scope, currentRun.ProjectId, DeferredProjectRunTake, cancellationToken)
            .ConfigureAwait(false);

        RunSummaryDto? priorCommittedRun = await _queryService
            .GetPriorCommittedRunSummaryBeforeCurrentAsync(
                scope,
                runId,
                currentRun.ProjectId,
                currentRun.CreatedUtc,
                cancellationToken)
            .ConfigureAwait(false);

        IReadOnlyList<RunSummaryDto> visibleProjectRuns = await FilterVisibleProjectRunsAsync(
                scope,
                runId,
                projectRuns,
                shareAccess,
                cancellationToken)
            .ConfigureAwait(false);

        if (priorCommittedRun is not null && priorCommittedRun.RunId != runId)
        {
            bool canReadPrior = await shareAccess
                .CanReadRunAsync(scope, priorCommittedRun.RunId, cancellationToken)
                .ConfigureAwait(false);

            if (!canReadPrior)
                priorCommittedRun = null;
        }

        RunDetailWorkspacePriorCompareReadModel? priorCompare = null;

        if (priorCommittedRun is not null)
        {
            priorCompare = await _workspacePriorCompareReadService
                .LoadAsync(scope, priorCommittedRun.RunId, runId, cancellationToken)
                .ConfigureAwait(false);
        }

        return new RunDetailWorkspaceContextBundleReadModel
        {
            RecentProjectRuns = visibleProjectRuns,
            PriorCommittedRunId = priorCommittedRun?.RunId,
            PriorCommittedRunCreatedUtc = priorCommittedRun?.CreatedUtc,
            PriorCompare = priorCompare,
        };
    }

    private static async Task<IReadOnlyList<RunSummaryDto>> FilterVisibleProjectRunsAsync(
        ScopeContext scope,
        Guid runId,
        IReadOnlyList<RunSummaryDto> projectRuns,
        IRunDetailPageBundleShareAccess shareAccess,
        CancellationToken cancellationToken)
    {
        Dictionary<Guid, bool> readableArchitectures = new();
        List<RunSummaryDto> visibleProjectRuns = [];

        foreach (RunSummaryDto candidate in projectRuns)
        {
            if (candidate.RunId == runId || candidate.ArchitectureId is not Guid architectureId)
            {
                visibleProjectRuns.Add(candidate);
                continue;
            }

            if (!readableArchitectures.TryGetValue(architectureId, out bool canRead))
            {
                canRead = await shareAccess
                    .CanReadArchitectureAsync(scope, architectureId, cancellationToken)
                    .ConfigureAwait(false);
                readableArchitectures.Add(architectureId, canRead);
            }

            if (canRead)
                visibleProjectRuns.Add(candidate);
        }

        return visibleProjectRuns;
    }
}