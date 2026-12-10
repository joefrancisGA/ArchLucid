using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.Governance.ConditionalRiskAcceptance;
using ArchLucid.Core.Persistence.ApplicationPorts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Governance;

/// <summary>Persists FND-138 lifecycle and FND-139 episodes after FND-137 selection.</summary>
public sealed class ConditionalRiskAcceptancePostSelectionLifecycleService(
    IConditionalRiskAcceptanceRevalidationIndexStore indexStore,
    IRiskExceptionConditionalApprovalReader conditionalApprovalReader,
    IConditionalRiskAcceptanceObservedEvidenceProducer observedEvidenceProducer,
    ConditionalRiskAcceptanceRevalidationInventoryContext inventoryContext,
    IConditionalRiskAcceptanceLifecycleStore lifecycleStore,
    TimeProvider timeProvider)
{
    public async Task<ConditionalRiskAcceptanceReconsiderationPreview.Preview> EvaluatePersistAndPreviewAsync(
        ProjectScopeKey scope,
        IReadOnlyList<Guid> selectedRiskExceptionIds,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(selectedRiskExceptionIds);
        ArgumentNullException.ThrowIfNull(logger);

        if (selectedRiskExceptionIds.Count == 0)
            return new ConditionalRiskAcceptanceReconsiderationPreview.Preview([], [], new HashSet<string>(StringComparer.Ordinal));

        DateTimeOffset evaluatedAt = timeProvider.GetUtcNow();
        int atTick = ConditionalRiskAcceptanceRevalidationBindingMapper.ToUtcTick(evaluatedAt);
        IReadOnlyList<string> worldScope = ConditionalRiskAcceptanceApprovalBasisToValidityMapper.ScopeTokens(scope);
        HashSet<Guid> selected = new(selectedRiskExceptionIds);

        IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow> rows =
            await indexStore.ListBindingsAsync(scope, cancellationToken);

        IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode> openEpisodes =
            await lifecycleStore.ListOpenEpisodesAsync(scope, cancellationToken);

        HashSet<string> previouslyOpen = openEpisodes
            .Select(episode => episode.RiskExceptionId.ToString("D"))
            .ToHashSet(StringComparer.Ordinal);

        List<ConditionalRiskAcceptanceReconsiderationPreview.Step> steps = new();

        foreach (ConditionalRiskAcceptanceRevalidationBindingRow row in rows)
        {
            if (!selected.Contains(row.RiskExceptionId))
                continue;

            ConditionalRiskAcceptanceConditionValidity.Outcome outcome = await EvaluateOutcomeAsync(
                scope,
                worldScope,
                row,
                atTick,
                cancellationToken);

            steps.Add(new ConditionalRiskAcceptanceReconsiderationPreview.Step(
                row.RiskExceptionId.ToString("D"),
                outcome));

            ConditionalRiskAcceptanceLifecycleWireOutcome lifecycleOutcome =
                ConditionalRiskAcceptanceLifecycleOutcomeMapper.ToLifecycleOutcome(outcome);

            await lifecycleStore.UpsertSnapshotAsync(
                scope,
                new ConditionalRiskAcceptanceLifecycleSnapshot
                {
                    RiskExceptionId = row.RiskExceptionId,
                    FindingId = row.FindingId,
                    Outcome = lifecycleOutcome,
                    FindingSuppressed = lifecycleOutcome == ConditionalRiskAcceptanceLifecycleWireOutcome.Covered,
                    EvaluatedAtUtc = evaluatedAt,
                    ApprovalRevision = await ReadApprovalRevisionAsync(scope, row, cancellationToken),
                },
                cancellationToken);
        }

        if (steps.Count == 0)
        {
            foreach (Guid riskExceptionId in selectedRiskExceptionIds)
            {
                steps.Add(new ConditionalRiskAcceptanceReconsiderationPreview.Step(
                    riskExceptionId.ToString("D"),
                    ConditionalRiskAcceptanceConditionValidity.Outcome.LegacyUnverified));
            }
        }

        ConditionalRiskAcceptanceReconsiderationPreview.Preview preview =
            ConditionalRiskAcceptanceReconsiderationPreview.Project(steps, previouslyOpen);

        await PersistEpisodesAsync(scope, rows, openEpisodes, previouslyOpen, preview, evaluatedAt, cancellationToken);

        logger.LogInformation(
            "FND-137→138/139 handoff: selected={SelectedCount}, openReviews={OpenReviewCount}, noticeIntents={NoticeIntentCount}, atTick={AtTick}",
            selectedRiskExceptionIds.Count,
            preview.OpenReviews.Count,
            preview.NoticeIntents.Count,
            atTick);

        return preview;
    }

    private async Task PersistEpisodesAsync(
        ProjectScopeKey scope,
        IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow> bindings,
        IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode> openEpisodes,
        IReadOnlySet<string> previouslyOpen,
        ConditionalRiskAcceptanceReconsiderationPreview.Preview preview,
        DateTimeOffset evaluatedAt,
        CancellationToken cancellationToken)
    {
        HashSet<string> openAcceptanceIds = preview.OpenReviewSet.ToHashSet(StringComparer.Ordinal);
        HashSet<string> noticeIntents = preview.NoticeIntents.ToHashSet(StringComparer.Ordinal);

        List<Guid> closeIds = openEpisodes
            .Where(episode => !openAcceptanceIds.Contains(episode.RiskExceptionId.ToString("D")))
            .Select(episode => episode.EpisodeId)
            .ToList();

        Dictionary<string, ConditionalRiskAcceptanceReconsiderationEpisode> openByAcceptance =
            openEpisodes.ToDictionary(
                episode => episode.RiskExceptionId.ToString("D"),
                episode => episode,
                StringComparer.Ordinal);

        List<ConditionalRiskAcceptanceReconsiderationEpisode> nextOpen = new();

        foreach (string acceptanceId in openAcceptanceIds.OrderBy(id => id, StringComparer.Ordinal))
        {
            if (!Guid.TryParse(acceptanceId, out Guid riskExceptionId))
                continue;

            ConditionalRiskAcceptanceNoticeObligationState obligation = noticeIntents.Contains(acceptanceId)
                ? ConditionalRiskAcceptanceNoticeObligationState.IntentRecorded
                : ConditionalRiskAcceptanceNoticeObligationState.None;

            if (openByAcceptance.TryGetValue(acceptanceId, out ConditionalRiskAcceptanceReconsiderationEpisode? existing))
            {
                DateTimeOffset? escalated = existing.EscalatedAtUtc;

                if (escalated is null && previouslyOpen.Contains(acceptanceId))
                    escalated = evaluatedAt;

                ConditionalRiskAcceptanceNoticeObligationState mergedObligation =
                    existing.NoticeObligation == ConditionalRiskAcceptanceNoticeObligationState.IntentRecorded
                    || obligation == ConditionalRiskAcceptanceNoticeObligationState.IntentRecorded
                        ? ConditionalRiskAcceptanceNoticeObligationState.IntentRecorded
                        : existing.NoticeObligation;

                nextOpen.Add(new ConditionalRiskAcceptanceReconsiderationEpisode
                {
                    EpisodeId = existing.EpisodeId,
                    RiskExceptionId = existing.RiskExceptionId,
                    FindingId = existing.FindingId,
                    OpenedAtUtc = existing.OpenedAtUtc,
                    ClosedAtUtc = null,
                    EscalatedAtUtc = escalated,
                    NoticeObligation = mergedObligation,
                });

                continue;
            }

            string findingId = bindings.FirstOrDefault(row => row.RiskExceptionId == riskExceptionId)?.FindingId
                ?? string.Empty;

            nextOpen.Add(new ConditionalRiskAcceptanceReconsiderationEpisode
            {
                EpisodeId = Guid.NewGuid(),
                RiskExceptionId = riskExceptionId,
                FindingId = findingId,
                OpenedAtUtc = evaluatedAt,
                ClosedAtUtc = null,
                EscalatedAtUtc = null,
                NoticeObligation = obligation,
            });
        }

        await lifecycleStore.ReplaceOpenEpisodesAsync(scope, nextOpen, closeIds, evaluatedAt, cancellationToken);
    }

    private async Task<int?> ReadApprovalRevisionAsync(
        ProjectScopeKey scope,
        ConditionalRiskAcceptanceRevalidationBindingRow row,
        CancellationToken cancellationToken)
    {
        ConditionalApprovalHistoryRead read = await conditionalApprovalReader.ReadLatestAsync(
            scope,
            row.RiskExceptionId,
            row.FindingId,
            cancellationToken);

        return read.Basis?.Revision;
    }

    private async Task<ConditionalRiskAcceptanceConditionValidity.Outcome> EvaluateOutcomeAsync(
        ProjectScopeKey scope,
        IReadOnlyList<string> worldScope,
        ConditionalRiskAcceptanceRevalidationBindingRow row,
        int atTick,
        CancellationToken cancellationToken)
    {
        if (inventoryContext.ConfirmedResourceReplacements.Contains(row.ResourceId.ToString("D")))
            return ConditionalRiskAcceptanceConditionValidity.Outcome.ReviewRequired;

        ConditionalApprovalHistoryRead read = await conditionalApprovalReader.ReadLatestAsync(
            scope,
            row.RiskExceptionId,
            row.FindingId,
            cancellationToken);

        if (read.Status != ConditionalApprovalHistoryStatus.Recorded || read.Basis is not { } basis)
            return ConditionalRiskAcceptanceConditionValidity.Outcome.LegacyUnverified;

        ConditionalRiskAcceptanceConditionValidity.Approval? approval =
            ConditionalRiskAcceptanceApprovalBasisToValidityMapper.TryMapApproval(scope, basis);

        if (approval is null)
            return ConditionalRiskAcceptanceConditionValidity.Outcome.OutOfScope;

        HashSet<string> authorizedApprovers = new(StringComparer.Ordinal) { basis.ApproverUserId.Trim() };

        ConditionalRiskAcceptanceObservedEvidenceDto? evidenceDto =
            await observedEvidenceProducer.TryAssembleAsync(
                scope,
                inventoryContext.InventoryGraph,
                basis,
                cancellationToken);

        ConditionalRiskAcceptanceConditionValidity.ObservedEvidence? evidence = evidenceDto is null
            ? null
            : new ConditionalRiskAcceptanceConditionValidity.ObservedEvidence(
                evidenceDto.Surface,
                evidenceDto.Risk,
                evidenceDto.ControlObservations,
                evidenceDto.ControlValidUntilTick);

        return ConditionalRiskAcceptanceConditionValidity.Evaluate(
            worldScope,
            authorizedApprovers,
            approval,
            evidence,
            atTick);
    }
}