using ArchLucid.Application.Governance;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Host.Composition.Composition;

internal sealed class AuthorityOmissionBootProofRiskExceptionConditionalApprovalRecordedListener
    : IRiskExceptionConditionalApprovalRecordedListener
{
    public Task NotifyRecordedAsync(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        string findingId,
        CancellationToken cancellationToken = default)
    {
        _ = scope;
        _ = riskExceptionId;
        _ = findingId;
        _ = cancellationToken;

        return Task.CompletedTask;
    }
}