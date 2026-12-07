using System.Text.Json;

using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Governance;

/// <summary>Persists run-level operator governance disposition on <c>dbo.Runs</c> (TB-112).</summary>
public sealed class RunOperatorGovernanceDispositionService(
    IRunRepository runRepository,
    IAuditService auditService,
    IAuthorityQueryService authorityQueryService,
    IManifestHashService manifestHashService,
    IArchLucidUnitOfWorkFactory unitOfWorkFactory,
    ILogger<RunOperatorGovernanceDispositionService> logger) : IRunOperatorGovernanceDispositionService
{
    private readonly IRunRepository _runRepository =
        runRepository ?? throw new ArgumentNullException(nameof(runRepository));

    private readonly IAuditService _auditService =
        auditService ?? throw new ArgumentNullException(nameof(auditService));

    private readonly IAuthorityQueryService _authorityQueryService =
        authorityQueryService ?? throw new ArgumentNullException(nameof(authorityQueryService));

    private readonly IManifestHashService _manifestHashService =
        manifestHashService ?? throw new ArgumentNullException(nameof(manifestHashService));

    private readonly IArchLucidUnitOfWorkFactory _unitOfWorkFactory =
        unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));

    private readonly ILogger<RunOperatorGovernanceDispositionService> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    public async Task<RunOperatorGovernanceDispositionDto> RecordAsync(
        Guid runId,
        RecordRunOperatorGovernanceDispositionRequest request,
        ScopeContext scope,
        string actorUserId,
        bool hasCommitBlockingFailures,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(scope);

        if (runId == Guid.Empty)
            throw new ArgumentException("Run id is required.", nameof(runId));

        if (string.IsNullOrWhiteSpace(actorUserId))
            throw new ArgumentException("Actor user id is required.", nameof(actorUserId));

        RunOperatorGovernanceDispositionValidation.Validate(request);
        RunOperatorGovernanceDispositionValidation.ValidateApproveAllowed(request.Decision, hasCommitBlockingFailures);

        await GovernanceDispositionSealedManifestGuard.EnsureRunSealedManifestHashOrThrowAsync(
            runId,
            scope,
            _authorityQueryService,
            _manifestHashService,
            cancellationToken);

        RunRecord? run = await _runRepository.GetByIdAsync(scope, runId, cancellationToken);

        if (run is null)
            throw new KeyNotFoundException($"Run '{runId}' was not found.");

        DateTimeOffset occurredUtc = TimeProvider.System.GetUtcNow();
        string decisionName = request.Decision.ToString();
        string? rationale = string.IsNullOrWhiteSpace(request.Rationale) ? null : request.Rationale.Trim();
        string actor = actorUserId.Trim();

        string trimmedActor = actorUserId.Trim();
        AuditEvent auditEvent = new()
        {
            OccurredUtc = occurredUtc.UtcDateTime,
            EventType = AuditEventTypes.RunOperatorGovernanceDispositionRecorded,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            RunId = runId,
            ActorUserId = trimmedActor,
            ActorUserName = trimmedActor,
            ExplicitActor = true,
            DataJson = JsonSerializer.Serialize(
                new
                {
                    runId,
                    decision = decisionName,
                    rationale,
                    actorUserId = trimmedActor,
                    occurredUtc = occurredUtc.UtcDateTime,
                }),
        };

        string operationLabel = $"RunOperatorGovernanceDisposition:{runId:N}";
        await using IArchLucidUnitOfWork unitOfWork = await _unitOfWorkFactory.CreateAsync(cancellationToken);

        if (unitOfWork.SupportsExternalTransaction)
        {
            try
            {
                bool updated = await _runRepository.TrySetOperatorGovernanceDispositionAsync(
                    scope,
                    runId,
                    decisionName,
                    rationale,
                    actor,
                    occurredUtc.UtcDateTime,
                    cancellationToken,
                    unitOfWork.Connection,
                    unitOfWork.Transaction);

                if (!updated)
                    throw new KeyNotFoundException($"Run '{runId}' was not found.");

                await DurableAuditLogRetry.LogOrThrowAsync(
                    ct => _auditService.LogAsync(auditEvent, unitOfWork, ct),
                    _logger,
                    operationLabel,
                    cancellationToken,
                    auditEventTypeForMetrics: auditEvent.EventType);

                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                await RollbackOrAggregateAsync(
                    unitOfWork,
                    ex,
                    "Disposition SQL unit-of-work failed, and rollback also failed.");

                throw;
            }

            // Post-commit cache refresh must not fail the already-durable disposition write.
            try
            {
                await _runRepository.EvictCachedRunAsync(scope, runId, CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Failed to evict cached run {RunId} after operator governance disposition commit.",
                    runId);
            }
        }
        else
        {
            try
            {
                bool updated = await _runRepository.TrySetOperatorGovernanceDispositionAsync(
                    scope,
                    runId,
                    decisionName,
                    rationale,
                    actor,
                    occurredUtc.UtcDateTime,
                    cancellationToken);

                if (!updated)
                    throw new KeyNotFoundException($"Run '{runId}' was not found.");

                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                await RollbackOrAggregateAsync(
                    unitOfWork,
                    ex,
                    "Disposition non-enlisted unit-of-work failed, and rollback also failed.");

                throw;
            }

            // InMemory UoW cannot enlist durable audit; disposition row is already committed above.
            // Still fail closed to the caller when Required audit cannot be recorded (INV-003).
            await DurableAuditLogRetry.LogOrThrowAsync(
                ct => _auditService.LogAsync(auditEvent, ct),
                _logger,
                operationLabel,
                cancellationToken,
                auditEventTypeForMetrics: auditEvent.EventType);
        }

        return new RunOperatorGovernanceDispositionDto
        {
            RunId = runId,
            Decision = request.Decision,
            Rationale = rationale,
            OccurredAtUtc = occurredUtc,
            RecordedByUserId = trimmedActor,
        };
    }

    private static async Task RollbackOrAggregateAsync(
        IArchLucidUnitOfWork unitOfWork,
        Exception original,
        string aggregateMessage)
    {
        try
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
        }
        catch (Exception rollbackEx)
        {
            throw new AggregateException(aggregateMessage, original, rollbackEx);
        }
    }
}
