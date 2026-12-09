using ArchLucid.Contracts.Governance;

namespace ArchLucid.Core.Persistence.ApplicationPorts.Data.Repositories;

/// <summary>
/// Trusted append to <c>dbo.RiskExceptionConditionalApprovals</c>. Not implemented on the
/// <see cref="IRiskExceptionConditionalApprovalReader"/> connection when <c>ArchLucidApp</c> INSERT is denied.
/// </summary>
public interface IRiskExceptionConditionalApprovalWriter
{
    Task AppendBasisAsync(RiskExceptionConditionalApprovalBasis basis, CancellationToken cancellationToken = default);
}