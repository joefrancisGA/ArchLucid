using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.InfraEvidence.EvidenceContradictions;

public interface IEvidenceContradictionEngineeringCaseLinkQuery
{
    Task<EvidenceContradictionEngineeringCaseLinkResponse?> TryGetAsync(
        ScopeContext scope,
        bool reviewerMayReadEngineeringCases,
        RunDetailDto runDetail,
        string findingId,
        CancellationToken cancellationToken);
}