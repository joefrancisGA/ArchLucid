using ArchLucid.Application.Audit;
using ArchLucid.Contracts.Runs;
using ArchLucid.Core.Persistence.ApplicationPorts.Runs;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.Runs;

/// <inheritdoc cref="IRunDetailTimelinesBundleReadService" />
public sealed class RunDetailTimelinesBundleReadService(
    IRunPipelineAuditTimelineService pipelineAuditTimeline,
    IRunRepository runRepository,
    IRunStageOutcomesRepository runStageOutcomesRepository) : IRunDetailTimelinesBundleReadService
{
    private readonly IRunPipelineAuditTimelineService _pipelineAuditTimeline =
        pipelineAuditTimeline ?? throw new ArgumentNullException(nameof(pipelineAuditTimeline));

    private readonly IRunRepository _runRepository =
        runRepository ?? throw new ArgumentNullException(nameof(runRepository));

    private readonly IRunStageOutcomesRepository _runStageOutcomesRepository =
        runStageOutcomesRepository ?? throw new ArgumentNullException(nameof(runStageOutcomesRepository));

    public async Task<RunDetailTimelinesBundleReadModel?> TryBuildAsync(
        ScopeContext scope,
        Guid runId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        Task<IReadOnlyList<RunPipelineTimelineItemDto>?> pipelineTask =
            _pipelineAuditTimeline.GetTimelineAsync(scope, runId, cancellationToken);

        Task<IReadOnlyList<StageTimelineSummary>> stageTask =
            LoadStageTimelineAsync(scope, runId, cancellationToken);

        await Task.WhenAll(pipelineTask, stageTask).ConfigureAwait(false);

        IReadOnlyList<RunPipelineTimelineItemDto>? pipelineItems = await pipelineTask.ConfigureAwait(false);

        if (pipelineItems is null)
            return null;

        return new RunDetailTimelinesBundleReadModel
        {
            PipelineTimeline = pipelineItems,
            StageTimeline = await stageTask.ConfigureAwait(false),
        };
    }

    private async Task<IReadOnlyList<StageTimelineSummary>> LoadStageTimelineAsync(
        ScopeContext scope,
        Guid runId,
        CancellationToken cancellationToken)
    {
        RunRecord? run =
            await _runRepository.GetByIdAsync(scope, runId, cancellationToken).ConfigureAwait(false);

        if (run is null)
            return [];

        return await _runStageOutcomesRepository.ListByRunIdAsync(runId, cancellationToken).ConfigureAwait(false);
    }
}