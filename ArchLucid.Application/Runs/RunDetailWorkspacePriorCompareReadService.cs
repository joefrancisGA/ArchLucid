using ArchLucid.Application.Analysis;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Coordination.Compare;

namespace ArchLucid.Application.Runs;

/// <inheritdoc cref="IRunDetailWorkspacePriorCompareReadService" />
public sealed class RunDetailWorkspacePriorCompareReadService(
    ICompareRunsApplicationFacade compareRunsFacade,
    IAuthorityCompareService compareService) : IRunDetailWorkspacePriorCompareReadService
{
    private readonly ICompareRunsApplicationFacade _compareRunsFacade =
        compareRunsFacade ?? throw new ArgumentNullException(nameof(compareRunsFacade));

    private readonly IAuthorityCompareService _compareService =
        compareService ?? throw new ArgumentNullException(nameof(compareService));

    public async Task<RunDetailWorkspacePriorCompareReadModel> LoadAsync(
        ScopeContext scope,
        Guid priorRunId,
        Guid currentRunId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        ScopedRunPairLoadResult loadResult = await _compareRunsFacade
            .LoadScopedRunPairAsync(
                priorRunId.ToString("N"),
                currentRunId.ToString("N"),
                cancellationToken)
            .ConfigureAwait(false);

        string? blockedReason = RunDetailPriorCompareBlockedReasonMapper.Map(loadResult);

        if (blockedReason is not null || loadResult.Outcome != ScopedRunPairLoadOutcome.Success)
        {
            return new RunDetailWorkspacePriorCompareReadModel { BlockedReason = blockedReason };
        }

        RunComparisonResult? comparison = await _compareService
            .CompareRunsAsync(scope, priorRunId, currentRunId, cancellationToken)
            .ConfigureAwait(false);

        return new RunDetailWorkspacePriorCompareReadModel { Comparison = comparison };
    }
}