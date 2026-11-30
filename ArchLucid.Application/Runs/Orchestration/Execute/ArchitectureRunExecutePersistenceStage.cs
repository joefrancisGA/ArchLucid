using ArchLucid.Application.Runs;
using ArchLucid.Contracts.Agents;
using ArchLucid.Core.AgentEvaluation;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Decisioning.Decisions;
using ArchLucid.Persistence.Models;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Runs.Orchestration.Execute;

/// <inheritdoc cref="IArchitectureRunExecutePersistenceStage" />
public sealed class ArchitectureRunExecutePersistenceStage(
    IArchLucidUnitOfWorkFactory unitOfWorkFactory,
    IArchitectureRunExecutePersistRowsStage persistRowsStage,
    ILogger<ArchitectureRunExecutePersistenceStage> logger) : IArchitectureRunExecutePersistenceStage
{
    private readonly IArchLucidUnitOfWorkFactory _unitOfWorkFactory =
        unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));

    private readonly IArchitectureRunExecutePersistRowsStage _persistRowsStage =
        persistRowsStage ?? throw new ArgumentNullException(nameof(persistRowsStage));

    private readonly ILogger<ArchitectureRunExecutePersistenceStage> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task PersistExecutePhaseAsync(
        AgentEvidencePackage evidence,
        IReadOnlyList<AgentResult> results,
        IReadOnlyList<AgentEvaluation> evaluations,
        CancellationToken cancellationToken)
    {
        await using IArchLucidUnitOfWork uow = await _unitOfWorkFactory.CreateAsync(cancellationToken);

        try
        {
            await _persistRowsStage.PersistExecutePhaseRowsAsync(evidence, results, evaluations, uow, cancellationToken);
            await uow.CommitAsync(cancellationToken);
        }
        catch
        {
            await TryRollbackAfterFailureAsync(uow);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task PersistPartialExecutePhaseAsync(
        AgentEvidencePackage evidence,
        IReadOnlyList<AgentResult> results,
        IReadOnlyList<AgentEvaluation> evaluations,
        CancellationToken cancellationToken)
    {
        await using IArchLucidUnitOfWork uow = await _unitOfWorkFactory.CreateAsync(cancellationToken);

        try
        {
            await _persistRowsStage.PersistPartialExecutePhaseRowsAsync(
                evidence,
                results,
                evaluations,
                uow,
                cancellationToken);
            await uow.CommitAsync(cancellationToken);
        }
        catch
        {
            await TryRollbackAfterFailureAsync(uow);
            throw;
        }
    }

    private async Task TryRollbackAfterFailureAsync(IArchLucidUnitOfWork uow)
    {
        try
        {
            // The request may already be canceled; transaction cleanup must still be attempted.
            await uow.RollbackAsync(CancellationToken.None);
        }
        catch (Exception rollbackError)
        {
            _logger.LogWarning(rollbackError, "Execute persistence rollback failed; propagating the original persistence error.");
        }
    }

    /// <inheritdoc />
    public Task<RunRecord?> TryLoadRunHeaderForStampingAsync(
        string runId,
        ScopeContext scope,
        CancellationToken cancellationToken) =>
        _persistRowsStage.TryLoadRunHeaderForStampingAsync(runId, scope, cancellationToken);

    /// <inheritdoc />
    public void StampTaskExecutionModesOnResults(IReadOnlyList<AgentResult> results, RunRecord? header) =>
        _persistRowsStage.StampTaskExecutionModesOnResults(results, header);
}
