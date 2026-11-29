using ArchLucid.Core.Scoping;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;
using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalLineage;

namespace ArchLucid.Core.Persistence.ApplicationPorts.HistoricalImpact;

/// <summary>Tenant-catalog derived index. Only verified projections may be published by trusted producers.</summary>
public interface IHistoricalImpactStore
{
    Task<WriteResult> AppendAsync(ProjectScopeKey scope, Source source, CancellationToken cancellationToken);

    /// <summary>Page retained source inventory, including sources with no verified projection.</summary>
    Task<Page> ReadAsync(ProjectScopeKey scope, Product product, Defect? candidate,
        Guid? afterSourceId, int take, CancellationToken cancellationToken);
}
