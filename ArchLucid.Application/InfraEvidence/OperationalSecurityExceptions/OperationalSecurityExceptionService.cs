using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Application.InfraEvidence.OperationalSecurityFindings;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Serialization;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.InfraEvidence.OperationalSecurityExceptions;

/// <summary>
///     Co-commits <c>dbo.OperationalSecurityExceptions</c> mutates (and linked finding status when applicable)
///     with Required exception audit (INV-003 / TB-956).
/// </summary>
public sealed class OperationalSecurityExceptionService(
    IOperationalSecurityExceptionRepository exceptionRepository,
    IProjectScopedOperationalSecurityFindingRepository findingRepository,
    IAuditService auditService,
    IArchLucidUnitOfWorkFactory unitOfWorkFactory,
    ILogger<OperationalSecurityExceptionService> logger) : IOperationalSecurityExceptionService
{
    private readonly IOperationalSecurityExceptionRepository _exceptionRepository =
        exceptionRepository ?? throw new ArgumentNullException(nameof(exceptionRepository));

    private readonly IProjectScopedOperationalSecurityFindingRepository _findingRepository =
        findingRepository ?? throw new ArgumentNullException(nameof(findingRepository));

    private readonly IAuditService _auditService =
        auditService ?? throw new ArgumentNullException(nameof(auditService));

    private readonly IArchLucidUnitOfWorkFactory _unitOfWorkFactory =
        unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));

    private readonly ILogger<OperationalSecurityExceptionService> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    public async Task<OperationalSecurityExceptionCreateResult> CreateAsync(
        ScopeContext scope,
        OperationalSecurityExceptionCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(request);

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();

        if (!OperationalSecurityExceptionGuard.TryValidateCreateRequest(request, utcNow, out string? validationError))
        {
            return new OperationalSecurityExceptionCreateResult
            {
                Succeeded = false,
                ErrorMessage = validationError,
            };
        }

        if (request.FindingId is Guid findingId && findingId != Guid.Empty)
        {
            OperationalSecurityFindingRecord? finding =
                await _findingRepository.TryGetByIdInScopeAsync(
                    scope.ToProjectScopeKey(),
                    findingId,
                    cancellationToken);

            if (finding is null)
            {
                return new OperationalSecurityExceptionCreateResult
                {
                    Succeeded = false,
                    ErrorMessage = "Operational security finding was not found in current tenant scope.",
                };
            }
        }

        Guid exceptionId = Guid.NewGuid();
        byte[] payloadHash = OperationalSecurityExceptionGuard.ComputePayloadHash(request);

        OperationalSecurityExceptionRecord record = new()
        {
            ExceptionId = exceptionId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            FindingId = request.FindingId,
            PatternId = request.PatternId,
            CloudResourceId = request.CloudResourceId,
            OwnerActorKeysJson = JsonSerializer.Serialize(
                request.OwnerActorKeys.Select(key => key.Trim()).ToArray()),
            Rationale = request.Rationale.Trim(),
            ResidualRisk = request.ResidualRisk?.Trim(),
            CompensatingControls = request.CompensatingControls?.Trim(),
            EvidenceReference = request.EvidenceReference?.Trim(),
            ExpirationUtc = request.ExpirationUtc,
            Status = OperationalSecurityExceptionStatus.Active,
            RequestedByActorKey = request.RequestedByActorKey.Trim(),
            ApprovedByActorKey = request.ApprovedByActorKey.Trim(),
            PayloadHashSha256 = payloadHash,
            CreatedUtc = utcNow,
            UpdatedUtc = utcNow,
        };

        string actorKey = request.ApprovedByActorKey.Trim();
        AuditEvent auditEvent = BuildAuditEvent(
            scope,
            actorKey,
            AuditEventTypes.OperationalSecurityExceptionCreated,
            exceptionId,
            request,
            explicitActor: false);

        string operationLabel = $"{AuditEventTypes.OperationalSecurityExceptionCreated}:{exceptionId:N}";

        Guid? linkedFindingId = request.FindingId is Guid fid && fid != Guid.Empty ? fid : null;

        await CommitScopedMutationWithRequiredAuditAsync(
            scope,
            operationLabel,
            auditEvent,
            cancellationToken,
            async (unitOfWork, ct) =>
            {
                if (unitOfWork.SupportsExternalTransaction)
                {
                    await _exceptionRepository.InsertAsync(
                        record,
                        ct,
                        unitOfWork.Connection,
                        unitOfWork.Transaction);
                }
                else
                {
                    await _exceptionRepository.InsertAsync(record, ct);
                }

                if (linkedFindingId is Guid findingToExcept)
                {
                    await ApplyFindingExceptionStatusAsync(scope, findingToExcept, utcNow, ct, unitOfWork);
                }
            });

        return new OperationalSecurityExceptionCreateResult
        {
            Succeeded = true,
            ExceptionId = exceptionId,
        };
    }

    public async Task<OperationalSecurityExceptionRevokeResult> RevokeAsync(
        ScopeContext scope,
        Guid exceptionId,
        string revokedByActorKey,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (exceptionId == Guid.Empty)
        {
            return new OperationalSecurityExceptionRevokeResult
            {
                Succeeded = false,
                ErrorMessage = "ExceptionId is required.",
            };
        }

        if (string.IsNullOrWhiteSpace(revokedByActorKey))
        {
            return new OperationalSecurityExceptionRevokeResult
            {
                Succeeded = false,
                ErrorMessage = "RevokedByActorKey is required.",
            };
        }

        OperationalSecurityExceptionRecord? existing =
            await _exceptionRepository.TryGetByIdInScopeAsync(
                scope.ToProjectScopeKey(),
                exceptionId,
                cancellationToken);

        if (existing is null)
        {
            return new OperationalSecurityExceptionRevokeResult
            {
                Succeeded = false,
                ErrorMessage = "Operational security exception was not found.",
            };
        }

        if (existing.Status != OperationalSecurityExceptionStatus.Active)
        {
            return new OperationalSecurityExceptionRevokeResult
            {
                Succeeded = false,
                ErrorMessage = "Only active exceptions can be revoked.",
            };
        }

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();
        string actorKey = revokedByActorKey.Trim();
        OperationalSecurityExceptionRevokeMutation mutation = new()
        {
            ExceptionId = exceptionId,
            RevokedByActorKey = actorKey,
            RevokedUtc = utcNow,
        };

        FindingReopenWrite? reopenWrite = null;
        if (existing.FindingId is Guid findingId)
        {
            reopenWrite = await TryBuildRevokeFindingReopenWriteAsync(
                scope,
                findingId,
                utcNow,
                summary: "Exception revoked.",
                cancellationToken);
        }

        AuditEvent auditEvent = BuildAuditEvent(
            scope,
            actorKey,
            AuditEventTypes.OperationalSecurityExceptionRevoked,
            exceptionId,
            existing,
            explicitActor: false);

        string operationLabel = $"{AuditEventTypes.OperationalSecurityExceptionRevoked}:{exceptionId:N}";

        await CommitScopedMutationWithRequiredAuditAsync(
            scope,
            operationLabel,
            auditEvent,
            cancellationToken,
            async (unitOfWork, ct) =>
            {
                if (unitOfWork.SupportsExternalTransaction)
                {
                    await _exceptionRepository.RevokeInScopeAsync(
                        scope.ToProjectScopeKey(),
                        mutation,
                        ct,
                        unitOfWork.Connection,
                        unitOfWork.Transaction);
                }
                else
                {
                    await _exceptionRepository.RevokeInScopeAsync(scope.ToProjectScopeKey(), mutation, ct);
                }

                if (existing.FindingId is Guid linkedFindingId
                    && !await _exceptionRepository.HasActiveExceptionForFindingInScopeAsync(
                        scope.ToProjectScopeKey(), linkedFindingId, utcNow, ct)
                    && reopenWrite is not null)
                {
                    await WriteFindingReopenAsync(scope, reopenWrite, ct, unitOfWork);
                }
            });

        return new OperationalSecurityExceptionRevokeResult { Succeeded = true };
    }

    public async Task<OperationalSecurityExceptionExpirySweepResult> SweepExpiredAsync(
        ScopeContext scope,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();

        IReadOnlyList<OperationalSecurityExceptionRecord> expiredRecords =
            await _exceptionRepository.MarkExpiredInScopeAsync(
                scope.ToProjectScopeKey(),
                utcNow,
                cancellationToken);

        int findingsReopened = 0;
        int observationsCreated = 0;

        foreach (OperationalSecurityExceptionRecord expired in expiredRecords)
        {
            if (expired.ExpiryProcessedUtc.HasValue)
                continue;

            FindingReopenWrite? expiryReopenWrite = null;
            if (expired.FindingId is Guid findingId
                && !await _exceptionRepository.HasActiveExceptionForFindingInScopeAsync(
                    scope.ToProjectScopeKey(), findingId, utcNow, cancellationToken))
            {
                expiryReopenWrite = await TryBuildExpiryFindingReopenWriteAsync(
                    scope,
                    findingId,
                    expired.ExceptionId,
                    utcNow,
                    cancellationToken);
            }

            OperationalSecurityExceptionExpiryProcessedMutation processedMutation = new()
            {
                ExceptionId = expired.ExceptionId,
                ProcessedUtc = utcNow,
            };

            AuditEvent auditEvent = BuildAuditEvent(
                scope,
                SecureNowArchitectConstants.SystemActorId,
                AuditEventTypes.OperationalSecurityExceptionExpired,
                expired.ExceptionId,
                expired,
                explicitActor: true);

            string operationLabel = $"{AuditEventTypes.OperationalSecurityExceptionExpired}:{expired.ExceptionId:N}";

            await CommitScopedMutationWithRequiredAuditAsync(
                scope,
                operationLabel,
                auditEvent,
                cancellationToken,
                async (unitOfWork, ct) =>
                {
                    if (expiryReopenWrite is not null)
                    {
                        await WriteFindingReopenAsync(scope, expiryReopenWrite, ct, unitOfWork);
                    }

                    if (unitOfWork.SupportsExternalTransaction)
                    {
                        await _exceptionRepository.MarkExpiryProcessedInScopeAsync(
                            scope.ToProjectScopeKey(),
                            processedMutation,
                            ct,
                            unitOfWork.Connection,
                            unitOfWork.Transaction);
                        return;
                    }

                    await _exceptionRepository.MarkExpiryProcessedInScopeAsync(
                        scope.ToProjectScopeKey(),
                        processedMutation,
                        ct);
                });

            if (expiryReopenWrite is not null)
            {
                findingsReopened++;
                observationsCreated++;
            }
        }

        if (expiredRecords.Count > 0)
        {
            _logger.LogInformation(
                "Operational security exception expiry sweep processed {ExpiredCount} exceptions for tenant {TenantId}.",
                expiredRecords.Count,
                scope.TenantId);
        }

        return new OperationalSecurityExceptionExpirySweepResult
        {
            ExpiredCount = expiredRecords.Count,
            FindingsReopenedCount = findingsReopened,
            ObservationsCreatedCount = observationsCreated,
        };
    }

    private async Task CommitScopedMutationWithRequiredAuditAsync(
        ScopeContext scope,
        string operationLabel,
        AuditEvent auditEvent,
        CancellationToken cancellationToken,
        Func<IArchLucidUnitOfWork, CancellationToken, Task> mutateAsync)
    {
        _ = scope;

        await using IArchLucidUnitOfWork unitOfWork = await _unitOfWorkFactory.CreateAsync(cancellationToken);

        if (unitOfWork.SupportsExternalTransaction)
        {
            try
            {
                await mutateAsync(unitOfWork, cancellationToken);
                await LogRequiredAsync(auditEvent, operationLabel, unitOfWork, cancellationToken);
                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch
            {
                await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
                throw;
            }

            return;
        }

        try
        {
            await mutateAsync(unitOfWork, cancellationToken);
            await unitOfWork.CommitAsync(CancellationToken.None);
        }
        catch
        {
            await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
            throw;
        }

        await LogRequiredAsync(auditEvent, operationLabel, CancellationToken.None);
    }

    private Task LogRequiredAsync(
        AuditEvent auditEvent,
        string operationLabel,
        IArchLucidUnitOfWork unitOfWork,
        CancellationToken cancellationToken) =>
        DurableAuditLogRetry.LogOrThrowAsync(
            ct => _auditService.LogAsync(auditEvent, unitOfWork, ct),
            _logger,
            operationLabel,
            cancellationToken,
            auditEventTypeForMetrics: auditEvent.EventType);

    private Task LogRequiredAsync(
        AuditEvent auditEvent,
        string operationLabel,
        CancellationToken cancellationToken) =>
        DurableAuditLogRetry.LogOrThrowAsync(
            ct => _auditService.LogAsync(auditEvent, ct),
            _logger,
            operationLabel,
            cancellationToken,
            auditEventTypeForMetrics: auditEvent.EventType);

    private async Task TryRollbackAfterFailureAsync(IArchLucidUnitOfWork unitOfWork, string operationLabel)
    {
        try
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
        }
        catch (Exception rollbackError)
        {
            _logger.LogWarning(
                rollbackError,
                "Operational security exception {Operation} rollback failed; propagating the original failure.",
                operationLabel);
        }
    }

    private static AuditEvent BuildAuditEvent(
        ScopeContext scope,
        string actorId,
        string eventType,
        Guid exceptionId,
        object payload,
        bool explicitActor) =>
        new()
        {
            EventType = eventType,
            ActorUserId = actorId,
            ActorUserName = actorId,
            ExplicitActor = explicitActor,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            DataJson = JsonSerializer.Serialize(
                new { exceptionId, payload },
                AuditJsonSerializationOptions.Instance),
        };

    private async Task ApplyFindingExceptionStatusAsync(
        ScopeContext scope,
        Guid findingId,
        DateTime utcNow,
        CancellationToken cancellationToken,
        IArchLucidUnitOfWork unitOfWork)
    {
        OperationalSecurityFindingRecord? finding =
            await _findingRepository.TryGetByIdInScopeAsync(
                scope.ToProjectScopeKey(),
                findingId,
                cancellationToken);

        if (finding is null || finding.Status == OperationalSecurityFindingStatus.Exception)
            return;

        OperationalSecurityFindingRecord updated = CloneFinding(
            finding,
            status: OperationalSecurityFindingStatus.Exception,
            lastObservedUtc: utcNow,
            updatedUtc: utcNow);

        await UpdateFindingInScopeAsync(
            scope.ToProjectScopeKey(),
            ToMutation(updated),
            observation: null,
            cancellationToken,
            unitOfWork);
    }

    private async Task<FindingReopenWrite?> TryBuildExpiryFindingReopenWriteAsync(
        ScopeContext scope,
        Guid findingId,
        Guid exceptionId,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        OperationalSecurityFindingRecord? finding =
            await _findingRepository.TryGetByIdInScopeAsync(
                scope.ToProjectScopeKey(),
                findingId,
                cancellationToken);

        if (finding is null)
            return null;

        IReadOnlyList<OperationalSecurityFindingObservationRecord> observations =
            await _findingRepository.ListObservationsByFindingInScopeAsync(
                scope.ToProjectScopeKey(),
                findingId,
                cancellationToken);

        if (observations.Any(observation =>
                string.Equals(
                    observation.SourceSystem,
                    OperationalSecurityExceptionConstants.ExceptionExpirySourceSystem,
                    StringComparison.Ordinal)
                && OperationalSecurityFindingGuard.PayloadHashesEqual(
                    observation.PayloadHashSha256,
                    OperationalSecurityExceptionGuard.ComputeExpiryObservationHash(exceptionId, findingId))))
        {
            return null;
        }

        OperationalSecurityFindingStatus reopenedStatus =
            finding.Status == OperationalSecurityFindingStatus.Closed
                ? OperationalSecurityFindingStatus.Recurred
                : OperationalSecurityFindingStatus.Open;

        byte[] observationHash =
            OperationalSecurityExceptionGuard.ComputeExpiryObservationHash(exceptionId, findingId);

        OperationalSecurityFindingObservationRecord observation = new()
        {
            ObservationId = new Guid(observationHash.AsSpan(0, 16)),
            FindingId = findingId,
            TenantId = scope.TenantId,
            ObservedUtc = utcNow,
            Status = reopenedStatus,
            Severity = finding.Severity,
            RiskScore = finding.RiskScore,
            Summary = "Operational security exception expired; finding visibility reopened.",
            PayloadHashSha256 = observationHash,
            SourceSystem = OperationalSecurityExceptionConstants.ExceptionExpirySourceSystem,
        };

        OperationalSecurityFindingRecord updated = CloneFinding(
            finding,
            status: reopenedStatus,
            lastObservedUtc: utcNow,
            updatedUtc: utcNow);

        return new FindingReopenWrite(ToMutation(updated), ToMutation(observation));
    }

    private async Task<FindingReopenWrite?> TryBuildRevokeFindingReopenWriteAsync(
        ScopeContext scope,
        Guid findingId,
        DateTime utcNow,
        string summary,
        CancellationToken cancellationToken)
    {
        OperationalSecurityFindingRecord? finding =
            await _findingRepository.TryGetByIdInScopeAsync(
                scope.ToProjectScopeKey(),
                findingId,
                cancellationToken);

        if (finding is null || finding.Status != OperationalSecurityFindingStatus.Exception)
            return null;

        OperationalSecurityFindingStatus reopenedStatus = OperationalSecurityFindingStatus.Open;

        OperationalSecurityFindingObservationRecord observation = new()
        {
            ObservationId = Guid.NewGuid(),
            FindingId = findingId,
            TenantId = scope.TenantId,
            ObservedUtc = utcNow,
            Status = reopenedStatus,
            Severity = finding.Severity,
            RiskScore = finding.RiskScore,
            Summary = summary,
            PayloadHashSha256 = SHA256.HashData(Encoding.UTF8.GetBytes($"{findingId:N}:{summary}:{utcNow:O}")),
            SourceSystem = OperationalSecurityExceptionConstants.ExceptionExpirySourceSystem,
        };

        OperationalSecurityFindingRecord updated = CloneFinding(
            finding,
            status: reopenedStatus,
            lastObservedUtc: utcNow,
            updatedUtc: utcNow);

        return new FindingReopenWrite(ToMutation(updated), ToMutation(observation));
    }

    private Task WriteFindingReopenAsync(
        ScopeContext scope,
        FindingReopenWrite write,
        CancellationToken cancellationToken,
        IArchLucidUnitOfWork unitOfWork) =>
        UpdateFindingInScopeAsync(
            scope.ToProjectScopeKey(),
            write.Mutation,
            write.Observation,
            cancellationToken,
            unitOfWork);

    private Task UpdateFindingInScopeAsync(
        ProjectScopeKey scope,
        OperationalSecurityFindingMutation mutation,
        OperationalSecurityFindingObservationMutation? observation,
        CancellationToken cancellationToken,
        IArchLucidUnitOfWork unitOfWork)
    {
        if (unitOfWork.SupportsExternalTransaction)
        {
            return _findingRepository.UpdateInScopeAsync(
                scope,
                mutation,
                [],
                observation,
                cancellationToken,
                unitOfWork.Connection,
                unitOfWork.Transaction);
        }

        return _findingRepository.UpdateInScopeAsync(scope, mutation, [], observation, cancellationToken);
    }

    private sealed record FindingReopenWrite(
        OperationalSecurityFindingMutation Mutation,
        OperationalSecurityFindingObservationMutation Observation);

    private static OperationalSecurityFindingMutation ToMutation(
        OperationalSecurityFindingRecord source) =>
        new()
        {
            FindingId = source.FindingId,
            CloudResourceId = source.CloudResourceId,
            ExternalResourceId = source.ExternalResourceId,
            ResourceType = source.ResourceType,
            SubscriptionOrAccountId = source.SubscriptionOrAccountId,
            ControlId = source.ControlId,
            ControlFramework = source.ControlFramework,
            Title = source.Title,
            Description = source.Description,
            Severity = source.Severity,
            RiskScore = source.RiskScore,
            Exploitability = source.Exploitability,
            Exposure = source.Exposure,
            BusinessCriticality = source.BusinessCriticality,
            BlastRadius = source.BlastRadius,
            LastObservedUtc = source.LastObservedUtc,
            Status = source.Status,
            RawEvidenceReference = source.RawEvidenceReference,
            AssessmentId = source.AssessmentId,
            InventoryDiffId = source.InventoryDiffId,
            AuditEvidenceSnapshotId = source.AuditEvidenceSnapshotId,
            PathId = source.PathId,
            PayloadHashSha256 = source.PayloadHashSha256,
            UpdatedUtc = source.UpdatedUtc,
        };

    private static OperationalSecurityFindingObservationMutation ToMutation(
        OperationalSecurityFindingObservationRecord source) =>
        new()
        {
            ObservationId = source.ObservationId,
            FindingId = source.FindingId,
            ObservedUtc = source.ObservedUtc,
            Status = source.Status,
            Severity = source.Severity,
            RiskScore = source.RiskScore,
            Summary = source.Summary ?? string.Empty,
            PayloadHashSha256 = source.PayloadHashSha256,
            SourceSystem = source.SourceSystem,
        };

    private static OperationalSecurityFindingRecord CloneFinding(
        OperationalSecurityFindingRecord source,
        OperationalSecurityFindingStatus? status = null,
        DateTime? lastObservedUtc = null,
        DateTime? updatedUtc = null) =>
        new()
        {
            FindingId = source.FindingId,
            TenantId = source.TenantId,
            WorkspaceId = source.WorkspaceId,
            ProjectId = source.ProjectId,
            Provider = source.Provider,
            SourceSystem = source.SourceSystem,
            SourceFindingId = source.SourceFindingId,
            CloudResourceId = source.CloudResourceId,
            ExternalResourceId = source.ExternalResourceId,
            ResourceType = source.ResourceType,
            SubscriptionOrAccountId = source.SubscriptionOrAccountId,
            ControlId = source.ControlId,
            ControlFramework = source.ControlFramework,
            Title = source.Title,
            Description = source.Description,
            Severity = source.Severity,
            RiskScore = source.RiskScore,
            Exploitability = source.Exploitability,
            Exposure = source.Exposure,
            BusinessCriticality = source.BusinessCriticality,
            BlastRadius = source.BlastRadius,
            FirstObservedUtc = source.FirstObservedUtc,
            LastObservedUtc = lastObservedUtc ?? source.LastObservedUtc,
            Status = status ?? source.Status,
            RawEvidenceReference = source.RawEvidenceReference,
            AssessmentId = source.AssessmentId,
            InventoryDiffId = source.InventoryDiffId,
            AuditEvidenceSnapshotId = source.AuditEvidenceSnapshotId,
            PathId = source.PathId,
            PayloadHashSha256 = source.PayloadHashSha256,
            CreatedUtc = source.CreatedUtc,
            UpdatedUtc = updatedUtc ?? source.UpdatedUtc,
        };
}