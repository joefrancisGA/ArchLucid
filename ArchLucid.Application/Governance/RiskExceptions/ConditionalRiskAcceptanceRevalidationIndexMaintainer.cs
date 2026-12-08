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
}