using System.Collections.Concurrent;

using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;

namespace ArchLucid.Persistence.HistoricalRevalidation;

/// <summary>Process-local global defect store for in-memory hosts and unit tests.</summary>
public sealed class InMemoryHistoricalProductDefectStore : IHistoricalProductDefectStore
{
    private readonly ConcurrentDictionary<Guid, HistoricalProductDefectRecord> defects = new();

    public Task<HistoricalProductDefectRecord?> ReadAsync(Guid defectId, CancellationToken cancellationToken) =>
        Task.FromResult(defects.TryGetValue(defectId, out HistoricalProductDefectRecord? row) ? row : null);

    public Task<HistoricalProductDefectWriteOutcome> CreateDraftAsync(
        HistoricalProductDefectRecord draft,
        CancellationToken cancellationToken)
    {
        HistoricalProductDefectRecord snapshot = draft with
        {
            Status = HistoricalProductDefectStatus.Draft,
            AffectedVersions = Array.AsReadOnly(draft.AffectedVersions.ToArray()),
            AffectedSha256Digests = Array.AsReadOnly(draft.AffectedSha256Digests.ToArray()),
            Images = Array.AsReadOnly(Array.Empty<HistoricalProductDefectImageBinding>()),
        };

        if (!defects.TryAdd(snapshot.DefectId, snapshot))
            return Task.FromResult(HistoricalProductDefectWriteOutcome.Conflict);

        return Task.FromResult(HistoricalProductDefectWriteOutcome.Created);
    }

    public Task<HistoricalProductDefectWriteOutcome> AddImageAsync(
        Guid defectId,
        HistoricalProductDefectImageBinding image,
        CancellationToken cancellationToken)
    {
        if (!defects.TryGetValue(defectId, out HistoricalProductDefectRecord? current))
            return Task.FromResult(HistoricalProductDefectWriteOutcome.NotFound);

        if (current.Status != HistoricalProductDefectStatus.Draft)
            return Task.FromResult(HistoricalProductDefectWriteOutcome.AlreadyConfirmed);

        if (current.Images.Any(row => string.Equals(row.Product, image.Product, StringComparison.Ordinal)))
            return Task.FromResult(HistoricalProductDefectWriteOutcome.Conflict);

        HistoricalProductDefectRecord next = current with
        {
            Images = Array.AsReadOnly(current.Images.Append(image).ToArray()),
        };

        if (!defects.TryUpdate(defectId, next, current))
            return Task.FromResult(HistoricalProductDefectWriteOutcome.Conflict);

        return Task.FromResult(HistoricalProductDefectWriteOutcome.Updated);
    }

    public Task<HistoricalProductDefectWriteOutcome> ConfirmAsync(
        Guid defectId,
        string confirmedBy,
        DateTimeOffset confirmedUtc,
        CancellationToken cancellationToken)
    {
        if (!defects.TryGetValue(defectId, out HistoricalProductDefectRecord? current))
            return Task.FromResult(HistoricalProductDefectWriteOutcome.NotFound);

        if (current.Status != HistoricalProductDefectStatus.Draft)
            return Task.FromResult(HistoricalProductDefectWriteOutcome.AlreadyConfirmed);

        if (current.Images.Count == 0)
            return Task.FromResult(HistoricalProductDefectWriteOutcome.ImageRequired);

        HistoricalProductDefectRecord next = current with
        {
            Status = HistoricalProductDefectStatus.Confirmed,
            ConfirmedBy = confirmedBy,
            ConfirmedUtc = confirmedUtc,
        };

        if (!defects.TryUpdate(defectId, next, current))
            return Task.FromResult(HistoricalProductDefectWriteOutcome.Conflict);

        return Task.FromResult(HistoricalProductDefectWriteOutcome.Confirmed);
    }

    public Task<IReadOnlyList<HistoricalProductDefectImageBinding>> ReadConfirmedImageBindingsAsync(
        CancellationToken cancellationToken)
    {
        HistoricalProductDefectImageBinding[] bindings = defects.Values
            .Where(row => row.Status == HistoricalProductDefectStatus.Confirmed)
            .SelectMany(row => row.Images)
            .ToArray();

        return Task.FromResult<IReadOnlyList<HistoricalProductDefectImageBinding>>(bindings);
    }
}
