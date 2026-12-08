using System.Text.Json;

using ArchLucid.Application.Governance.RiskExceptions;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Persistence.ApplicationPorts.Data.Repositories;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Serialization;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Governance;

/// <summary>Trusted SQL append + FND-137 index handoff for conditional approval history.</summary>
public sealed class RiskExceptionConditionalApprovalRecordingService(
    IRiskExceptionRepository riskExceptionRepository,
    IRiskExceptionConditionalApprovalReader conditionalApprovalReader,
    IRiskExceptionConditionalApprovalWriter conditionalApprovalWriter,
    RiskExceptionConditionalApprovalRecordedPublisher recordedPublisher,
    IAuditService auditService,
    ILogger<RiskExceptionConditionalApprovalRecordingService> logger)
{
    public async Task<RiskExceptionConditionalApprovalHistoryView> RecordAsync(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        RecordRiskExceptionConditionalApprovalRequest request,
        string actorUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        if (riskExceptionId == Guid.Empty)
            throw new ArgumentException("Risk exception id is required.", nameof(riskExceptionId));

        string actor = actorUserId.Trim();

        if (string.IsNullOrWhiteSpace(actor))
            throw new ArgumentException("Actor user id is required.", nameof(actorUserId));

        RiskExceptionRecord? record =
            await riskExceptionRepository.GetByIdAsync(scope.TenantId, riskExceptionId, cancellationToken);

        if (record is null
            || record.WorkspaceId != scope.WorkspaceId
            || record.ProjectId != scope.ProjectId)
        {
            throw new InvalidOperationException("Risk exception was not found.");
        }

        if (record.Status != RiskExceptionStatus.Active)
            throw new ConflictException("Conditional approval can only be recorded for an active risk exception.");

        ConditionalApprovalHistoryRead latest = await conditionalApprovalReader.ReadLatestAsync(
            scope,
            riskExceptionId,
            record.FindingId,
            cancellationToken);

        if (latest.Status == ConditionalApprovalHistoryStatus.NotFound)
            throw new InvalidOperationException("Risk exception was not found.");

        (int revision, int? previousRevision) = ResolveNextRevision(latest);

        if (!string.Equals(request.ApproverUserId.Trim(), actor, StringComparison.Ordinal))
            throw new ArgumentException("Approver must match the authenticated actor for conditional approval recording.");

        RiskExceptionConditionalApprovalBasis basis = new(
            SchemaVersion: 1,
            Revision: revision,
            PreviousRevision: previousRevision,
            riskExceptionId,
            scope.TenantId,
            scope.WorkspaceId,
            scope.ProjectId,
            record.FindingId,
            request.OwnerUserId.Trim(),
            request.ApproverUserId.Trim(),
            request.ApprovalReceiptId,
            request.ApprovedUtc,
            request.ExpiresUtc,
            request.PolicyRevision.Trim(),
            request.PolicyLimitReference.Trim(),
            request.BusinessJustification.Trim(),
            request.OriginalSeverity,
            request.OriginalExposure.Trim(),
            request.AssetCriticality.Trim(),
            request.AcceptedEvidenceReference.Trim(),
            request.AcceptedEvidenceSha256.Trim(),
            request.CompensatingControlId.Trim(),
            request.ResourceId);

        await conditionalApprovalWriter.AppendBasisAsync(basis, cancellationToken);

        await recordedPublisher.PublishRecordedAsync(scope, riskExceptionId, record.FindingId, cancellationToken);

        // FND-136 durable basis append uses a separate SQL writer; audit follows with bounded retry (not same-TX).
        // Build a fresh AuditEvent on each attempt so a retried delegate does not reuse a mutated instance.
        await DurableAuditLogRetry.LogOrThrowAsync(
            ct => auditService.LogAsync(
                CreateRecordedAuditEvent(scope, riskExceptionId, record, actor, revision),
                ct),
            logger,
            $"{nameof(RiskExceptionConditionalApprovalRecordingService)}.{nameof(RecordAsync)}",
            cancellationToken,
            auditEventTypeForMetrics: AuditEventTypes.RiskExceptionConditionalApprovalRecorded);

        logger.LogInformation(
            "Recorded conditional approval basis revision {Revision} for risk exception {RiskExceptionId} finding {FindingId}",
            revision,
            riskExceptionId,
            record.FindingId);

        ConditionalApprovalHistoryRead recorded = await conditionalApprovalReader.ReadLatestAsync(
            scope,
            riskExceptionId,
            record.FindingId,
            cancellationToken);

        return RiskExceptionConditionalApprovalHistoryMapper.ToView(recorded);
    }

    private static AuditEvent CreateRecordedAuditEvent(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        RiskExceptionRecord record,
        string actor,
        int revision) =>
        new()
        {
            EventType = AuditEventTypes.RiskExceptionConditionalApprovalRecorded,
            ActorUserId = actor,
            ActorUserName = actor,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            RunId = record.RunId,
            DataJson = JsonSerializer.Serialize(
                new { riskExceptionId, record.FindingId, revision },
                AuditJsonSerializationOptions.Instance),
        };

    private static (int Revision, int? PreviousRevision) ResolveNextRevision(ConditionalApprovalHistoryRead latest) =>
        latest.Status switch
        {
            ConditionalApprovalHistoryStatus.LegacyWithoutConditionalBasis => (1, null),
            ConditionalApprovalHistoryStatus.Recorded when latest.Basis is { } existing =>
                (existing.Revision + 1, existing.Revision),
            ConditionalApprovalHistoryStatus.Unverified =>
                throw new ConflictException(
                    "Latest conditional approval revision is unreadable; repair storage before appending a new revision."),
            _ => throw new ConflictException("Conditional approval history cannot be extended in the current state."),
        };
}