using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

/// <summary>Incremental revalidation index refresh when conditional approval history is recorded.</summary>
public sealed class ConditionalRiskAcceptanceRevalidationApprovalRecordedListener(
    IConditionalRiskAcceptanceRevalidationIndexMaintainer indexMaintainer)
    : IRiskExceptionConditionalApprovalRecordedListener
{
    public Task NotifyRecordedAsync(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        string findingId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        return indexMaintainer.RefreshRecordedBasisAsync(scope, riskExceptionId, findingId, cancellationToken);
    }
}