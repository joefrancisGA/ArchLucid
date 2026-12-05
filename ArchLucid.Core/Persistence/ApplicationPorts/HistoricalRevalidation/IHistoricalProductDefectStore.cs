using ArchLucid.Core.Analysis.HistoricalRevalidation;

namespace ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;

public enum HistoricalProductDefectWriteOutcome
{
    Created,
    Updated,
    Confirmed,
    NotFound,
    AlreadyConfirmed,
    ImageRequired,
    Conflict,
}

/// <summary>System-catalog store for global product defects (FND-108). Tenant catalogs do not hold these rows.</summary>
public interface IHistoricalProductDefectStore
{
    Task<HistoricalProductDefectRecord?> ReadAsync(Guid defectId, CancellationToken cancellationToken);

    Task<HistoricalProductDefectWriteOutcome> CreateDraftAsync(
        HistoricalProductDefectRecord draft,
        CancellationToken cancellationToken);

    Task<HistoricalProductDefectWriteOutcome> AddImageAsync(
        Guid defectId,
        HistoricalProductDefectImageBinding image,
        CancellationToken cancellationToken);

    Task<HistoricalProductDefectWriteOutcome> ConfirmAsync(
        Guid defectId,
        string confirmedBy,
        DateTimeOffset confirmedUtc,
        CancellationToken cancellationToken);

    /// <summary>Bindings for confirmed defects only. Used to populate the recorded replay approval catalog.</summary>
    Task<IReadOnlyList<HistoricalProductDefectImageBinding>> ReadConfirmedImageBindingsAsync(CancellationToken cancellationToken);
}
