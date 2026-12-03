using ArchLucid.Application.Common;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Data.Repositories;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Governance.Workflow.Stages;

/// <inheritdoc cref="IGovernanceWorkflowReviewStage" />
public sealed class GovernanceWorkflowReviewStage(
    IGovernanceApprovalRequestRepository approvalRepo,
    IBaselineMutationAuditService baselineMutationAudit,
    GovernanceWorkflowAuditSupport auditSupport,
    GovernanceWorkflowIntegrationEventSupport integrationEvents,
    IArchLucidUnitOfWorkFactory unitOfWorkFactory,
    ILogger<GovernanceWorkflowReviewStage> logger) : IGovernanceWorkflowReviewStage
{
    private readonly IGovernanceApprovalRequestRepository _approvalRepo =
        approvalRepo ?? throw new ArgumentNullException(nameof(approvalRepo));

    private readonly IBaselineMutationAuditService _baselineMutationAudit =
        baselineMutationAudit ?? throw new ArgumentNullException(nameof(baselineMutationAudit));

    private readonly GovernanceWorkflowAuditSupport _auditSupport =
        auditSupport ?? throw new ArgumentNullException(nameof(auditSupport));

    private readonly GovernanceWorkflowIntegrationEventSupport _integrationEvents =
        integrationEvents ?? throw new ArgumentNullException(nameof(integrationEvents));

    private readonly IArchLucidUnitOfWorkFactory _unitOfWorkFactory =
        unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));

    private readonly ILogger<GovernanceWorkflowReviewStage> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public Task<GovernanceApprovalRequest> ApproveAsync(
        string approvalRequestId,
        string reviewedBy,
        string reviewedByActorKey,
        string? reviewComment,
        string? reviewedByMailbox = null,
        CancellationToken cancellationToken = default) =>
        ReviewAsync(
            approvalRequestId,
            reviewedBy,
            reviewedByActorKey,
            reviewComment,
            reviewedByMailbox,
            GovernanceApprovalStatus.Approved,
            AuditEventTypes.GovernanceApprovalApproved,
            AuditEventTypes.Baseline.Governance.ApprovalRequestApproved,
            cancellationToken);

    /// <inheritdoc />
    public Task<GovernanceApprovalRequest> RejectAsync(
        string approvalRequestId,
        string reviewedBy,
        string reviewedByActorKey,
        string? reviewComment,
        string? reviewedByMailbox = null,
        CancellationToken cancellationToken = default) =>
        ReviewAsync(
            approvalRequestId,
            reviewedBy,
            reviewedByActorKey,
            reviewComment,
            reviewedByMailbox,
            GovernanceApprovalStatus.Rejected,
            AuditEventTypes.GovernanceApprovalRejected,
            AuditEventTypes.Baseline.Governance.ApprovalRequestRejected,
            cancellationToken);

    /// <inheritdoc />
    public Task<GovernanceApprovalRequest> RequestChangesAsync(
        string approvalRequestId,
        string reviewedBy,
        string reviewedByActorKey,
        string? reviewComment,
        string? reviewedByMailbox = null,
        CancellationToken cancellationToken = default) =>
        ReviewAsync(
            approvalRequestId,
            reviewedBy,
            reviewedByActorKey,
            reviewComment,
            reviewedByMailbox,
            GovernanceApprovalStatus.ChangesRequested,
            AuditEventTypes.GovernanceApprovalChangesRequested,
            AuditEventTypes.Baseline.Governance.ApprovalRequestChangesRequested,
            cancellationToken);

    private async Task<GovernanceApprovalRequest> ReviewAsync(
        string approvalRequestId,
        string reviewedBy,
        string reviewedByActorKey,
        string? reviewComment,
        string? reviewedByMailbox,
        string newStatus,
        string durableAuditEventType,
        string baselineEventType,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(approvalRequestId);
        ArgumentNullException.ThrowIfNull(reviewedBy);
        ArgumentNullException.ThrowIfNull(reviewedByActorKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(approvalRequestId);
        ArgumentException.ThrowIfNullOrWhiteSpace(reviewedBy);
        ArgumentException.ThrowIfNullOrWhiteSpace(reviewedByActorKey);

        GovernanceApprovalRequest request = await _approvalRepo.GetByIdAsync(approvalRequestId, cancellationToken)
            ?? throw new InvalidOperationException($"Approval request '{approvalRequestId}' was not found.");

        await EnforceSegregationOfDutiesForReviewAsync(
            request,
            approvalRequestId,
            reviewedBy,
            reviewedByActorKey,
            reviewedByMailbox,
            cancellationToken);

        if (request.Status is not (GovernanceApprovalStatus.Draft or GovernanceApprovalStatus.Submitted))
        {
            if (IsIdenticalReviewRetry(request, newStatus, reviewedByActorKey, reviewComment))
                return request;

            throw new GovernanceApprovalReviewConflictException(
                approvalRequestId,
                ResolveConflictVerb(newStatus),
                request.Status);
        }

        DateTime reviewedUtc = TimeProvider.System.UtcNowDateTime();
        AuditEvent durableAuditEvent = _auditSupport.BuildGovernanceReviewAuditEvent(
            request,
            durableAuditEventType,
            reviewedBy,
            reviewedByActorKey,
            reviewComment);
        string durableAuditOperationLabel = ResolveDurableAuditOperationLabel(approvalRequestId, newStatus);

        (GovernanceApprovalRequest reviewedRequest, bool wasIdempotentRetry) = await ExecuteGovernanceReviewDispositionAsync(
            approvalRequestId,
            request,
            newStatus,
            reviewedBy,
            reviewedByActorKey,
            reviewComment,
            reviewedUtc,
            durableAuditEvent,
            durableAuditOperationLabel,
            baselineEventType,
            $"Status={newStatus}",
            cancellationToken);

        if (wasIdempotentRetry)
            return reviewedRequest;

        if (_logger.IsEnabled(LogLevel.Information))
        {
            if (string.Equals(newStatus, GovernanceApprovalStatus.Approved, StringComparison.Ordinal))
            {
                _logger.LogInformation(
                    "Governance approval request approved: ApprovalRequestId={ApprovalRequestId}, ReviewedBy={ReviewedBy}",
                    LogSanitizer.Sanitize(request.ApprovalRequestId),
                    LogSanitizer.Sanitize(reviewedBy));
            }
            else if (string.Equals(newStatus, GovernanceApprovalStatus.ChangesRequested, StringComparison.Ordinal))
            {
                _logger.LogInformation(
                    "Governance approval request changes requested: ApprovalRequestId={ApprovalRequestId}, ReviewedBy={ReviewedBy}",
                    LogSanitizer.Sanitize(request.ApprovalRequestId),
                    LogSanitizer.Sanitize(reviewedBy));
            }
            else if (string.Equals(newStatus, GovernanceApprovalStatus.Rejected, StringComparison.Ordinal))
            {
                _logger.LogInformation(
                    "Governance approval request rejected: ApprovalRequestId={ApprovalRequestId}, ReviewedBy={ReviewedBy}",
                    LogSanitizer.Sanitize(request.ApprovalRequestId),
                    LogSanitizer.Sanitize(reviewedBy));
            }
        }

        if (string.Equals(newStatus, GovernanceApprovalStatus.Approved, StringComparison.Ordinal))
        {
            await _integrationEvents.TryPublishApprovalApprovedAsync(
                request,
                reviewedBy,
                reviewedByActorKey,
                reviewedUtc,
                reviewComment,
                cancellationToken);
        }
        else if (string.Equals(newStatus, GovernanceApprovalStatus.Rejected, StringComparison.Ordinal))
        {
            await _integrationEvents.TryPublishApprovalRejectedAsync(
                request,
                reviewedBy,
                reviewedByActorKey,
                reviewedUtc,
                reviewComment,
                cancellationToken);
        }

        return reviewedRequest;
    }

    private static string ResolveConflictVerb(string newStatus)
    {
        if (string.Equals(newStatus, GovernanceApprovalStatus.Approved, StringComparison.Ordinal))
            return "approve";

        if (string.Equals(newStatus, GovernanceApprovalStatus.ChangesRequested, StringComparison.Ordinal))
            return "request-changes";

        return "reject";
    }

    private static string ResolveDurableAuditOperationLabel(string approvalRequestId, string newStatus)
    {
        string sanitizedId = LogSanitizer.Sanitize(approvalRequestId);

        if (string.Equals(newStatus, GovernanceApprovalStatus.Approved, StringComparison.Ordinal))
            return $"GovernanceApprovalApproved:{sanitizedId}";

        if (string.Equals(newStatus, GovernanceApprovalStatus.ChangesRequested, StringComparison.Ordinal))
            return $"GovernanceApprovalChangesRequested:{sanitizedId}";

        return $"GovernanceApprovalRejected:{sanitizedId}";
    }

    private static bool IsIdenticalReviewRetry(
        GovernanceApprovalRequest existing,
        string targetStatus,
        string reviewedByActorKey,
        string? reviewComment)
    {
        if (!string.Equals(existing.Status, targetStatus, StringComparison.Ordinal))
            return false;

        if (!string.Equals(existing.ReviewedByActorKey, reviewedByActorKey, StringComparison.OrdinalIgnoreCase))
            return false;

        return ReviewCommentsMatch(existing.ReviewComment, reviewComment);
    }

    private static bool ReviewCommentsMatch(string? existingComment, string? requestedComment)
    {
        string? normalizedExisting = string.IsNullOrWhiteSpace(existingComment) ? null : existingComment.Trim();
        string? normalizedRequested = string.IsNullOrWhiteSpace(requestedComment) ? null : requestedComment.Trim();

        return string.Equals(normalizedExisting, normalizedRequested, StringComparison.OrdinalIgnoreCase);
    }

    private async Task EnforceSegregationOfDutiesForReviewAsync(
        GovernanceApprovalRequest request,
        string approvalRequestId,
        string reviewedByDisplay,
        string reviewedByActorKey,
        string? reviewedByMailbox,
        CancellationToken cancellationToken)
    {
        if (!GovernanceSegregationRules.IsSameActorForReview(
                request,
                reviewedByDisplay,
                reviewedByActorKey,
                reviewedByMailbox))
        {
            return;
        }

        await _auditSupport.LogSelfApprovalBlockedAsync(request, approvalRequestId, reviewedByDisplay, reviewedByActorKey, cancellationToken);
        throw new GovernanceSelfApprovalException(approvalRequestId, reviewedByDisplay);
    }

    private async Task<(GovernanceApprovalRequest Request, bool WasIdempotentRetry)> ExecuteGovernanceReviewDispositionAsync(
        string approvalRequestId,
        GovernanceApprovalRequest request,
        string newStatus,
        string reviewedBy,
        string reviewedByActorKey,
        string? reviewComment,
        DateTime reviewedUtc,
        AuditEvent durableAuditEvent,
        string durableAuditOperationLabel,
        string baselineEventType,
        string baselineDetail,
        CancellationToken cancellationToken)
    {
        string reviewVerb = ResolveConflictVerb(newStatus);
        await using IArchLucidUnitOfWork uow = await _unitOfWorkFactory.CreateAsync(cancellationToken);

        if (uow.SupportsExternalTransaction)
        {
            try
            {
                bool transitioned = await _approvalRepo.TryTransitionFromReviewableAsync(
                    approvalRequestId,
                    newStatus,
                    reviewedBy,
                    reviewedByActorKey,
                    reviewComment,
                    reviewedUtc,
                    cancellationToken,
                    uow.Connection,
                    uow.Transaction);

                if (!transitioned)
                {
                    await uow.RollbackAsync(cancellationToken);
                    GovernanceApprovalRequest? idempotentRetry;
                    GovernanceApprovalRequest? competingState;
                    (idempotentRetry, competingState) = await ResolveAfterFailedTransitionAsync(
                        approvalRequestId,
                        newStatus,
                        reviewedByActorKey,
                        reviewComment,
                        cancellationToken);

                    if (idempotentRetry is not null)
                        return (idempotentRetry, true);

                    ThrowGovernanceReviewConflict(approvalRequestId, reviewVerb, competingState);
                }

                await _auditSupport.LogGovernanceDurableWithRetryInUnitOfWorkAsync(
                    durableAuditEvent,
                    durableAuditOperationLabel,
                    uow,
                    cancellationToken);
                await uow.CommitAsync(cancellationToken);
            }
            catch
            {
                await uow.RollbackAsync(cancellationToken);
                throw;
            }
        }
        else
        {
            bool transitioned = await _approvalRepo.TryTransitionFromReviewableAsync(
                approvalRequestId,
                newStatus,
                reviewedBy,
                reviewedByActorKey,
                reviewComment,
                reviewedUtc,
                cancellationToken);

            if (!transitioned)
            {
                GovernanceApprovalRequest? idempotentRetry;
                GovernanceApprovalRequest? competingState;
                (idempotentRetry, competingState) = await ResolveAfterFailedTransitionAsync(
                    approvalRequestId,
                    newStatus,
                    reviewedByActorKey,
                    reviewComment,
                    cancellationToken);

                if (idempotentRetry is not null)
                    return (idempotentRetry, true);

                ThrowGovernanceReviewConflict(approvalRequestId, reviewVerb, competingState);
            }

            await _auditSupport.LogGovernanceDurableWithRetryAsync(durableAuditEvent, durableAuditOperationLabel, cancellationToken);
        }

        request.Status = newStatus;
        request.ReviewedBy = reviewedBy;
        request.ReviewedByActorKey = reviewedByActorKey;
        request.ReviewComment = reviewComment;
        request.ReviewedUtc = reviewedUtc;
        await _baselineMutationAudit.RecordAsync(baselineEventType, reviewedBy, approvalRequestId, baselineDetail, cancellationToken);

        return (request, false);
    }

    private async Task<(GovernanceApprovalRequest? IdempotentRetry, GovernanceApprovalRequest? CompetingState)>
        ResolveAfterFailedTransitionAsync(
        string approvalRequestId,
        string newStatus,
        string reviewedByActorKey,
        string? reviewComment,
        CancellationToken cancellationToken)
    {
        GovernanceApprovalRequest? fresh = await _approvalRepo.GetByIdAsync(approvalRequestId, cancellationToken);

        if (fresh is null)
            return (null, null);

        if (IsIdenticalReviewRetry(fresh, newStatus, reviewedByActorKey, reviewComment))
            return (fresh, fresh);

        return (null, fresh);
    }

    private static void ThrowGovernanceReviewConflict(
        string approvalRequestId,
        string reviewVerb,
        GovernanceApprovalRequest? competingState)
    {
        if (competingState is null)
            throw new InvalidOperationException($"Approval request '{approvalRequestId}' was not found.");

        throw new GovernanceApprovalReviewConflictException(approvalRequestId, reviewVerb, competingState.Status);
    }
}
