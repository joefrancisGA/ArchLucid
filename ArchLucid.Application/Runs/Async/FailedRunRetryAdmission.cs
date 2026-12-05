using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Application.Runs.Orchestration.Execute.Hooks;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Runs;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Orchestration;

namespace ArchLucid.Application.Runs.Async;

/// <inheritdoc cref="IFailedRunRetryAdmission" />
public sealed class FailedRunRetryAdmission(IRunRepository runRepository,
    IAuthorityPipelineWorkRepository? workRepository = null,
    IArchLucidUnitOfWorkFactory? unitOfWorkFactory = null,
    IAuditService? auditService = null) : IFailedRunRetryAdmission
{
    private readonly IRunRepository _runRepository =
        runRepository ?? throw new ArgumentNullException(nameof(runRepository));

    /// <inheritdoc />
    public async Task<bool> TryRequeueAuthorityAsync(ScopeContext scope, Guid runId, string actor,
        CancellationToken cancellationToken)
    {
        if (workRepository is null || unitOfWorkFactory is null || auditService is null)
            return false;

        await using IArchLucidUnitOfWork uow = await unitOfWorkFactory.CreateAsync(cancellationToken);
        if (!uow.SupportsExternalTransaction)
            return false;

        // The cached request header is only a routing hint. Scope and state are checked against the store.
        RunRecord header = await AuthorityPipelineWorkHandlerCore.FindBoundActiveRunAsync(
            _runRepository, scope, runId, cancellationToken) ?? throw new RunNotFoundException(runId.ToString("D"));
        if (!string.Equals(header.LegacyRunStatus, nameof(ArchitectureRunStatus.Failed), StringComparison.OrdinalIgnoreCase)
            || header.GoldenManifestId is not null || !RunAuthorityPipelineDeadLetterDetection.IsDeadLettered(header))
            throw new ConflictException("The review is no longer eligible for a queued retry. Reload the review.");

        ProjectScopeKey key = ProjectScopeKey.From(scope);
        string? retained = await workRepository.ReadUniqueRetainedPayloadAsync(key, runId, cancellationToken);
        if (retained is null ||
            AuthorityPipelineWorkPayloadJson.Deserialize(retained) is not { WorkKind: AuthorityPipelineWorkKind.Execute } payload ||
            !payload.IsValidForProcessing() || payload.ContextIngestionRequest.RunId != runId ||
            !await workRepository.TryReopenDeadLetterAsync(key, runId, retained, uow.Connection, uow.Transaction, cancellationToken))
            throw new ConflictException("The original queued review work is unavailable or has already been retried.");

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
