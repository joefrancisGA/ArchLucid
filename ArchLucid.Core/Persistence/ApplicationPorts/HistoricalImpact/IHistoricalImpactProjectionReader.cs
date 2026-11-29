using ArchLucid.Core.Scoping;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;

namespace ArchLucid.Core.Persistence.ApplicationPorts.HistoricalImpact;

/// <summary>Product-owned read of retained, verified evidence for one scoped historical source.</summary>
public interface IHistoricalImpactProjectionReader
{
    Product ProductKind { get; }

    Task<Source?> ReadAsync(ScopeContext scope, Guid sourceId, CancellationToken cancellationToken);
}
