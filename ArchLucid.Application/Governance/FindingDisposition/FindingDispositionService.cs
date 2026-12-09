using ArchLucid.Application.Governance.FindingReview;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.UserPreferences;
using ArchLucid.Persistence.Data.Repositories;

using Disposition = ArchLucid.Contracts.Findings.FindingDisposition;

namespace ArchLucid.Application.Governance.FindingDisposition;

public sealed class FindingDispositionService(
    IFindingDispositionConcurrencyRepository concurrencyRepository,
    IFindingReviewTrailRepository trailRepository,
    IFindingReviewTrailAppendService trailAppendService,
    IUserWorkspaceModeReader userWorkspaceModeReader,
    ConditionalRiskAcceptanceFindingDispositionSuppressionResolver? conditionalSuppressionResolver = null,
    IConditionalRiskAcceptanceRevalidationFindingListener? conditionalRiskAcceptanceRevalidation = null) : IFindingDispositionService
{
    private readonly IFindingDispositionConcurrencyRepository _concurrencyRepository =
        concurrencyRepository ?? throw new ArgumentNullException(nameof(concurrencyRepository));

    private readonly IFindingReviewTrailRepository _trailRepository =
        trailRepository ?? throw new ArgumentNullException(nameof(trailRepository));

    private readonly IFindingReviewTrailAppendService _trailAppendService =
        trailAppendService ?? throw new ArgumentNullException(nameof(trailAppendService));

    private readonly IUserWorkspaceModeReader _userWorkspaceModeReader =
        userWorkspaceModeReader ?? throw new ArgumentNullException(nameof(userWorkspaceModeReader));

    private readonly IConditionalRiskAcceptanceRevalidationFindingListener? _conditionalRiskAcceptanceRevalidation =
        conditionalRiskAcceptanceRevalidation;

    private readonly ConditionalRiskAcceptanceFindingDispositionSuppressionResolver? _conditionalSuppressionResolver =
        conditionalSuppressionResolver;

    public async Task<FindingDispositionEventDto> RecordAsync(
        RecordFindingDispositionRequest request,
        ScopeContext scope,
        string reviewerUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(scope);

        if (string.IsNullOrWhiteSpace(reviewerUserId))
            throw new ArgumentException("Reviewer user id is required.", nameof(reviewerUserId));

        FindingDispositionValidation.Validate(request);
        bool isWorkingDesk = await _userWorkspaceModeReader.IsWorkingDeskAsync(reviewerUserId, cancellationToken);
        FindingDispositionValidation.ValidateWorkingRemediatedImpactPreviewAttestation(request, isWorkingDesk);
        await EnsureDispositionAllowedForConditionalSuppressionAsync(request, scope, cancellationToken)
            .ConfigureAwait(false);

        FindingReviewEventRecord record = BuildReviewEventRecord(request, scope, reviewerUserId, isWorkingDesk);

        byte[]? expectedRowVersion = TryDecodeRowVersion(request.ExpectedCurrentDispositionRowVersionBase64);

        FindingDispositionRecordResult recordResult = await _concurrencyRepository.RecordAsync(
            record,
            expectedRowVersion,
            cancellationToken);

        if (recordResult.Status == FindingDispositionRecordStatus.Conflict)
        {
            FindingDispositionConflictDetail conflict = recordResult.Conflict
                ?? throw new InvalidOperationException("Disposition conflict result missing detail.");

            throw new FindingDispositionConflictException(record.FindingId, conflict);
        }

        await _trailAppendService.LogAuditAsync(record, cancellationToken);

        FindingDispositionEventDto dto = ToDto(record, recordResult.NewCurrentRowVersion);
        await NotifyFindingRevalidationAsync(scope, [record.FindingId], cancellationToken);

        return dto;
    }

    public async Task<IReadOnlyList<FindingDispositionEventDto>> RecordBulkAsync(
        IReadOnlyList<RecordFindingDispositionRequest> requests,
        ScopeContext scope,
        string reviewerUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requests);
        ArgumentNullException.ThrowIfNull(scope);

        if (requests.Count == 0)
            throw new ArgumentException("At least one disposition request is required.", nameof(requests));

        if (string.IsNullOrWhiteSpace(reviewerUserId))
            throw new ArgumentException("Reviewer user id is required.", nameof(reviewerUserId));

        List<FindingReviewEventRecord> records = new(requests.Count);
        List<byte[]?> expectedRowVersions = new(requests.Count);

        bool isWorkingDesk = await _userWorkspaceModeReader.IsWorkingDeskAsync(reviewerUserId, cancellationToken);
        HashSet<string> seenFindingIds = new(StringComparer.OrdinalIgnoreCase);

        foreach (RecordFindingDispositionRequest request in requests)
        {
            ArgumentNullException.ThrowIfNull(request);
            FindingDispositionValidation.Validate(request);
            FindingDispositionValidation.ValidateWorkingRemediatedImpactPreviewAttestation(request, isWorkingDesk);
            await EnsureDispositionAllowedForConditionalSuppressionAsync(request, scope, cancellationToken)
                .ConfigureAwait(false);

            string normalizedFindingId = request.FindingId.Trim();

            if (!seenFindingIds.Add(normalizedFindingId))
            {
                throw new ArgumentException(
                    $"Duplicate finding id '{normalizedFindingId}' in bulk disposition request.",
                    nameof(requests));
            }

            records.Add(BuildReviewEventRecord(request, scope, reviewerUserId, isWorkingDesk));
            expectedRowVersions.Add(TryDecodeRowVersion(request.ExpectedCurrentDispositionRowVersionBase64));
        }

        FindingDispositionBulkRecordResult bulkResult =
            await _concurrencyRepository.RecordBulkAsync(records, expectedRowVersions, cancellationToken).ConfigureAwait(false);

        if (bulkResult.Status == FindingDispositionRecordStatus.Conflict)
        {
            FindingDispositionConflictDetail conflict = bulkResult.Conflict
                ?? throw new InvalidOperationException("Disposition bulk conflict result missing detail.");

            string findingId = conflict.FindingId;

            throw new FindingDispositionConflictException(findingId, conflict);
        }

        IReadOnlyList<byte[]>? rowVersions = bulkResult.NewCurrentRowVersions
            ?? throw new InvalidOperationException("Disposition bulk record result missing row versions.");

        if (rowVersions.Count != records.Count)
            throw new InvalidOperationException("Disposition bulk record row-version count mismatch.");

        List<FindingDispositionEventDto> result = new(records.Count);

        for (int index = 0; index < records.Count; index++)
        {
            FindingReviewEventRecord record = records[index];
            await _trailAppendService.LogAuditAsync(record, cancellationToken).ConfigureAwait(false);
            result.Add(ToDto(record, rowVersions[index]));
        }

        await NotifyFindingRevalidationAsync(
            scope,
            records.Select(static record => record.FindingId).ToArray(),
            cancellationToken);

        return result;
    }

    private Task NotifyFindingRevalidationAsync(
        ScopeContext scope,
        IReadOnlyList<string> touchedFindingIds,
        CancellationToken cancellationToken)
    {
        if (_conditionalRiskAcceptanceRevalidation is null || touchedFindingIds.Count == 0)
            return Task.CompletedTask;

        return _conditionalRiskAcceptanceRevalidation.NotifyFindingTouchesAsync(scope, touchedFindingIds, cancellationToken);
    }

    private static FindingReviewEventRecord BuildReviewEventRecord(
        RecordFindingDispositionRequest request,
        ScopeContext scope,
        string reviewerUserId,
        bool isWorkingDesk)
    {
        return new FindingReviewEventRecord
        {
            EventId = Guid.NewGuid(),
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            FindingId = request.FindingId.Trim(),
            ReviewerUserId = reviewerUserId.Trim(),
            Action = FindingReviewAction.RecordDisposition,
            Notes = BuildDispositionNotes(request, isWorkingDesk),
            OccurredAtUtc = TimeProvider.System.UtcNowDateTime(),
            RunId = request.RunId,
            Disposition = request.Disposition,
            RevisitDueUtc = request.Disposition == Disposition.Deferred ? request.RevisitDueUtc : null,
            EvidenceRequestText = request.Disposition == Disposition.NeedsEvidence
                && !string.IsNullOrWhiteSpace(request.EvidenceRequestText)
                ? request.EvidenceRequestText.Trim()
                : null,
            ArchitectRestatement = string.IsNullOrWhiteSpace(request.ArchitectRestatement)
                ? null
                : request.ArchitectRestatement.Trim(),
        };
    }

    private static FindingDispositionEventDto ToDto(FindingReviewEventRecord record, byte[]? newCurrentRowVersion)
    {
        FindingDispositionEventDto dto = ToDto(record);

        if (newCurrentRowVersion is null || newCurrentRowVersion.Length == 0)
            return dto;

        return new FindingDispositionEventDto
        {
            EventId = dto.EventId,
            FindingId = dto.FindingId,
            Disposition = dto.Disposition,
            ReviewerUserId = dto.ReviewerUserId,
            Rationale = dto.Rationale,
            RevisitDueUtc = dto.RevisitDueUtc,
            EvidenceRequestText = dto.EvidenceRequestText,
            ArchitectRestatement = dto.ArchitectRestatement,
            OccurredAtUtc = dto.OccurredAtUtc,
            RunId = dto.RunId,
            CurrentDispositionRowVersionBase64 = Convert.ToBase64String(newCurrentRowVersion),
        };
    }

    private static byte[]? TryDecodeRowVersion(string? rowVersionBase64)
    {
        if (string.IsNullOrWhiteSpace(rowVersionBase64))
            return null;

        try
        {
            return Convert.FromBase64String(rowVersionBase64.Trim());
        }
        catch (FormatException)
        {
            throw new ArgumentException("Expected current disposition row version is not valid base64.", nameof(rowVersionBase64));
        }
    }

    public async Task<IReadOnlyList<FindingDispositionEventDto>> ListHistoryAsync(
        ScopeContext scope,
        string findingId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (scope.TenantId == Guid.Empty)
            throw new ArgumentException("Tenant id is required.", nameof(scope));

        if (string.IsNullOrWhiteSpace(findingId))
            throw new ArgumentException("Finding id is required.", nameof(findingId));

        string normalizedFindingId = findingId.Trim();
        IReadOnlyList<FindingReviewEventRecord> events =
            await _trailRepository.ListForFindingIdsSinceUtcAsync(
                scope.TenantId,
                [normalizedFindingId],
                DateTimeOffset.MinValue,
                cancellationToken);

        List<FindingDispositionEventDto> result = [];

        foreach (FindingReviewEventRecord reviewEvent in events)
        {
            if (reviewEvent.WorkspaceId != scope.WorkspaceId || reviewEvent.ProjectId != scope.ProjectId)
                continue;

            if (reviewEvent.Disposition is null)
                continue;

            result.Add(ToDto(reviewEvent));
        }

        return result;
    }

    private static string? BuildDispositionNotes(RecordFindingDispositionRequest request, bool isWorkingDesk)
    {
        string? rationale = string.IsNullOrWhiteSpace(request.Rationale) ? null : request.Rationale.Trim();
        string? previewAttestationNote = BuildImpactPreviewAttestationNote(request, isWorkingDesk);

        if (request.Disposition != Disposition.Accepted)
        {
            return JoinDispositionNotes(rationale, previewAttestationNote);
        }

        string? tradeOff = string.IsNullOrWhiteSpace(request.TradeOffAcknowledgment)
            ? null
            : request.TradeOffAcknowledgment.Trim();

        if (tradeOff is null)
            return rationale;

        if (rationale is null)
        {
            return JoinDispositionNotes($"Trade-off accepted: {tradeOff}", previewAttestationNote);
        }

        return JoinDispositionNotes($"{rationale}\n\nTrade-off accepted: {tradeOff}", previewAttestationNote);
    }

    private static string? BuildImpactPreviewAttestationNote(RecordFindingDispositionRequest request, bool isWorkingDesk)
    {
        if (!isWorkingDesk || request.Disposition != Disposition.Remediated)
        {
            return null;
        }

        if (request.ImpactPreviewCompleted == true)
        {
            return "Impact preview completed before remediated disposition.";
        }

        if (!string.IsNullOrWhiteSpace(request.PreviewOverrideReason))
        {
            return $"Impact preview override: {request.PreviewOverrideReason.Trim()}";
        }

        return null;
    }

    private static string? JoinDispositionNotes(string? primary, string? secondary)
    {
        if (string.IsNullOrWhiteSpace(primary))
        {
            return secondary;
        }

        if (string.IsNullOrWhiteSpace(secondary))
        {
            return primary;
        }

        return $"{primary}\n\n{secondary}";
    }

    internal static FindingDispositionEventDto ToDto(FindingReviewEventRecord record)
    {
        return new FindingDispositionEventDto
        {
            EventId = record.EventId,
            FindingId = record.FindingId,
            Disposition = record.Disposition ?? throw new InvalidOperationException("Disposition is required on disposition events."),
            ReviewerUserId = record.ReviewerUserId,
            Rationale = record.Notes,
            RevisitDueUtc = record.RevisitDueUtc,
            EvidenceRequestText = record.EvidenceRequestText,
            ArchitectRestatement = record.ArchitectRestatement,
            OccurredAtUtc = record.OccurredAtUtc,
            RunId = record.RunId,
        };
    }

    private async Task EnsureDispositionAllowedForConditionalSuppressionAsync(
        RecordFindingDispositionRequest request,
        ScopeContext scope,
        CancellationToken cancellationToken)
    {
        if (_conditionalSuppressionResolver is null)
            return;

        ConditionalRiskAcceptanceFindingSuppressionState state =
            await _conditionalSuppressionResolver.ResolveAsync(
                scope.ToProjectScopeKey(),
                request.FindingId,
                cancellationToken).ConfigureAwait(false);

        ConditionalRiskAcceptanceDispositionSuppressionGuard.EnsureDispositionAllowed(state, request.Disposition);
    }
}
