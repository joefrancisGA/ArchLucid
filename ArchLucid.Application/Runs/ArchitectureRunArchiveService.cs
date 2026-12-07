using System.Text.Json;

using ArchLucid.Application.Authorization;
using ArchLucid.Application.Common;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Serialization;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Runs;

/// <summary>
///     Co-commits unsealed run archive mutations with Required <see cref="AuditEventTypes.ArchitectureReviewArchived" /> audit (INV-003 / TB-956).
/// </summary>
public sealed class ArchitectureRunArchiveService(
    IRunRepository runRepository,
    IScopeContextProvider scopeContextProvider,
    IAuditService auditService,
    IActorContext actorContext,
    IWorkOwnershipDeleteAuthorizationService workOwnershipDeleteAuthorizationService,
    IArchLucidUnitOfWorkFactory unitOfWorkFactory,
    ILogger<ArchitectureRunArchiveService> logger) : IArchitectureRunArchiveService
{
    private readonly IRunRepository _runRepository =
        runRepository ?? throw new ArgumentNullException(nameof(runRepository));

    private readonly IScopeContextProvider _scopeContextProvider =
        scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    private readonly IAuditService _auditService =
        auditService ?? throw new ArgumentNullException(nameof(auditService));

    private readonly IActorContext _actorContext =
        actorContext ?? throw new ArgumentNullException(nameof(actorContext));

    private readonly IWorkOwnershipDeleteAuthorizationService _workOwnershipDeleteAuthorizationService =
        workOwnershipDeleteAuthorizationService
        ?? throw new ArgumentNullException(nameof(workOwnershipDeleteAuthorizationService));

    private readonly IArchLucidUnitOfWorkFactory _unitOfWorkFactory =
        unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));

    private readonly ILogger<ArchitectureRunArchiveService> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task<ArchitectureRunArchiveOutcome> TryArchiveAsync(Guid runId, CancellationToken cancellationToken)
    {
        ScopeContext scope = _scopeContextProvider.GetCurrentScope();

        RunRecord? run = await _runRepository
            .GetByIdIncludingArchivedAsync(scope, runId, cancellationToken)
            .ConfigureAwait(false);

        if (run is null)
            return ArchitectureRunArchiveOutcome.NotFound;

        if (run.ArchivedUtc is not null)
            return ArchitectureRunArchiveOutcome.AlreadyArchived;

        if (run.GoldenManifestId is not null)
            return ArchitectureRunArchiveOutcome.SealedReviewBlocked;

        try
        {
            await _workOwnershipDeleteAuthorizationService
                .EnsureCanDeleteOwnedWorkAsync(run.CreatedByUserId, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (WorkOwnershipDeleteForbiddenException)
        {
            return ArchitectureRunArchiveOutcome.OwnershipDeleteForbidden;
        }

        string actor = _actorContext.GetActor();
        AuditEvent auditEvent = new()
        {
            EventType = AuditEventTypes.ArchitectureReviewArchived,
            ActorUserId = _actorContext.GetActorId(),
            ActorUserName = actor,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            DataJson = JsonSerializer.Serialize(
                new { runId = runId.ToString("D") },
                AuditJsonSerializationOptions.Instance),
        };

        string operationLabel = $"ArchitectureReviewArchived:{runId:D}";

        // Dispose the UoW before post-commit cache eviction so the connection/transaction wrappers
        // do not outlive the commit boundary.
        await using (IArchLucidUnitOfWork unitOfWork = await _unitOfWorkFactory.CreateAsync(cancellationToken))
        {
            if (unitOfWork.SupportsExternalTransaction)
            {
                try
                {
                    RunArchiveByIdsResult batch = await _runRepository
                        .ArchiveUnsealedRunAsync(
                            scope,
                            runId,
                            cancellationToken,
                            unitOfWork.Connection,
                            unitOfWork.Transaction)
                        .ConfigureAwait(false);

                    if (batch.SucceededRunIds.Count == 0)
                    {
                        await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
                        return await ResolveArchiveRaceOutcomeAsync(scope, runId, cancellationToken)
                            .ConfigureAwait(false);
                    }

                    await DurableAuditLogRetry.LogOrThrowAsync(
                        ct => _auditService.LogAsync(auditEvent, unitOfWork, ct),
                        _logger,
                        operationLabel,
                        cancellationToken,
                        auditEventTypeForMetrics: AuditEventTypes.ArchitectureReviewArchived).ConfigureAwait(false);

                    await unitOfWork.CommitAsync(cancellationToken).ConfigureAwait(false);
                }
                catch
                {
                    await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
                    throw;
                }
            }
            else
            {
                RunArchiveByIdsResult inMemoryBatch = await _runRepository
                    .ArchiveUnsealedRunAsync(scope, runId, cancellationToken)
                    .ConfigureAwait(false);

                if (inMemoryBatch.SucceededRunIds.Count == 0)
                    return await ResolveArchiveRaceOutcomeAsync(scope, runId, cancellationToken).ConfigureAwait(false);

                try
                {
                    // Archive mutation already applied on the InMemory path; do not let request cancellation
                    // abort CommitAsync and skip the Required audit that follows.
                    await unitOfWork.CommitAsync(CancellationToken.None).ConfigureAwait(false);
                }
                catch
                {
                    await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
                    throw;
                }

                // The archive has committed, so request cancellation must not skip its audit event.
                // DurableAuditLogRetry already bounds attempts (default 3); CancellationToken.None only
                // prevents client abort from orphaning the Required row after the mutation committed.
                await DurableAuditLogRetry.LogOrThrowAsync(
                    ct => _auditService.LogAsync(auditEvent, ct),
                    _logger,
                    operationLabel,
                    CancellationToken.None,
                    auditEventTypeForMetrics: AuditEventTypes.ArchitectureReviewArchived).ConfigureAwait(false);

                return ArchitectureRunArchiveOutcome.Archived;
            }
        }

        await TryEvictCachedRunAfterCommitAsync(scope, runId);
        return ArchitectureRunArchiveOutcome.Archived;
    }

    private async Task<ArchitectureRunArchiveOutcome> ResolveArchiveRaceOutcomeAsync(
        ScopeContext scope,
        Guid runId,
        CancellationToken cancellationToken)
    {
        RunRecord? latest = await _runRepository
            .GetByIdIncludingArchivedAsync(scope, runId, cancellationToken)
            .ConfigureAwait(false);

        return latest switch
        {
            { ArchivedUtc: not null } => ArchitectureRunArchiveOutcome.AlreadyArchived,
            { GoldenManifestId: not null } => ArchitectureRunArchiveOutcome.SealedReviewBlocked,
            _ => ArchitectureRunArchiveOutcome.NotFound,
        };
    }

    private async Task TryEvictCachedRunAfterCommitAsync(ScopeContext scope, Guid runId)
    {
        try
        {
            await _runRepository.EvictCachedRunAsync(scope, runId, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to evict cached run {RunId} after architecture review archive commit.",
                runId);
        }
    }

    private async Task TryRollbackAfterFailureAsync(IArchLucidUnitOfWork unitOfWork, string operationLabel)
    {
        try
        {
            await unitOfWork.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception rollbackError)
        {
            _logger.LogWarning(
                rollbackError,
                "Architecture review archive {Operation} rollback failed; propagating the original failure.",
                operationLabel);
        }
    }
}
