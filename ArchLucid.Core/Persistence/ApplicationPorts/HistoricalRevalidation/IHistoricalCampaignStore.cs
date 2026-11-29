using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

using static ArchLucid.Core.Analysis.HistoricalRevalidation.HistoricalCampaign;

namespace ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;

/// <summary>Immutable campaign admission and outcome records. Work ownership is managed by the existing recovery lease.</summary>
public interface IHistoricalCampaignStore
{
    Task<Plan?> ReadAsync(ProjectScopeKey scope, Guid campaignId, CancellationToken cancellationToken);
    Task<Admission> AdmitAsync(ProjectScopeKey scope, Plan plan, IArchLucidUnitOfWork transaction, CancellationToken cancellationToken);
    Task<IReadOnlyList<Result>> ReadResultsAsync(ProjectScopeKey scope, Guid campaignId, CancellationToken cancellationToken);
    Task<bool> AppendAsync(ProjectScopeKey scope, Guid campaignId, Result result, IArchLucidUnitOfWork transaction,
        CancellationToken cancellationToken);
}
