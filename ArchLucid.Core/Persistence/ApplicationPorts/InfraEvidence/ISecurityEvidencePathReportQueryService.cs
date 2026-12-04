using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.InfraEvidence;

public interface ISecurityEvidencePathReportQueryService
{
    Task<SecurityEvidencePathReportResponse?> TryGetReportAsync(
        ScopeContext scope,
        Guid snapshotId,
        CancellationToken cancellationToken = default);

    /// <summary>Call only after the boundary admits the caller under the engineering endpoint's policy.</summary>
    Task<SecurityEvidencePathReportResponse?> TryGetReportForEngineeringReviewerAsync(
        ScopeContext scope, Guid snapshotId, CancellationToken cancellationToken = default);
}
