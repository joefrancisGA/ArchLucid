using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Application.Governance;

public sealed class ConditionalRiskAcceptanceRevalidationIndexMaintainer(
    IRiskExceptionConditionalApprovalReader conditionalApprovalReader,
    IConditionalRiskAcceptanceRevalidationIndexStore indexStore)
    : IConditionalRiskAcceptanceRevalidationIndexMaintainer
{
    public async Task RefreshRecordedBasisAsync(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        string findingId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (riskExceptionId == Guid.Empty || string.IsNullOrWhiteSpace(findingId))
            return;

        ConditionalApprovalHistoryRead read = await conditionalApprovalReader.ReadLatestAsync(
            scope,
            riskExceptionId,
            findingId.Trim(),
            cancellationToken);

        await ConditionalRiskAcceptanceRevalidationIndexProjector.ApplyRecordedBasisAsync(
            indexStore,
            scope,
            read,
            cancellationToken);
    }

    public async Task RemoveRiskExceptionAsync(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (riskExceptionId == Guid.Empty)
            return;

        IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow> existing =
            await indexStore.ListBindingsAsync(scope, cancellationToken);

        List<ConditionalRiskAcceptanceRevalidationBindingRow> next = existing
            .Where(row => row.RiskExceptionId != riskExceptionId)
            .ToList();

        if (next.Count == existing.Count)
            return;

        await indexStore.ReplaceProjectScopeAsync(scope, next, cancellationToken);
    }
}