using ArchLucid.Application.Operations;
using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Application.Runs.Orchestration.Execute.Hooks;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Runs;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Orchestration;

using Microsoft.Extensions.Options;

namespace ArchLucid.Application.Runs.Async;

/// <inheritdoc cref="IFailedRunRetryAdmission" />
public sealed class FailedRunRetryAdmission(IRunRepository runRepository,
    IAuthorityPipelineWorkRepository? workRepository = null,
    IArchLucidUnitOfWorkFactory? unitOfWorkFactory = null,
    IAuditService? auditService = null,
    IOptionsMonitor<AnalysisStageExecutionOptions>? executionOptions = null) : IFailedRunRetryAdmission
{
    private readonly IRunRepository _runRepository =
        runRepository ?? throw new ArgumentNullException(nameof(runRepository));

    /// <inheritdoc />
    public async Task<bool> TryRequeueAuthorityAsync(ScopeContext scope, Guid runId, string actor,
        CancellationToken cancellationToken)
    {
        if (workRepository is null || unitOfWorkFactory is null || auditService is null ||
            !CommittedRunEvidenceBinding.HasExplicitScope(scope))
            return false;

        // The cached request header is only a routing hint. Scope and state are checked against the store.
        RunRecord header = await AuthorityPipelineWorkHandlerCore.FindBoundActiveRunAsync(
            _runRepository, scope, runId, cancellationToken) ?? throw new RunNotFoundException(runId.ToString("D"));
        ProjectScopeKey key = ProjectScopeKey.From(scope);
        if (string.Equals(header.LegacyRunStatus, nameof(ArchitectureRunStatus.Retrying), StringComparison.OrdinalIgnoreCase) ||
            string.Equals(header.LegacyRunStatus, nameof(ArchitectureRunStatus.Committed), StringComparison.OrdinalIgnoreCase) ||
            OperationRunCancellationMarker.IsAlreadyCanceled(header))
            return await workRepository.HasBoundManualRetryOperationAsync(key, runId, header.RetryCount, cancellationToken);

        if (!RunAuthorityPipelineDeadLetterDetection.IsDeadLettered(header))
            return false;

        if (!string.Equals(header.LegacyRunStatus, nameof(ArchitectureRunStatus.Failed), StringComparison.OrdinalIgnoreCase)
            || header.GoldenManifestId is not null)
            throw new ConflictException("The review is no longer eligible for a queued retry. Reload the review.");

        await using IArchLucidUnitOfWork uow = await unitOfWorkFactory.CreateAsync(cancellationToken);
        if (!uow.SupportsExternalTransaction)
            return false;

        if (executionOptions?.CurrentValue.EnableDurableAuthorityRecovery == false)
            throw new ConflictException("Authority retry requires durable stage recovery.");

        int generation = checked(header.RetryCount + 1);
        string? retained = await workRepository.ReadUniqueRetainedPayloadAsync(key, runId, cancellationToken);
        if (retained is null ||
            AuthorityPipelineWorkPayloadJson.Deserialize(retained) is not { WorkKind: AuthorityPipelineWorkKind.Execute } payload ||
            !payload.IsValidForProcessing() || payload.ContextIngestionRequest.RunId != runId)
            throw new ConflictException("The original queued review work is unavailable.");

        if (!await workRepository.TryReopenDeadLetterAsync(key, runId, retained, generation,
                uow.Connection, uow.Transaction, cancellationToken))
        {
            await uow.RollbackAsync(CancellationToken.None);
            if (await workRepository.HasBoundManualRetryOperationAsync(key, runId, generation, cancellationToken))
                return true;

            throw new ConflictException("The original queued review work is unavailable or no longer active.");
        }

        MarkRetrying(header);
        header.LastFailureReason = null;
        await _runRepository.UpdateAsync(header, cancellationToken, uow.Connection, uow.Transaction);
        AuditEvent retry = ArchitectureRunExecuteAuditHook.CreateFailedRunRetryRequested(
            scope, runId, runId.ToString("D"), actor, ArchitectureRunStatus.Failed);
        await auditService.LogAsync(retry, uow, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        await uow.CommitAsync(cancellationToken);
        await _runRepository.EvictCachedRunAsync(scope, runId, CancellationToken.None);
        return true;
    }

    /// <inheritdoc />
    public async Task TryMarkRetryingAsync(
        ScopeContext scope,
        Guid runId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        RunRecord? header = await _runRepository.GetByIdAsync(scope, runId, cancellationToken);

        if (header is null)
            return;

        if (!string.Equals(
                header.LegacyRunStatus,
                nameof(ArchitectureRunStatus.Failed),
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        MarkRetrying(header);
        await _runRepository.UpdateAsync(header, cancellationToken);
    }

    private static void MarkRetrying(RunRecord header)
    {
        ArchitectureRunStatusTransitionTable.AssertLegal(
            ArchitectureRunStatus.Failed,
            ArchitectureRunStatusLifecycleEvent.RetryRequested,
            ArchitectureRunStatus.Retrying);

        header.LegacyRunStatus = nameof(ArchitectureRunStatus.Retrying);
        header.RetryCount += 1;
        header.CompletedUtc = null;
    }
}
