using ArchLucid.Core.Persistence;
using ArchLucid.Core.Persistence.ApplicationPorts.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

namespace ArchLucid.Persistence.Findings;

public sealed class InMemoryFindingSemanticSupportBandOverlayRepository : IFindingSemanticSupportBandOverlayRepository
{
    private readonly object _gate = new();
    private readonly Dictionary<OverlayKey, FindingSemanticSupportBandOverlayRecord> _overlays = new();

    private static void RejectSqlUnitOfWork(IArchLucidUnitOfWork? unitOfWork)
    {
        if (unitOfWork?.SupportsExternalTransaction == true)
            throw new NotSupportedException("In-memory finding overlays cannot enlist in a SQL transaction.");
    }

    public Task UpsertAsync(
        Guid findingsSnapshotId,
        ScopeContext scope,
        FindingSemanticSupportBandOverlayRecord overlay,
        CancellationToken cancellationToken = default,
        IArchLucidUnitOfWork? unitOfWork = null)
    {
        RejectSqlUnitOfWork(unitOfWork);
        ArgumentNullException.ThrowIfNull(scope);
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(overlay);
        ArgumentException.ThrowIfNullOrWhiteSpace(overlay.FindingId);
        ArgumentException.ThrowIfNullOrWhiteSpace(overlay.ScorerVersion);

        OverlayKey key = new(findingsSnapshotId, overlay.FindingId.Trim(), CaptureScope(scope));

        lock (_gate)
        {
            if (_overlays.TryGetValue(key, out FindingSemanticSupportBandOverlayRecord? existing)
                && existing.FrozenAtUtc is not null)
            {
                throw new InvalidOperationException(
                    $"Semantic support band overlay for finding '{overlay.FindingId}' is frozen.");
            }

            DateTime utcNow = TimeProvider.System.GetUtcNow().UtcDateTime;

            _overlays[key] = new FindingSemanticSupportBandOverlayRecord
            {
                FindingId = overlay.FindingId.Trim(),
                Band = overlay.Band,
                ScorerVersion = overlay.ScorerVersion,
                EvidenceExcerptHashSha256 = overlay.EvidenceExcerptHashSha256,
                ScoredAtUtc = overlay.ScoredAtUtc == default ? utcNow : overlay.ScoredAtUtc,
                UpdatedUtc = utcNow,
                FrozenAtUtc = existing?.FrozenAtUtc,
            };
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyDictionary<string, FindingSemanticSupportBandOverlayRecord>> GetBySnapshotAsync(
        Guid findingsSnapshotId,
        ScopeContext scope,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        cancellationToken.ThrowIfCancellationRequested();

        (Guid TenantId, Guid WorkspaceId, Guid ProjectId) scopeKey = CaptureScope(scope);

        lock (_gate)
        {
            Dictionary<string, FindingSemanticSupportBandOverlayRecord> map = new(StringComparer.Ordinal);

            foreach (KeyValuePair<OverlayKey, FindingSemanticSupportBandOverlayRecord> entry in _overlays)
            {
                if (entry.Key.FindingsSnapshotId != findingsSnapshotId)
                    continue;

                if (entry.Key.Scope != scopeKey)
                    continue;

                map[entry.Value.FindingId] = entry.Value;
            }

            return Task.FromResult<IReadOnlyDictionary<string, FindingSemanticSupportBandOverlayRecord>>(map);
        }
    }

    public Task FreezeSnapshotAsync(
        Guid findingsSnapshotId,
        ScopeContext scope,
        CancellationToken cancellationToken = default,
        IArchLucidUnitOfWork? unitOfWork = null)
    {
        RejectSqlUnitOfWork(unitOfWork);
        ArgumentNullException.ThrowIfNull(scope);
        cancellationToken.ThrowIfCancellationRequested();

        DateTime utcNow = TimeProvider.System.GetUtcNow().UtcDateTime;
        (Guid TenantId, Guid WorkspaceId, Guid ProjectId) scopeKey = CaptureScope(scope);

        lock (_gate)
        {
            foreach (KeyValuePair<OverlayKey, FindingSemanticSupportBandOverlayRecord> entry in _overlays.ToList())
            {
                if (entry.Key.FindingsSnapshotId != findingsSnapshotId)
                    continue;

                if (entry.Key.Scope != scopeKey)
                    continue;

                FindingSemanticSupportBandOverlayRecord existing = entry.Value;

                _overlays[entry.Key] = new FindingSemanticSupportBandOverlayRecord
                {
                    FindingId = existing.FindingId,
                    Band = existing.Band,
                    ScorerVersion = existing.ScorerVersion,
                    EvidenceExcerptHashSha256 = existing.EvidenceExcerptHashSha256,
                    ScoredAtUtc = existing.ScoredAtUtc,
                    UpdatedUtc = utcNow,
                    FrozenAtUtc = existing.FrozenAtUtc ?? utcNow,
                };
            }
        }

        return Task.CompletedTask;
    }

    private static (Guid TenantId, Guid WorkspaceId, Guid ProjectId) CaptureScope(ScopeContext scope) =>
        (scope.TenantId, scope.WorkspaceId, scope.ProjectId);

    private readonly record struct OverlayKey(
        Guid FindingsSnapshotId,
        string FindingId,
        (Guid TenantId, Guid WorkspaceId, Guid ProjectId) Scope);
}
