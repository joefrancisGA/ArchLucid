using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Application.Governance;

public static class ConditionalRiskAcceptanceRevalidationIndexProjector
{
    public static void ApplyRecordedBasis(
        ConditionalRiskAcceptanceRevalidationStore store,
        ProjectScopeKey scope,
        ConditionalApprovalHistoryRead read)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(read);

        ConditionalRiskAcceptanceRevalidationSelector.Binding? binding =
            ConditionalRiskAcceptanceRevalidationBindingMapper.FromRecordedBasis(scope, read);

        if (binding is null)
        {
            if (read.Basis is { } basis)
                store.Remove(scope, basis.RiskExceptionId.ToString("D"));

            return;
        }

        store.Upsert(scope, binding);
    }
}