using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Governance;

/// <summary>FND-137 → FND-138/139 read-only evaluation after selection (no observed-evidence producer yet).</summary>
public sealed class ConditionalRiskAcceptanceRevalidationPostSelectionEvaluator(
    IConditionalRiskAcceptanceRevalidationIndexStore indexStore,
    IRiskExceptionConditionalApprovalReader conditionalApprovalReader,
    IConditionalRiskAcceptanceObservedEvidenceProducer observedEvidenceProducer,
    ConditionalRiskAcceptanceRevalidationInventoryContext inventoryContext,
    TimeProvider timeProvider)
{
    public async Task EvaluateAndLogPreviewAsync(
        ProjectScopeKey scope,
        IReadOnlyList<Guid> selectedRiskExceptionIds,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(selectedRiskExceptionIds);
        ArgumentNullException.ThrowIfNull(logger);

        if (selectedRiskExceptionIds.Count == 0)
            return;

        int atTick = ConditionalRiskAcceptanceRevalidationBindingMapper.ToUtcTick(timeProvider.GetUtcNow());
        IReadOnlyList<string> worldScope = ConditionalRiskAcceptanceApprovalBasisToValidityMapper.ScopeTokens(scope);
        HashSet<Guid> selected = new(selectedRiskExceptionIds);

        IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow> rows =
            await indexStore.ListBindingsAsync(scope, cancellationToken);

        List<ConditionalRiskAcceptanceReconsiderationPreview.Step> steps = new();

        foreach (ConditionalRiskAcceptanceRevalidationBindingRow row in rows)
        {
            if (!selected.Contains(row.RiskExceptionId))
                continue;

            ConditionalApprovalHistoryRead read = await conditionalApprovalReader.ReadLatestAsync(
                scope,
                row.RiskExceptionId,
                row.FindingId,
                cancellationToken);

            ConditionalRiskAcceptanceConditionValidity.Outcome outcome = await ResolveOutcomeAsync(
                scope,
                worldScope,
                read,
                inventoryContext.InventoryGraph,
                atTick,
                cancellationToken);

            steps.Add(new ConditionalRiskAcceptanceReconsiderationPreview.Step(
                row.RiskExceptionId.ToString("D"),
                outcome));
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
            ConditionalRiskAcceptanceReconsiderationPreview.Project(
                steps,
                previouslyOpenReviews: new HashSet<string>(StringComparer.Ordinal));

        logger.LogInformation(
            "FND-137→138/139 handoff: selected={SelectedCount}, openReviews={OpenReviewCount}, noticeIntents={NoticeIntentCount}, atTick={AtTick}",
            selectedRiskExceptionIds.Count,
            preview.OpenReviews.Count,
            preview.NoticeIntents.Count,
            atTick);
    }

    private async Task<ConditionalRiskAcceptanceConditionValidity.Outcome> ResolveOutcomeAsync(
        ProjectScopeKey scope,
        IReadOnlyList<string> worldScope,
        ConditionalApprovalHistoryRead read,
        OperationalDependencyGraph? inventoryGraph,
        int atTick,
        CancellationToken cancellationToken)
    {
        if (read.Status != ConditionalApprovalHistoryStatus.Recorded || read.Basis is not { } basis)
            return ConditionalRiskAcceptanceConditionValidity.Outcome.LegacyUnverified;

        ConditionalRiskAcceptanceConditionValidity.Approval? approval =
            ConditionalRiskAcceptanceApprovalBasisToValidityMapper.TryMapApproval(scope, basis);

        if (approval is null)
            return ConditionalRiskAcceptanceConditionValidity.Outcome.OutOfScope;

        HashSet<string> authorizedApprovers = new(StringComparer.Ordinal) { basis.ApproverUserId.Trim() };

        ConditionalRiskAcceptanceObservedEvidenceDto? evidenceDto =
            await observedEvidenceProducer.TryAssembleAsync(scope, inventoryGraph, basis, cancellationToken);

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