using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Application.Governance;

/// <summary>Rebuilds the scoped in-memory index from active exceptions and recorded approval history.</summary>
public sealed class ConditionalRiskAcceptanceRevalidationIndexSynchronizer(
    IRiskExceptionRepository riskExceptionRepository,
    IRiskExceptionConditionalApprovalReader conditionalApprovalReader,
    ConditionalRiskAcceptanceRevalidationStore store)
{
    public async Task SyncProjectScopeAsync(ProjectScopeKey scope, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        IReadOnlyList<RiskExceptionRecord> active =
            await riskExceptionRepository.ListActiveForTenantAsync(scope.TenantId, scope.ProjectId, cancellationToken);

        List<ConditionalRiskAcceptanceRevalidationSelector.Binding> bindings = new();

        foreach (RiskExceptionRecord record in active)
        {
            if (record.WorkspaceId != scope.WorkspaceId || record.ProjectId != scope.ProjectId)
                continue;

            ConditionalApprovalHistoryRead read = await conditionalApprovalReader.ReadLatestAsync(
                scope,
                record.RiskExceptionId,
                record.FindingId,
                cancellationToken);

            ConditionalRiskAcceptanceRevalidationSelector.Binding? binding =
                ConditionalRiskAcceptanceRevalidationBindingMapper.FromRecordedBasis(scope, read);

            if (binding is not null)
                bindings.Add(binding);
        }

        store.ReplaceScope(scope, bindings);
    }
}