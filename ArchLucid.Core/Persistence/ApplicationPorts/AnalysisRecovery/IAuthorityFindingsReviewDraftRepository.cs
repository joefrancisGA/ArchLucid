using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

namespace ArchLucid.Persistence.Orchestration.AnalysisRecovery;

/// <summary>Insert-only unsealed review data. Never a substitute for the authoritative findings repository.</summary>
public interface IAuthorityFindingsReviewDraftRepository
{
    Task InsertAsync(ProjectScopeKey scope, FindingsSnapshot draft, IArchLucidUnitOfWork unitOfWork, CancellationToken ct);

    Task<FindingsSnapshot?> ReadAsync(ProjectScopeKey scope, Guid runId, Guid draftId, CancellationToken ct);
}
