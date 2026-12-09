using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Application.Governance;

public static class ConditionalRiskAcceptanceRevalidationIndexProjector
{
    public static async Task ApplyRecordedBasisAsync(
        IConditionalRiskAcceptanceRevalidationIndexStore indexStore,
        ProjectScopeKey scope,
        ConditionalApprovalHistoryRead read,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(indexStore);
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(read);

        IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow> existing =
            await indexStore.ListBindingsAsync(scope, cancellationToken);

        List<ConditionalRiskAcceptanceRevalidationBindingRow> next = existing.ToList();

        if (read.Basis is { } priorBasis)
        {
            next.RemoveAll(row => row.RiskExceptionId == priorBasis.RiskExceptionId);
        }

        ConditionalRiskAcceptanceRevalidationSelector.Binding? binding =
            ConditionalRiskAcceptanceRevalidationBindingMapper.FromRecordedBasis(scope, read);

        if (binding is not null)
            next.Add(ConditionalRiskAcceptanceRevalidationBindingRows.FromSelectorBinding(binding));

        await indexStore.ReplaceProjectScopeAsync(scope, next, cancellationToken);
    }
}