using System.Text.Json;
using System.Text.RegularExpressions;

using ArchLucid.Application.InfraEvidence.Mermaid;
using ArchLucid.Contracts.Governance;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Serialization;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.InfraEvidence.SecureNowQuestionDispositions;

/// <summary>
///     Co-commits SecureNow question disposition upserts with Required durable audit (INV-003 / TB-956).
/// </summary>
public sealed class SecureNowQuestionDispositionService(
    ISecureNowQuestionDispositionRepository dispositionRepository,
    IAzureInventorySnapshotRepository snapshotRepository,
    IAuditService auditService,
    IArchLucidUnitOfWorkFactory unitOfWorkFactory,
    ILogger<SecureNowQuestionDispositionService> logger,
    IOperatorInferredConnectionRepository? inferredConnectionRepository = null,
    IEffectiveGovernanceLoader? effectiveGovernanceLoader = null,
    IAzureInventorySnapshotGraphResolver? graphResolver = null,
    TimeProvider? timeProvider = null) : ISecureNowQuestionDispositionService
{
    private readonly ISecureNowQuestionDispositionRepository _dispositionRepository =
        dispositionRepository ?? throw new ArgumentNullException(nameof(dispositionRepository));

    private readonly IAzureInventorySnapshotRepository _snapshotRepository =
        snapshotRepository ?? throw new ArgumentNullException(nameof(snapshotRepository));

    private readonly IAuditService _auditService =
        auditService ?? throw new ArgumentNullException(nameof(auditService));

    private readonly IArchLucidUnitOfWorkFactory _unitOfWorkFactory =
        unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));

    private readonly ILogger<SecureNowQuestionDispositionService> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    private readonly TimeProvider clock = timeProvider ?? TimeProvider.System;
    private readonly SecureNowQuestionCompiler questionCompiler = new();
    private readonly SecureNowPackQuestionCandidateBuilder packQuestionCandidateBuilder = new();
    private static readonly TimeSpan MaximumDispositionLifetime = TimeSpan.FromDays(90);
    private const int MaximumQuestionKeyLength = 256;
    private const int MaximumDispositionTextLength = 4000;
    private static readonly Regex VersionedQuestionKey = new(
        @"@v[1-9][0-9]*$",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public async Task<IReadOnlyList<SecureNowQuestionRecord>> ListQuestionsAsync(
        ScopeContext scope,
        Guid snapshotId,
        CancellationToken cancellationToken = default)
    {
        return await CompileQuestionsAsync(
            scope,
            snapshotId,
            includeInferredConnections: true,
            cancellationToken);
    }

    private async Task<IReadOnlyList<SecureNowQuestionRecord>> CompileQuestionsAsync(
        ScopeContext scope,
        Guid snapshotId,
        bool includeInferredConnections,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        AzureInventorySnapshotDetailReadModel? snapshot =
            await _snapshotRepository.TryGetSnapshotDetailAsync(scope, snapshotId, cancellationToken);

        if (snapshot is null || string.IsNullOrWhiteSpace(snapshot.Header.SubscriptionId))
            return [];

        IReadOnlyList<SecureNowQuestionDispositionRecord> dispositions =
            await _dispositionRepository.ListByTenantAndSubscriptionAsync(
                scope.TenantId,
                Normalize(snapshot.Header.SubscriptionId),
                cancellationToken);
        IReadOnlyList<OperatorInferredConnectionRecord> inferred =
            !includeInferredConnections || inferredConnectionRepository is null
                ? []
                : await inferredConnectionRepository.ListBySnapshotAsync(
                    scope.TenantId,
                    snapshotId,
                    cancellationToken);

        IReadOnlyList<SecureNowDiagramQuestionCandidate> candidates =
            SecureNowDiagramQuestionCandidateBuilder.Build(snapshot);
        IReadOnlyList<SecureNowPackQuestionCandidate> packCandidates =
            await BuildPackCandidatesAsync(scope, snapshotId, snapshot, cancellationToken);

        return questionCompiler.Compile(
            scope,
            snapshot,
            packCandidates,
            candidates,
            inferred,
            dispositions);
    }

    private async Task<IReadOnlyList<SecureNowPackQuestionCandidate>> BuildPackCandidatesAsync(
        ScopeContext scope,
        Guid snapshotId,
        AzureInventorySnapshotDetailReadModel snapshot,
        CancellationToken cancellationToken)
    {
        if (effectiveGovernanceLoader is null || graphResolver is null)
            return [];

        PolicyPackContentDocument effectiveContent = await effectiveGovernanceLoader.LoadEffectiveContentAsync(
            scope.TenantId,
            scope.WorkspaceId,
            scope.ProjectId,
            cancellationToken);

        AzureInventorySnapshotGraphResolveResult graphResult =
            graphResolver.ResolveGraphFromSnapshot(snapshot);
        GraphSnapshot? graph = graphResult.Succeeded ? graphResult.Graph : null;

        return packQuestionCandidateBuilder.Build(
            effectiveContent,
            graph,
            snapshot.Header.SubscriptionId!);
    }

    public async Task<IReadOnlyList<SecureNowQuestionDispositionRecord>> ListAsync(
        ScopeContext scope,
        Guid snapshotId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        AzureInventorySnapshotRecord? snapshot =
            await _snapshotRepository.TryGetBySnapshotIdAsync(scope, snapshotId, cancellationToken);

        if (snapshot is null || string.IsNullOrWhiteSpace(snapshot.SubscriptionId))
            return [];

        IReadOnlyList<SecureNowQuestionDispositionRecord> records =
            await _dispositionRepository.ListByTenantAndSubscriptionAsync(
                scope.TenantId,
                Normalize(snapshot.SubscriptionId),
                cancellationToken);

        DateTime now = clock.UtcNowDateTime();
        return records
            .Select(record => record with { IsExpired = record.ExpirationUtc <= now })
            .ToList();
    }

    public Task<SecureNowQuestionDispositionMutationResult> AnswerAsync(
        ScopeContext scope,
        Guid snapshotId,
        SecureNowQuestionDispositionWriteRequest request,
        string actorKey,
        CancellationToken cancellationToken = default) =>
        WriteAsync(
            scope,
            snapshotId,
            request,
            actorKey,
            SecureNowQuestionDispositionStatus.Answered,
            cancellationToken);

    public Task<SecureNowQuestionDispositionMutationResult> IgnoreAsync(
        ScopeContext scope,
        Guid snapshotId,
        SecureNowQuestionDispositionWriteRequest request,
        string actorKey,
        CancellationToken cancellationToken = default) =>
        WriteAsync(
            scope,
            snapshotId,
            request,
            actorKey,
            SecureNowQuestionDispositionStatus.Ignored,
            cancellationToken);

    public async Task<SecureNowQuestionDispositionMutationResult> ReopenAsync(
        ScopeContext scope,
        Guid snapshotId,
        SecureNowQuestionDispositionReopenRequest request,
        string actorKey,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(request);

        string dispositionResourceId =
            SecureNowQuestionDispositionResourceIdResolver.ResolveForReopen(
                request.SubscriptionId,
                request.ResourceId);

        string? validationError = ValidateIdentity(
            request.SubscriptionId,
            dispositionResourceId,
            request.QuestionKey,
            request.Reason,
            actorKey);

        if (validationError is not null)
            return Failed(validationError);

        if (!await OwnsSnapshotAsync(scope, snapshotId, request.SubscriptionId, cancellationToken))
            return Failed("Snapshot was not found.");

        SecureNowQuestionDispositionRecord? existing =
            await _dispositionRepository.TryGetByIdentityAsync(
                scope.TenantId,
                Normalize(request.SubscriptionId),
                dispositionResourceId,
                NormalizeQuestionKey(request.QuestionKey),
                cancellationToken);

        if (existing is null)
            return Failed("Question disposition was not found.");

        DateTime now = clock.UtcNowDateTime();
        SecureNowQuestionDispositionRecord reopened = new()
        {
            DispositionId = existing.DispositionId,
            TenantId = existing.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            SnapshotId = snapshotId,
            SubscriptionId = existing.SubscriptionId,
            ResourceId = existing.ResourceId,
            QuestionKey = existing.QuestionKey,
            Source = existing.Source,
            ScopeKind = existing.ScopeKind,
            Status = SecureNowQuestionDispositionStatus.Open,
            AnswerCode = null,
            AnswerText = null,
            Reason = string.Empty,
            ExpirationUtc = existing.ExpirationUtc > now
                ? existing.ExpirationUtc
                : now.Add(MaximumDispositionLifetime),
            EvidenceFingerprint = existing.EvidenceFingerprint,
            ActorKey = actorKey.Trim(),
            UpdatedUtc = now,
            AuditEntries = existing.AuditEntries
                .Append(new SecureNowQuestionDispositionAuditEntry
                {
                    Action = "Reopened",
                    ActorKey = actorKey.Trim(),
                    OccurredUtc = now,
                    Reason = request.Reason.Trim(),
                })
                .ToList(),
        };

        return await CommitDispositionWithRequiredAuditAsync(
            scope,
            snapshotId,
            actorKey,
            AuditEventTypes.SecureNowQuestionDispositionReopened,
            reopened,
            existing.AuditEntries.Count,
            request.Reason,
            cancellationToken);
    }

    private async Task<SecureNowQuestionDispositionMutationResult> WriteAsync(
        ScopeContext scope,
        Guid snapshotId,
        SecureNowQuestionDispositionWriteRequest request,
        string actorKey,
        SecureNowQuestionDispositionStatus status,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(request);

        if (request.ExpirationUtc is { Kind: DateTimeKind.Local } localExpiration)
            request = request with { ExpirationUtc = localExpiration.ToUniversalTime() };

        string dispositionResourceId = ResolveDispositionResourceId(
            request.SubscriptionId,
            request.ResourceId,
            request.ScopeKind);

        string? validationError = ValidateWriteRequest(
            request,
            actorKey,
            status,
            dispositionResourceId,
            clock.UtcNowDateTime());

        if (validationError is not null)
            return Failed(validationError);

        if (!await OwnsSnapshotAsync(scope, snapshotId, request.SubscriptionId, cancellationToken))
            return Failed("Snapshot was not found.");

        if (status is SecureNowQuestionDispositionStatus.Answered
            or SecureNowQuestionDispositionStatus.Ignored)
        {
            string? mutationValidationError = await ValidateMutationAgainstCompiledQuestionAsync(
                scope,
                snapshotId,
                request,
                request.Source == SecureNowQuestionSource.InferredConnection,
                cancellationToken);

            if (mutationValidationError is not null)
                return Failed(mutationValidationError);
        }

        SecureNowQuestionDispositionRecord? existing =
            await _dispositionRepository.TryGetByIdentityAsync(
                scope.TenantId,
                Normalize(request.SubscriptionId),
                dispositionResourceId,
                NormalizeQuestionKey(request.QuestionKey),
                cancellationToken);

        DateTime now = clock.UtcNowDateTime();
        string? expirationError = ValidateExpiration(request.ExpirationUtc, now);
        if (expirationError is not null)
            return Failed(expirationError);

        DateTime expirationUtc = request.ExpirationUtc ?? now.Add(MaximumDispositionLifetime);
        SecureNowQuestionDispositionRecord record = new()
        {
            DispositionId = existing?.DispositionId ?? Guid.NewGuid(),
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            SnapshotId = snapshotId,
            SubscriptionId = Normalize(request.SubscriptionId),
            ResourceId = dispositionResourceId,
            QuestionKey = NormalizeQuestionKey(request.QuestionKey),
            Source = request.Source,
            ScopeKind = request.ScopeKind,
            Status = status,
            AnswerCode = status == SecureNowQuestionDispositionStatus.Answered
                ? request.AnswerCode?.Trim()
                : null,
            AnswerText = status == SecureNowQuestionDispositionStatus.Answered
                ? request.AnswerText?.Trim()
                : null,
            Reason = request.Reason.Trim(),
            ExpirationUtc = expirationUtc,
            EvidenceFingerprint = request.EvidenceFingerprint.Trim(),
            ActorKey = actorKey.Trim(),
            UpdatedUtc = now,
            AuditEntries = (existing?.AuditEntries ?? [])
                .Append(new SecureNowQuestionDispositionAuditEntry
                {
                    Action = status.ToString(),
                    ActorKey = actorKey.Trim(),
                    OccurredUtc = now,
                    Reason = request.Reason.Trim(),
                })
                .ToList(),
        };

        return await CommitDispositionWithRequiredAuditAsync(
            scope,
            snapshotId,
            actorKey,
            ResolveRequiredEventType(status),
            record,
            existing?.AuditEntries.Count,
            request.Reason,
            cancellationToken);
    }

    private async Task<bool> OwnsSnapshotAsync(
        ScopeContext scope,
        Guid snapshotId,
        string subscriptionId,
        CancellationToken cancellationToken)
    {
        if (snapshotId == Guid.Empty)
            return false;

        AzureInventorySnapshotRecord? snapshot =
            await _snapshotRepository.TryGetBySnapshotIdAsync(scope, snapshotId, cancellationToken);
        return snapshot is not null
               && string.Equals(
                   Normalize(snapshot.SubscriptionId),
                   Normalize(subscriptionId),
                   StringComparison.Ordinal);
    }

    private async Task<string?> ValidateMutationAgainstCompiledQuestionAsync(
        ScopeContext scope,
        Guid snapshotId,
        SecureNowQuestionDispositionWriteRequest request,
        bool includeInferredConnections,
        CancellationToken cancellationToken)
    {
        SecureNowQuestionRecord? question = await TryFindCompiledQuestionAsync(
            scope,
            snapshotId,
            request,
            includeInferredConnections,
            cancellationToken);

        if (question is null)
            return "Question was not found.";

        if (!string.Equals(
                question.EvidenceFingerprint,
                request.EvidenceFingerprint.Trim(),
                StringComparison.Ordinal))
            return "Question evidence has changed.";

        if (request.AnswerCode is null)
            return null;

        return question.AnswerCodes.Contains(
                   request.AnswerCode.Trim(),
                   StringComparer.OrdinalIgnoreCase)
            ? null
            : "AnswerCode is invalid.";
    }

    private async Task<SecureNowQuestionRecord?> TryFindCompiledQuestionAsync(
        ScopeContext scope,
        Guid snapshotId,
        SecureNowQuestionDispositionWriteRequest request,
        bool includeInferredConnections,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<SecureNowQuestionRecord> questions =
            await CompileQuestionsAsync(
                scope,
                snapshotId,
                includeInferredConnections,
                cancellationToken);

        string dispositionResourceId = ResolveDispositionResourceId(
            request.SubscriptionId,
            request.ResourceId,
            request.ScopeKind);

        return questions.FirstOrDefault(item =>
            string.Equals(item.SubscriptionId, Normalize(request.SubscriptionId), StringComparison.OrdinalIgnoreCase)
            && string.Equals(
                ResolveDispositionResourceId(item.SubscriptionId, item.ResourceId, item.ScopeKind),
                dispositionResourceId,
                StringComparison.OrdinalIgnoreCase)
            && string.Equals(
                item.QuestionKey,
                NormalizeQuestionKey(request.QuestionKey),
                StringComparison.OrdinalIgnoreCase));
    }

    private static string? ValidateWriteRequest(
        SecureNowQuestionDispositionWriteRequest request,
        string actorKey,
        SecureNowQuestionDispositionStatus status,
        string dispositionResourceId,
        DateTime now)
    {
        string? identityError = ValidateIdentity(
            request.SubscriptionId,
            dispositionResourceId,
            request.QuestionKey,
            request.Reason,
            actorKey);

        if (identityError is not null)
            return identityError;

        if (request.Reason.Trim().Length > MaximumDispositionTextLength)
            return "Reason is too long.";

        if (status == SecureNowQuestionDispositionStatus.Answered
            && request.AnswerText?.Trim().Length > MaximumDispositionTextLength)
            return "AnswerText is too long.";

        if (string.IsNullOrWhiteSpace(request.EvidenceFingerprint))
            return "EvidenceFingerprint is required.";

        if (!Enum.IsDefined(request.Source))
            return "Source is invalid.";

        if (!Enum.IsDefined(request.ScopeKind))
            return "ScopeKind is invalid.";

        if (status == SecureNowQuestionDispositionStatus.Answered
            && string.IsNullOrWhiteSpace(request.AnswerCode))
            return "AnswerCode is required.";

        return ValidateExpiration(request.ExpirationUtc, now);
    }

    private static string? ValidateIdentity(
        string subscriptionId,
        string resourceId,
        string questionKey,
        string reason,
        string actorKey)
    {
        if (string.IsNullOrWhiteSpace(subscriptionId))
            return "SubscriptionId is required.";

        if (string.IsNullOrWhiteSpace(questionKey) || !VersionedQuestionKey.IsMatch(questionKey.Trim()))
            return "QuestionKey must end with a positive version such as @v1.";

        if (questionKey.Trim().Length > MaximumQuestionKeyLength)
            return "QuestionKey is too long.";

        if (string.IsNullOrWhiteSpace(resourceId))
            return "ResourceId is required.";

        if (string.IsNullOrWhiteSpace(reason))
            return "Reason is required.";

        if (string.IsNullOrWhiteSpace(actorKey))
            return "ActorKey is required.";

        if (resourceId.Length > 2048)
            return "ResourceId is too long.";
        return null;
    }

    private static string? ValidateExpiration(DateTime? expirationUtc, DateTime now)
    {
        DateTime expiration = expirationUtc ?? now.Add(MaximumDispositionLifetime);

        if (expiration <= now)
            return "ExpirationUtc must be in the future.";

        if (expiration > now.Add(MaximumDispositionLifetime).AddMinutes(1))
            return "ExpirationUtc cannot be more than 90 days ahead.";
        return null;
    }

    private async Task<SecureNowQuestionDispositionMutationResult> CommitDispositionWithRequiredAuditAsync(
        ScopeContext scope,
        Guid snapshotId,
        string actorKey,
        string eventType,
        SecureNowQuestionDispositionRecord record,
        int? expectedAuditEntryCount,
        string reason,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);

        string operationLabel =
            $"{eventType}:{record.DispositionId:N}";

        await using (IArchLucidUnitOfWork unitOfWork = await _unitOfWorkFactory.CreateAsync(cancellationToken))
        {
            if (unitOfWork.SupportsExternalTransaction)
            {
                try
                {
                    bool upserted = await _dispositionRepository.TryUpsertAsync(
                        record,
                        expectedAuditEntryCount,
                        cancellationToken,
                        unitOfWork.Connection,
                        unitOfWork.Transaction);

                    if (!upserted)
                    {
                        await TryRollbackAsync(unitOfWork, operationLabel);
                        return Failed("Question disposition changed. Reload it before saving.");
                    }

                    // Build after successful upsert so conflict paths skip JSON serialization.
                    AuditEvent auditEvent = BuildAuditEvent(scope, snapshotId, actorKey, eventType, record, reason);

                    await DurableAuditLogRetry.LogOrThrowAsync(
                        ct => _auditService.LogAsync(auditEvent, unitOfWork, ct),
                        _logger,
                        operationLabel,
                        cancellationToken,
                        auditEventTypeForMetrics: eventType);

                    await unitOfWork.CommitAsync(cancellationToken);
                }
                catch
                {
                    await TryRollbackAsync(unitOfWork, operationLabel);
                    throw;
                }

                return new SecureNowQuestionDispositionMutationResult { Succeeded = true, Record = record };
            }

            bool upsertedInMemory = await _dispositionRepository.TryUpsertAsync(
                record,
                expectedAuditEntryCount,
                cancellationToken);

            if (!upsertedInMemory)
                return Failed("Question disposition changed. Reload it before saving.");

            AuditEvent auditEventInMemory = BuildAuditEvent(scope, snapshotId, actorKey, eventType, record, reason);

            try
            {
                // Disposition row already applied on the InMemory path; do not let request cancellation
                // abort CommitAsync and skip the Required audit that follows.
                await unitOfWork.CommitAsync(CancellationToken.None);
            }
            catch
            {
                await TryRollbackAsync(unitOfWork, operationLabel);
                throw;
            }

            await DurableAuditLogRetry.LogOrThrowAsync(
                ct => _auditService.LogAsync(auditEventInMemory, ct),
                _logger,
                operationLabel,
                CancellationToken.None,
                auditEventTypeForMetrics: eventType);

            return new SecureNowQuestionDispositionMutationResult { Succeeded = true, Record = record };
        }
    }

    private async Task TryRollbackAsync(IArchLucidUnitOfWork unitOfWork, string operationLabel)
    {
        try
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
        }
        catch (Exception rollbackError)
        {
            _logger.LogWarning(
                rollbackError,
                "SecureNow question disposition {Operation} rollback failed; propagating the original failure.",
                operationLabel);
        }
    }

    private static AuditEvent BuildAuditEvent(
        ScopeContext scope,
        Guid snapshotId,
        string actorKey,
        string eventType,
        SecureNowQuestionDispositionRecord record,
        string reason) =>
        new()
        {
            EventType = eventType,
            ActorUserId = actorKey.Trim(),
            ActorUserName = actorKey.Trim(),
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            DataJson = JsonSerializer.Serialize(
                new
                {
                    snapshotId,
                    record.DispositionId,
                    record.SubscriptionId,
                    record.ResourceId,
                    record.QuestionKey,
                    reason,
                },
                AuditJsonSerializationOptions.Instance),
        };

    private static string ResolveRequiredEventType(SecureNowQuestionDispositionStatus status) =>
        status switch
        {
            SecureNowQuestionDispositionStatus.Answered =>
                AuditEventTypes.SecureNowQuestionDispositionAnswered,
            SecureNowQuestionDispositionStatus.Ignored =>
                AuditEventTypes.SecureNowQuestionDispositionIgnored,
            _ => throw new InvalidOperationException(
                $"Status '{status}' does not map to a Required SecureNow question disposition audit type."),
        };

    private static SecureNowQuestionDispositionMutationResult Failed(string errorMessage) =>
        new() { Succeeded = false, ErrorMessage = errorMessage };

    private static string Normalize(string? value) => value?.Trim().ToLowerInvariant() ?? string.Empty;

    private static string NormalizeResourceId(string? value) => Normalize(value);

    private static string ResolveDispositionResourceId(
        string subscriptionId,
        string? resourceId,
        SecureNowQuestionScopeKind scopeKind) =>
        SecureNowQuestionDispositionResourceIdResolver.Resolve(subscriptionId, resourceId, scopeKind);

    private static string NormalizeQuestionKey(string? questionKey) =>
        questionKey?.Trim().ToLowerInvariant() ?? string.Empty;


}