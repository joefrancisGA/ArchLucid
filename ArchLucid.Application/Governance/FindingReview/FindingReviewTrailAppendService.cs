using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Serialization;

namespace ArchLucid.Application.Governance.FindingReview;

/// <inheritdoc cref = "IFindingReviewTrailAppendService"/>
public sealed class FindingReviewTrailAppendService(
    IFindingReviewTrailRepository trailRepository,
    IAuditService auditService,
    IConditionalRiskAcceptanceRevalidationFindingListener? conditionalRiskAcceptanceRevalidation = null)
    : IFindingReviewTrailAppendService
{
    private readonly IAuditService _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
    private readonly IFindingReviewTrailRepository _trailRepository = trailRepository ?? throw new ArgumentNullException(nameof(trailRepository));

    /// <inheritdoc/>
    public async Task AppendAsync(FindingReviewEventRecord reviewEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reviewEvent);
        await _trailRepository.AppendAsync(reviewEvent, cancellationToken);
        await LogAuditAsync(reviewEvent, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task LogAuditAsync(FindingReviewEventRecord reviewEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reviewEvent);
        string eventType = MapActionToAuditEventType(reviewEvent.Action, reviewEvent.Disposition);

        await _auditService.LogAsync(
            new AuditEvent
            {
                EventType = eventType,
                ActorUserId = reviewEvent.ReviewerUserId,
                ActorUserName = reviewEvent.ReviewerUserId,
                TenantId = reviewEvent.TenantId,
                WorkspaceId = reviewEvent.WorkspaceId,
                ProjectId = reviewEvent.ProjectId,
                RunId = reviewEvent.RunId,
                DataJson = JsonSerializer.Serialize(new
                {
                    reviewEvent.EventId,
                    reviewEvent.FindingId,
                    reviewEvent.Action,
                    reviewEvent.Notes,
                    reviewEvent.OccurredAtUtc
                }, AuditJsonSerializationOptions.Instance)
            }, cancellationToken);

        if (conditionalRiskAcceptanceRevalidation is null
            || reviewEvent.Action == FindingReviewAction.RecordDisposition
            || string.IsNullOrWhiteSpace(reviewEvent.FindingId))
        {
            return;
        }

        ScopeContext scope = new()
        {
            TenantId = reviewEvent.TenantId,
            WorkspaceId = reviewEvent.WorkspaceId,
            ProjectId = reviewEvent.ProjectId,
        };

        await conditionalRiskAcceptanceRevalidation.NotifyFindingTouchesAsync(
            scope,
            [reviewEvent.FindingId.Trim()],
            cancellationToken);
    }

    private static string MapActionToAuditEventType(FindingReviewAction action, ArchLucid.Contracts.Findings.FindingDisposition? disposition)
    {
        if (action == FindingReviewAction.RecordDisposition && disposition == ArchLucid.Contracts.Findings.FindingDisposition.Remediated)
        {
            return AuditEventTypes.FindingRemediated;
        }

        return action switch
        {
            FindingReviewAction.Approve => AuditEventTypes.FindingReviewApproved,
            FindingReviewAction.Reject => AuditEventTypes.FindingReviewRejected,
            FindingReviewAction.Override => AuditEventTypes.FindingReviewOverridden,
            FindingReviewAction.Escalate => AuditEventTypes.FindingReviewOverridden,
            FindingReviewAction.RecordDisposition => AuditEventTypes.FindingReviewDispositionRecorded,
            _ => throw new ArgumentOutOfRangeException(nameof(action), action,
                string.Create(CultureInfo.InvariantCulture,
                    $"Unsupported finding review Action '{action}'. Extend MapActionToAuditEventType when adding new verbs.")),
        };
    }
}
