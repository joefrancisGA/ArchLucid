using System.Text.Json;

using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Serialization;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.InfraEvidence.SecurityDeclaredConnections;

/// <summary>
///     Co-commits <c>dbo.SecurityDeclaredConnections</c> mutates with Required declared-connection audit (INV-003 / TB-956).
/// </summary>
public sealed class SecurityDeclaredConnectionService(
    ISecurityDeclaredConnectionRepository connectionRepository,
    IAuditService auditService,
    IArchLucidUnitOfWorkFactory unitOfWorkFactory,
    ILogger<SecurityDeclaredConnectionService> logger) : ISecurityDeclaredConnectionService
{
    private readonly ISecurityDeclaredConnectionRepository _connectionRepository =
        connectionRepository ?? throw new ArgumentNullException(nameof(connectionRepository));

    private readonly IAuditService _auditService =
        auditService ?? throw new ArgumentNullException(nameof(auditService));

    private readonly IArchLucidUnitOfWorkFactory _unitOfWorkFactory =
        unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));

    private readonly ILogger<SecurityDeclaredConnectionService> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    public async Task<SecurityDeclaredConnectionCreateResult> CreateAsync(
        ScopeContext scope,
        SecurityDeclaredConnectionCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(request);

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();

        if (!SecurityDeclaredConnectionGuard.TryValidateCreateRequest(request, utcNow, out string? validationError))
        {
            return new SecurityDeclaredConnectionCreateResult
            {
                Succeeded = false,
                ErrorMessage = validationError,
            };
        }

        Guid connectionId = Guid.NewGuid();
        byte[] payloadHash = SecurityDeclaredConnectionGuard.ComputePayloadHash(request);

        SecurityDeclaredConnectionRecord record = new()
        {
            ConnectionId = connectionId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            FromCloudResourceId = request.FromCloudResourceId,
            ToCloudResourceId = request.ToCloudResourceId,
            RelationshipType = request.RelationshipType,
            Rationale = request.Rationale.Trim(),
            EvidenceReference = request.EvidenceReference?.Trim(),
            ExpirationUtc = request.ExpirationUtc,
            Status = SecurityDeclaredConnectionStatus.Active,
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
            AuditEventTypes.SecurityDeclaredConnectionCreated,
            connectionId,
            request,
            explicitActor: false);

        string operationLabel = $"{AuditEventTypes.SecurityDeclaredConnectionCreated}:{connectionId:N}";

        await using IArchLucidUnitOfWork unitOfWork = await _unitOfWorkFactory.CreateAsync(cancellationToken);

        if (unitOfWork.SupportsExternalTransaction)
        {
            try
            {
                bool inserted = await _connectionRepository.TryInsertActiveAsync(
                    record,
                    cancellationToken,
                    unitOfWork.Connection,
                    unitOfWork.Transaction);

                if (!inserted)
                {
                    await unitOfWork.RollbackAsync(CancellationToken.None);
                    return new SecurityDeclaredConnectionCreateResult
                    {
                        Succeeded = false,
                        ErrorMessage = "An active declared connection already exists for this source, target, and relationship type.",
                    };
                }

                await LogRequiredAsync(auditEvent, operationLabel, unitOfWork, cancellationToken);
                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch
            {
                await TryRollbackAfterFailureAsync(unitOfWork, operationLabel, scope);
                throw;
            }
        }
        else
        {
            try
            {
                bool inserted = await _connectionRepository.TryInsertActiveAsync(record, cancellationToken);
                if (!inserted)
                {
                    await unitOfWork.RollbackAsync(CancellationToken.None);
                    return new SecurityDeclaredConnectionCreateResult
                    {
                        Succeeded = false,
                        ErrorMessage = "An active declared connection already exists for this source, target, and relationship type.",
                    };
                }

                // Mutation already applied on the InMemory path; do not let request cancellation abort
                // CommitAsync and skip the Required audit that follows (INV-003 sibling services).
                await unitOfWork.CommitAsync(CancellationToken.None);
            }
            catch
            {
                await TryRollbackAfterFailureAsync(unitOfWork, operationLabel, scope);
                throw;
            }

            // Required audit after commit: CancellationToken.None prevents client abort from orphaning
            // the durable row once the insert has committed.
            await LogRequiredAsync(auditEvent, operationLabel, CancellationToken.None);
        }

        return new SecurityDeclaredConnectionCreateResult
        {
            Succeeded = true,
            ConnectionId = connectionId,
        };
    }

    public async Task<SecurityDeclaredConnectionRenewResult> RenewAsync(
        ScopeContext scope,
        Guid connectionId,
        SecurityDeclaredConnectionRenewRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(request);

        if (connectionId == Guid.Empty)
        {
            return new SecurityDeclaredConnectionRenewResult
            {
                Succeeded = false,
                ErrorMessage = "ConnectionId is required.",
            };
        }

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();

        if (!SecurityDeclaredConnectionGuard.TryValidateRenewRequest(request, utcNow, out string? validationError))
        {
            return new SecurityDeclaredConnectionRenewResult
            {
                Succeeded = false,
                ErrorMessage = validationError,
            };
        }

        SecurityDeclaredConnectionRecord? existing =
            await _connectionRepository.TryGetByIdInScopeAsync(
                scope.ToProjectScopeKey(),
                connectionId,
                cancellationToken);

        if (existing is null)
        {
            return new SecurityDeclaredConnectionRenewResult
            {
                Succeeded = false,
                ErrorMessage = "Declared connection was not found.",
            };
        }

        if (existing.Status != SecurityDeclaredConnectionStatus.Active
            || existing.ExpirationUtc <= TimeProvider.System.UtcNowDateTime())
        {
            return new SecurityDeclaredConnectionRenewResult
            {
                Succeeded = false,
                ErrorMessage = "Only active declared connections can be renewed.",
            };
        }

        string approvedByActorKey = request.ApprovedByActorKey.Trim();
        SecurityDeclaredConnectionRenewalMutation mutation = new()
        {
            ConnectionId = existing.ConnectionId,
            ExpirationUtc = request.ExpirationUtc,
            ApprovedByActorKey = approvedByActorKey,
            PayloadHashSha256 = SecurityDeclaredConnectionGuard.ComputeRenewalPayloadHash(
                existing,
                request.ExpirationUtc,
                request.RenewedByActorKey,
                request.ApprovedByActorKey),
            UpdatedUtc = utcNow,
        };

        AuditEvent auditEvent = BuildAuditEvent(
            scope,
            approvedByActorKey,
            AuditEventTypes.SecurityDeclaredConnectionRenewed,
            connectionId,
            request,
            explicitActor: false);

        string operationLabel = $"{AuditEventTypes.SecurityDeclaredConnectionRenewed}:{connectionId:N}";

        await CommitScopedMutationWithRequiredAuditAsync(
            scope,
            operationLabel,
            auditEvent,
            cancellationToken,
            async (unitOfWork, ct) =>
            {
                if (unitOfWork.SupportsExternalTransaction)
                {
                    await _connectionRepository.UpdateRenewalInScopeAsync(
                        scope.ToProjectScopeKey(),
                        mutation,
                        ct,
                        unitOfWork.Connection,
                        unitOfWork.Transaction);
                    return;
                }

                await _connectionRepository.UpdateRenewalInScopeAsync(
                    scope.ToProjectScopeKey(),
                    mutation,
                    ct);
            });

        return new SecurityDeclaredConnectionRenewResult
        {
            Succeeded = true,
        };
    }

    public async Task<SecurityDeclaredConnectionRevokeResult> RevokeAsync(
        ScopeContext scope,
        Guid connectionId,
        string revokedByActorKey,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (connectionId == Guid.Empty)
        {
            return new SecurityDeclaredConnectionRevokeResult
            {
                Succeeded = false,
                ErrorMessage = "ConnectionId is required.",
            };
        }

        if (string.IsNullOrWhiteSpace(revokedByActorKey))
        {
            return new SecurityDeclaredConnectionRevokeResult
            {
                Succeeded = false,
                ErrorMessage = "RevokedByActorKey is required.",
            };
        }

        SecurityDeclaredConnectionRecord? existing =
            await _connectionRepository.TryGetByIdInScopeAsync(
                scope.ToProjectScopeKey(),
                connectionId,
                cancellationToken);

        if (existing is null)
        {
            return new SecurityDeclaredConnectionRevokeResult
            {
                Succeeded = false,
                ErrorMessage = "Declared connection was not found.",
            };
        }

        if (existing.Status != SecurityDeclaredConnectionStatus.Active)
        {
            return new SecurityDeclaredConnectionRevokeResult
            {
                Succeeded = false,
                ErrorMessage = "Only active declared connections can be revoked.",
            };
        }

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();
        string actorKey = revokedByActorKey.Trim();
        SecurityDeclaredConnectionRevokeMutation mutation = new()
        {
            ConnectionId = connectionId,
            RevokedByActorKey = actorKey,
            RevokedUtc = utcNow,
        };

        AuditEvent auditEvent = BuildAuditEvent(
            scope,
            actorKey,
            AuditEventTypes.SecurityDeclaredConnectionRevoked,
            connectionId,
            new { ConnectionId = connectionId },
            explicitActor: false);

        string operationLabel = $"{AuditEventTypes.SecurityDeclaredConnectionRevoked}:{connectionId:N}";

        await CommitScopedMutationWithRequiredAuditAsync(
            scope,
            operationLabel,
            auditEvent,
            cancellationToken,
            async (unitOfWork, ct) =>
            {
                if (unitOfWork.SupportsExternalTransaction)
                {
                    await _connectionRepository.RevokeInScopeAsync(
                        scope.ToProjectScopeKey(),
                        mutation,
                        ct,
                        unitOfWork.Connection,
                        unitOfWork.Transaction);
                    return;
                }

                await _connectionRepository.RevokeInScopeAsync(
                    scope.ToProjectScopeKey(),
                    mutation,
                    ct);
            });

        return new SecurityDeclaredConnectionRevokeResult
        {
            Succeeded = true,
        };
    }

    public async Task<IReadOnlyList<SecurityDeclaredConnectionRecord>> ListAsync(
        ScopeContext scope,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();
        IReadOnlyList<SecurityDeclaredConnectionRecord> records =
            await _connectionRepository.ListByScopeAsync(
                scope.ToProjectScopeKey(),
                cancellationToken);

        List<SecurityDeclaredConnectionRecord> results = [];

        foreach (SecurityDeclaredConnectionRecord record in records)
        {
            if (record.Status == SecurityDeclaredConnectionStatus.Active && record.ExpirationUtc <= utcNow)
            {
                results.Add(new SecurityDeclaredConnectionRecord
                {
                    ConnectionId = record.ConnectionId,
                    TenantId = record.TenantId,
                    WorkspaceId = record.WorkspaceId,
                    ProjectId = record.ProjectId,
                    FromCloudResourceId = record.FromCloudResourceId,
                    ToCloudResourceId = record.ToCloudResourceId,
                    RelationshipType = record.RelationshipType,
                    Rationale = record.Rationale,
                    EvidenceReference = record.EvidenceReference,
                    ExpirationUtc = record.ExpirationUtc,
                    Status = SecurityDeclaredConnectionStatus.Expired,
                    RequestedByActorKey = record.RequestedByActorKey,
                    ApprovedByActorKey = record.ApprovedByActorKey,
                    PayloadHashSha256 = record.PayloadHashSha256,
                    ExpiryProcessedUtc = record.ExpiryProcessedUtc,
                    CreatedUtc = record.CreatedUtc,
                    UpdatedUtc = record.UpdatedUtc,
                    RevokedUtc = record.RevokedUtc,
                    RevokedByActorKey = record.RevokedByActorKey,
                });

                continue;
            }

            results.Add(record);
        }

        return results;
    }

    public async Task<SecurityDeclaredConnectionExpirySweepResult> SweepExpiredAsync(
        ScopeContext scope,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();
        IReadOnlyList<SecurityDeclaredConnectionRecord> expired =
            await _connectionRepository.MarkExpiredInScopeAsync(scope.ToProjectScopeKey(), utcNow, cancellationToken);

        foreach (SecurityDeclaredConnectionRecord record in expired)
        {
            if (record.ExpiryProcessedUtc is not null)
            {
                continue;
            }

            SecurityDeclaredConnectionExpiryProcessedMutation mutation = new()
            {
                ConnectionId = record.ConnectionId,
                ProcessedUtc = utcNow,
            };

            AuditEvent auditEvent = BuildAuditEvent(
                scope,
                SecureNowArchitectConstants.SystemActorId,
                AuditEventTypes.SecurityDeclaredConnectionExpired,
                record.ConnectionId,
                new { ConnectionId = record.ConnectionId },
                explicitActor: true);

            string operationLabel = $"{AuditEventTypes.SecurityDeclaredConnectionExpired}:{record.ConnectionId:N}";

            bool applied = await CommitScopedMutationWithRequiredAuditWhenAppliedAsync(
                scope,
                operationLabel,
                auditEvent,
                cancellationToken,
                async (unitOfWork, ct) =>
                {
                    if (unitOfWork.SupportsExternalTransaction)
                    {
                        return await _connectionRepository.MarkExpiryProcessedInScopeAsync(
                            scope.ToProjectScopeKey(),
                            mutation,
                            ct,
                            unitOfWork.Connection,
                            unitOfWork.Transaction);
                    }

                    return await _connectionRepository.MarkExpiryProcessedInScopeAsync(
                        scope.ToProjectScopeKey(),
                        mutation,
                        ct);
                });

            if (!applied)
            {
                _logger.LogDebug(
                    "Declared connection expiry audit skipped because ExpiryProcessedUtc was already set (TenantId={TenantId}, ConnectionId={ConnectionId}).",
                    scope.TenantId,
                    record.ConnectionId);
            }
        }

        _logger.LogInformation(
            "Declared connection expiry sweep processed {ExpiredCount} rows for TenantId={TenantId}.",
            expired.Count,
            scope.TenantId);

        return new SecurityDeclaredConnectionExpirySweepResult
        {
            ExpiredCount = expired.Count,
        };
    }

    private Task CommitScopedMutationWithRequiredAuditAsync(
        ScopeContext scope,
        string operationLabel,
        AuditEvent auditEvent,
        CancellationToken cancellationToken,
        Func<IArchLucidUnitOfWork, CancellationToken, Task> mutateAsync) =>
        CommitScopedMutationWithRequiredAuditWhenAppliedAsync(
            scope,
            operationLabel,
            auditEvent,
            cancellationToken,
            async (unitOfWork, ct) =>
            {
                await mutateAsync(unitOfWork, ct);
                return true;
            });

    private async Task<bool> CommitScopedMutationWithRequiredAuditWhenAppliedAsync(
        ScopeContext scope,
        string operationLabel,
        AuditEvent auditEvent,
        CancellationToken cancellationToken,
        Func<IArchLucidUnitOfWork, CancellationToken, Task<bool>> mutateAsync)
    {
        await using IArchLucidUnitOfWork unitOfWork = await _unitOfWorkFactory.CreateAsync(cancellationToken);

        if (unitOfWork.SupportsExternalTransaction)
        {
            try
            {
                bool applied = await mutateAsync(unitOfWork, cancellationToken);
                if (!applied)
                {
                    await unitOfWork.RollbackAsync(CancellationToken.None);
                    return false;
                }

                await LogRequiredAsync(auditEvent, operationLabel, unitOfWork, cancellationToken);
                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch
            {
                await TryRollbackAfterFailureAsync(unitOfWork, operationLabel, scope);
                throw;
            }

            return true;
        }

        try
        {
            bool applied = await mutateAsync(unitOfWork, cancellationToken);
            if (!applied)
            {
                await unitOfWork.RollbackAsync(CancellationToken.None);
                return false;
            }

            // Mutation already applied on the InMemory path; do not let request cancellation abort
            // CommitAsync and skip the Required audit that follows (INV-003 sibling services).
            await unitOfWork.CommitAsync(CancellationToken.None);
        }
        catch
        {
            await TryRollbackAfterFailureAsync(unitOfWork, operationLabel, scope);
            throw;
        }

        // Required audit after commit: CancellationToken.None prevents client abort from orphaning
        // the durable row once the mutation has committed.
        await LogRequiredAsync(auditEvent, operationLabel, CancellationToken.None);
        return true;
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

    private async Task TryRollbackAfterFailureAsync(
        IArchLucidUnitOfWork unitOfWork,
        string operationLabel,
        ScopeContext scope)
    {
        try
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
        }
        catch (Exception rollbackError)
        {
            _logger.LogWarning(
                rollbackError,
                "Declared connection {Operation} rollback failed for TenantId={TenantId}; propagating the original failure.",
                operationLabel,
                scope.TenantId);
        }
    }

    private static AuditEvent BuildAuditEvent(
        ScopeContext scope,
        string actorId,
        string eventType,
        Guid connectionId,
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
                new { connectionId, payload },
                AuditJsonSerializationOptions.Instance),
        };
}