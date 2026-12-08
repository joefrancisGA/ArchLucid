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

namespace ArchLucid.Application.InfraEvidence.SecurityAssetAssertions;

/// <summary>
///     Co-commits <c>dbo.SecurityAssetAssertions</c> mutates with Required asset-assertion audit (INV-003 / TB-956).
/// </summary>
public sealed class SecurityAssetAssertionService(
    ISecurityAssetAssertionRepository assertionRepository,
    IProjectScopedOperationalSecurityFindingRepository findingRepository,
    ICloudResourceIdentityDirectory cloudResourceIdentityDirectory,
    IAuditService auditService,
    IArchLucidUnitOfWorkFactory unitOfWorkFactory,
    ILogger<SecurityAssetAssertionService> logger) : ISecurityAssetAssertionService
{
    private readonly ISecurityAssetAssertionRepository _assertionRepository =
        assertionRepository ?? throw new ArgumentNullException(nameof(assertionRepository));

    private readonly IProjectScopedOperationalSecurityFindingRepository _findingRepository =
        findingRepository ?? throw new ArgumentNullException(nameof(findingRepository));

    private readonly ICloudResourceIdentityDirectory _cloudResourceIdentityDirectory =
        cloudResourceIdentityDirectory ?? throw new ArgumentNullException(nameof(cloudResourceIdentityDirectory));

    private readonly IAuditService _auditService =
        auditService ?? throw new ArgumentNullException(nameof(auditService));

    private readonly IArchLucidUnitOfWorkFactory _unitOfWorkFactory =
        unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));

    private readonly ILogger<SecurityAssetAssertionService> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    public async Task<SecurityAssetAssertionCreateResult> CreateAsync(
        ScopeContext scope,
        SecurityAssetAssertionCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(request);

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();

        if (!SecurityAssetAssertionGuard.TryValidateCreateRequest(request, utcNow, out string? validationError))
        {
            return new SecurityAssetAssertionCreateResult
            {
                Succeeded = false,
                ErrorMessage = validationError,
            };
        }

        CloudResourceIdentityRecord? identity =
            await _cloudResourceIdentityDirectory.TryGetByCloudResourceIdInScopeAsync(
                scope,
                request.CloudResourceId,
                cancellationToken);

        if (!SecurityAssetAssertionDeclaredInfluenceGuard.TryValidateAiInfluenceTarget(
                request.EvidenceReference,
                identity?.ResourceType,
                out string? influenceTargetError))
        {
            return new SecurityAssetAssertionCreateResult
            {
                Succeeded = false,
                ErrorMessage = influenceTargetError,
            };
        }

        IReadOnlyList<SecurityAssetAssertionRecord> scopedAssertions =
            await _assertionRepository.ListByScopeAsync(scope.ToProjectScopeKey(), cancellationToken);

        bool existingActive = scopedAssertions.Any(assertion =>
            assertion.CloudResourceId == request.CloudResourceId
            && assertion.Status == SecurityAssetAssertionStatus.Active
            && assertion.ExpirationUtc > utcNow);

        if (existingActive)
        {
            return new SecurityAssetAssertionCreateResult
            {
                Succeeded = false,
                ErrorMessage = "An active asset assertion already exists for this cloud resource.",
            };
        }

        Guid assertionId = Guid.NewGuid();
        byte[] payloadHash = SecurityAssetAssertionGuard.ComputePayloadHash(request);

        SecurityAssetAssertionRecord record = new()
        {
            AssertionId = assertionId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            CloudResourceId = request.CloudResourceId,
            DataSensitivity = request.DataSensitivity,
            RegulatoryClass = request.RegulatoryClass,
            DeploymentEnvironment = request.DeploymentEnvironment,
            BusinessCriticality = request.BusinessCriticality,
            IsRevenueImpact = request.IsRevenueImpact,
            IsPatientImpact = request.IsPatientImpact,
            Rationale = request.Rationale.Trim(),
            EvidenceReference = request.EvidenceReference?.Trim(),
            ExpirationUtc = request.ExpirationUtc,
            Status = SecurityAssetAssertionStatus.Active,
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
            AuditEventTypes.SecurityAssetAssertionCreated,
            assertionId,
            request,
            explicitActor: false);

        string operationLabel = $"{AuditEventTypes.SecurityAssetAssertionCreated}:{assertionId:N}";

        await using IArchLucidUnitOfWork unitOfWork = await _unitOfWorkFactory.CreateAsync(cancellationToken);

        if (unitOfWork.SupportsExternalTransaction)
        {
            try
            {
                await _assertionRepository.InsertAsync(
                    record,
                    cancellationToken,
                    unitOfWork.Connection,
                    unitOfWork.Transaction);

                await LogRequiredAsync(auditEvent, operationLabel, unitOfWork, cancellationToken);
                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch
            {
                await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
                throw;
            }
        }
        else
        {
            try
            {
                await _assertionRepository.InsertAsync(record, cancellationToken);
                // InMemory / non-enlisted UoW: commit must not be skipped when the caller cancels (INV-003 post-commit Required audit).
                await unitOfWork.CommitAsync(CancellationToken.None);
            }
            catch
            {
                await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
                throw;
            }

            // Required audit after commit on InMemory path; do not pass caller cancellation (INV-003).
            await LogRequiredAsync(auditEvent, operationLabel, CancellationToken.None);
        }

        return new SecurityAssetAssertionCreateResult
        {
            Succeeded = true,
            AssertionId = assertionId,
        };
    }

    public async Task<SecurityAssetAssertionRenewResult> RenewAsync(
        ScopeContext scope,
        Guid assertionId,
        SecurityAssetAssertionRenewRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(request);

        if (assertionId == Guid.Empty)
        {
            return new SecurityAssetAssertionRenewResult
            {
                Succeeded = false,
                ErrorMessage = "AssertionId is required.",
            };
        }

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();

        if (!SecurityAssetAssertionGuard.TryValidateRenewRequest(request, utcNow, out string? validationError))
        {
            return new SecurityAssetAssertionRenewResult
            {
                Succeeded = false,
                ErrorMessage = validationError,
            };
        }

        SecurityAssetAssertionRecord? existing =
            await _assertionRepository.TryGetByIdInScopeAsync(
                scope.ToProjectScopeKey(),
                assertionId,
                cancellationToken);

        if (existing is null)
        {
            return new SecurityAssetAssertionRenewResult
            {
                Succeeded = false,
                ErrorMessage = "Security asset assertion was not found.",
            };
        }

        if (existing.Status != SecurityAssetAssertionStatus.Active)
        {
            return new SecurityAssetAssertionRenewResult
            {
                Succeeded = false,
                ErrorMessage = "Only active assertions can be renewed.",
            };
        }

        SecurityAssetAssertionRenewalMutation mutation = new()
        {
            AssertionId = existing.AssertionId,
            ExpirationUtc = request.ExpirationUtc,
            RequestedByActorKey = request.RenewedByActorKey.Trim(),
            ApprovedByActorKey = request.ApprovedByActorKey.Trim(),
            PayloadHashSha256 = SecurityAssetAssertionGuard.ComputeRenewalPayloadHash(
                existing,
                request.ExpirationUtc,
                request.RenewedByActorKey,
                request.ApprovedByActorKey),
            UpdatedUtc = utcNow,
        };

        string actorKey = request.ApprovedByActorKey.Trim();
        AuditEvent auditEvent = BuildAuditEvent(
            scope,
            actorKey,
            AuditEventTypes.SecurityAssetAssertionRenewed,
            assertionId,
            request,
            explicitActor: false);

        string operationLabel = $"{AuditEventTypes.SecurityAssetAssertionRenewed}:{assertionId:N}";

        await CommitScopedMutationWithRequiredAuditAsync(
            scope,
            operationLabel,
            auditEvent,
            cancellationToken,
            async (unitOfWork, ct) =>
            {
                if (unitOfWork.SupportsExternalTransaction)
                {
                    await _assertionRepository.UpdateRenewalInScopeAsync(
                        scope.ToProjectScopeKey(),
                        mutation,
                        ct,
                        unitOfWork.Connection,
                        unitOfWork.Transaction);
                    return;
                }

                await _assertionRepository.UpdateRenewalInScopeAsync(
                    scope.ToProjectScopeKey(),
                    mutation,
                    ct);
            });

        return new SecurityAssetAssertionRenewResult { Succeeded = true };
    }

    public async Task<SecurityAssetAssertionRevokeResult> RevokeAsync(
        ScopeContext scope,
        Guid assertionId,
        string revokedByActorKey,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (assertionId == Guid.Empty)
        {
            return new SecurityAssetAssertionRevokeResult
            {
                Succeeded = false,
                ErrorMessage = "AssertionId is required.",
            };
        }

        if (string.IsNullOrWhiteSpace(revokedByActorKey))
        {
            return new SecurityAssetAssertionRevokeResult
            {
                Succeeded = false,
                ErrorMessage = "RevokedByActorKey is required.",
            };
        }

        SecurityAssetAssertionRecord? existing =
            await _assertionRepository.TryGetByIdInScopeAsync(
                scope.ToProjectScopeKey(),
                assertionId,
                cancellationToken);

        if (existing is null)
        {
            return new SecurityAssetAssertionRevokeResult
            {
                Succeeded = false,
                ErrorMessage = "Security asset assertion was not found.",
            };
        }

        if (existing.Status != SecurityAssetAssertionStatus.Active)
        {
            return new SecurityAssetAssertionRevokeResult
            {
                Succeeded = false,
                ErrorMessage = "Only active assertions can be revoked.",
            };
        }

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();
        string actorKey = revokedByActorKey.Trim();
        SecurityAssetAssertionRevokeMutation mutation = new()
        {
            AssertionId = assertionId,
            RevokedByActorKey = actorKey,
            RevokedUtc = utcNow,
        };

        AuditEvent auditEvent = BuildAuditEvent(
            scope,
            actorKey,
            AuditEventTypes.SecurityAssetAssertionRevoked,
            assertionId,
            existing,
            explicitActor: false);

        string operationLabel = $"{AuditEventTypes.SecurityAssetAssertionRevoked}:{assertionId:N}";

        await CommitScopedMutationWithRequiredAuditAsync(
            scope,
            operationLabel,
            auditEvent,
            cancellationToken,
            async (unitOfWork, ct) =>
            {
                if (unitOfWork.SupportsExternalTransaction)
                {
                    await _assertionRepository.RevokeInScopeAsync(
                        scope.ToProjectScopeKey(),
                        mutation,
                        ct,
                        unitOfWork.Connection,
                        unitOfWork.Transaction);
                    return;
                }

                await _assertionRepository.RevokeInScopeAsync(
                    scope.ToProjectScopeKey(),
                    mutation,
                    ct);
            });

        return new SecurityAssetAssertionRevokeResult { Succeeded = true };
    }

    public async Task<IReadOnlyList<SecurityAssetAssertionRecord>> ListAsync(
        ScopeContext scope,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        await SweepExpiredAsync(scope, cancellationToken);

        return await _assertionRepository.ListByScopeAsync(
            scope.ToProjectScopeKey(),
            cancellationToken);
    }

    public async Task<SecurityAssetAssertionExpirySweepResult> SweepExpiredAsync(
        ScopeContext scope,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();

        IReadOnlyList<SecurityAssetAssertionRecord> expiredRecords =
            await _assertionRepository.MarkExpiredInScopeAsync(
                scope.ToProjectScopeKey(),
                utcNow,
                cancellationToken);

        int observationsCreated = 0;

        foreach (SecurityAssetAssertionRecord expired in expiredRecords)
        {
            if (expired.ExpiryProcessedUtc.HasValue)
            {
                continue;
            }

            int created = await CreateExpiryObservationsAsync(
                scope,
                expired,
                utcNow,
                cancellationToken);

            observationsCreated += created;

            SecurityAssetAssertionExpiryProcessedMutation mutation = new()
            {
                AssertionId = expired.AssertionId,
                ProcessedUtc = utcNow,
            };

            AuditEvent auditEvent = BuildAuditEvent(
                scope,
                SecureNowArchitectConstants.SystemActorId,
                AuditEventTypes.SecurityAssetAssertionExpired,
                expired.AssertionId,
                expired,
                explicitActor: true);

            string operationLabel = $"{AuditEventTypes.SecurityAssetAssertionExpired}:{expired.AssertionId:N}";

            await CommitScopedMutationWithRequiredAuditAsync(
                scope,
                operationLabel,
                auditEvent,
                cancellationToken,
                async (unitOfWork, ct) =>
                {
                    if (unitOfWork.SupportsExternalTransaction)
                    {
                        await _assertionRepository.MarkExpiryProcessedInScopeAsync(
                            scope.ToProjectScopeKey(),
                            mutation,
                            ct,
                            unitOfWork.Connection,
                            unitOfWork.Transaction);
                        return;
                    }

                    await _assertionRepository.MarkExpiryProcessedInScopeAsync(
                        scope.ToProjectScopeKey(),
                        mutation,
                        ct);
                });
        }

        if (expiredRecords.Count > 0)
        {
            _logger.LogInformation(
                "Security asset assertion expiry sweep processed {ExpiredCount} assertions for tenant {TenantId}.",
                expiredRecords.Count,
                scope.TenantId);
        }

        return new SecurityAssetAssertionExpirySweepResult
        {
            ExpiredCount = expiredRecords.Count,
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
        string scopedOperationLabel = $"{operationLabel}@tenant:{scope.TenantId:N}";

        await using IArchLucidUnitOfWork unitOfWork = await _unitOfWorkFactory.CreateAsync(cancellationToken);

        if (unitOfWork.SupportsExternalTransaction)
        {
            try
            {
                await mutateAsync(unitOfWork, cancellationToken);
                await LogRequiredAsync(auditEvent, scopedOperationLabel, unitOfWork, cancellationToken);
                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch
            {
                await TryRollbackAfterFailureAsync(unitOfWork, scopedOperationLabel);
                throw;
            }

            return;
        }

        try
        {
            await mutateAsync(unitOfWork, cancellationToken);
            // InMemory / non-enlisted UoW: commit must not be skipped when the caller cancels (INV-003 post-commit Required audit).
            await unitOfWork.CommitAsync(CancellationToken.None);
        }
        catch
        {
            await TryRollbackAfterFailureAsync(unitOfWork, scopedOperationLabel);
            throw;
        }

        // Required audit after commit on InMemory path; do not pass caller cancellation (INV-003).
        await LogRequiredAsync(auditEvent, scopedOperationLabel, CancellationToken.None);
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
                "Asset assertion {Operation} rollback failed; propagating the original failure.",
                operationLabel);
        }
    }

    private static AuditEvent BuildAuditEvent(
        ScopeContext scope,
        string actorId,
        string eventType,
        Guid assertionId,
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
                new { assertionId, payload },
                AuditJsonSerializationOptions.Instance),
        };

    private async Task<int> CreateExpiryObservationsAsync(
        ScopeContext scope,
        SecurityAssetAssertionRecord expired,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<OperationalSecurityFindingRecord> findings =
            await _findingRepository.ListByCloudResourceIdInScopeAsync(
                scope.ToProjectScopeKey(),
                expired.CloudResourceId,
                cancellationToken);

        if (findings.Count == 0)
        {
            return 0;
        }

        int created = 0;

        foreach (OperationalSecurityFindingRecord finding in findings.Where(finding =>
                     finding.WorkspaceId == expired.WorkspaceId
                     && finding.ProjectId == expired.ProjectId))
        {
            byte[] observationHash = SecurityAssetAssertionGuard.ComputeExpiryObservationHash(
                expired.AssertionId, finding.FindingId);
            IReadOnlyList<OperationalSecurityFindingObservationRecord> observations =
                await _findingRepository.ListObservationsByFindingInScopeAsync(scope.ToProjectScopeKey(), finding.FindingId, cancellationToken);

            if (observations.Any(observation =>
                    string.Equals(
                        observation.SourceSystem,
                        SecurityAssetAssertionConstants.AssertionExpirySourceSystem,
                        StringComparison.Ordinal)
                    && OperationalSecurityFindingGuard.PayloadHashesEqual(
                        observation.PayloadHashSha256,
                        observationHash)))
            {
                continue;
            }

            OperationalSecurityFindingObservationRecord observation = new()
            {
                // Retrying the same assertion and finding uses the same observation key.
                ObservationId = new Guid(observationHash.AsSpan(0, 16)),
                FindingId = finding.FindingId,
                TenantId = scope.TenantId,
                ObservedUtc = utcNow,
                Status = finding.Status,
                Severity = finding.Severity,
                RiskScore = finding.RiskScore,
                Summary =
                    "Human asset assertion expired; crown-jewel classification no longer applies to ranking.",
                PayloadHashSha256 = observationHash,
                SourceSystem = SecurityAssetAssertionConstants.AssertionExpirySourceSystem,
            };

            OperationalSecurityFindingRecord updated = CloneFinding(finding, utcNow);

            await _findingRepository.UpdateInScopeAsync(
                scope.ToProjectScopeKey(),
                ToMutation(updated),
                [],
                ToMutation(observation),
                cancellationToken);
            created++;
        }

        return created;
    }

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
        DateTime utcNow) =>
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
            LastObservedUtc = utcNow,
            Status = source.Status,
            RawEvidenceReference = source.RawEvidenceReference,
            AssessmentId = source.AssessmentId,
            InventoryDiffId = source.InventoryDiffId,
            AuditEvidenceSnapshotId = source.AuditEvidenceSnapshotId,
            PathId = source.PathId,
            PayloadHashSha256 = source.PayloadHashSha256,
            CreatedUtc = source.CreatedUtc,
            UpdatedUtc = utcNow,
        };
}