using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Persistence.ApplicationPorts.Data.Repositories;

namespace ArchLucid.Core.Persistence.ApplicationPorts.Data.Repositories;

/// <summary>No-op writer used when no trusted SQL principal is configured (in-memory and default SQL hosts).</summary>
public sealed class UnavailableRiskExceptionConditionalApprovalWriter : IRiskExceptionConditionalApprovalWriter
{
    public static UnavailableRiskExceptionConditionalApprovalWriter Instance { get; } = new();

    public Task AppendBasisAsync(RiskExceptionConditionalApprovalBasis basis, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(basis);
        cancellationToken.ThrowIfCancellationRequested();
        throw new ConditionalApprovalWriterUnavailableException(
            "Conditional approval history append is not configured. Provision ConnectionStrings:ArchLucidConditionalApprovalWriter "
            + "with a principal granted INSERT on dbo.RiskExceptionConditionalApprovals.");
    }
}