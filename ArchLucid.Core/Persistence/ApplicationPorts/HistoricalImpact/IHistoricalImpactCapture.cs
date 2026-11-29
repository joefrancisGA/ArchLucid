using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;

namespace ArchLucid.Core.Persistence.ApplicationPorts.HistoricalImpact;

/// <summary>Best-effort indexing of an already published source in the current authorized scope.</summary>
public interface IHistoricalImpactCapture
{
    Task CapturePublishedAsync(Product product, Guid sourceId, CancellationToken cancellationToken);
}
