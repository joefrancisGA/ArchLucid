using System.Security.Cryptography;
using System.Text;

using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Normalizes persisted IE-06 receipts without turning delivery into effective state.</summary>
public interface IInventoryChangeJournal
{
    Task<InventoryChangeJournalPage?> ReadAsync(ProjectScopeKey scope, Guid diffId, int page, int pageSize,
        CancellationToken cancellationToken = default);
}

public enum InventoryChangeOrder { Ordered, UnknownOrNotIncreasing }

/// <summary>The materialized inventory observation id is the local resource version, not a provider ETag.</summary>
public sealed record InventoryChangeReceipt(string DeduplicationKey, Guid ChangeId, Guid? CloudResourceId,
    string? AzureResourceId, AzureInventoryChangeType Kind, ProvenanceKind Provenance);

public sealed record InventoryChangeJournalPage(ProjectSnapshotScopeKey Scope, Guid PriorSnapshotId, Guid DiffId,
    Guid SubscriptionId, DateTimeOffset? SourceObservedUtc, DateTimeOffset RecordedUtc,
    InventoryChangeOrder Order, bool BothCapturesComplete, int TotalCount, IReadOnlyList<InventoryChangeReceipt> Changes)
{
    public bool EstablishesEffectiveState => false;
}

public sealed class InventoryChangeJournal(IAzureInventorySnapshotRepository snapshots, IAzureInventoryDiffRepository diffs,
    IScopeContextProvider scopes)
    : IInventoryChangeJournal
{
    public async Task<InventoryChangeJournalPage?> ReadAsync(ProjectScopeKey scope, Guid diffId, int page, int pageSize,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (diffId == Guid.Empty || page is < 1 or > 10_000 || pageSize is < 1 or > 100)
            throw new ArgumentOutOfRangeException(nameof(page), "Use a valid diff and bounded one-based page.");
        cancellationToken.ThrowIfCancellationRequested();

        var active = scopes.GetCurrentScope();
        if (!scope.Matches(active.TenantId, active.WorkspaceId, active.ProjectId))
            return null;

        // ProjectScopeKey is supplied by the authorized caller. No event body establishes this boundary.
        ScopeContext context = new() { TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId };
        var summary = await diffs.TryGetByDiffIdAsync(context, diffId, cancellationToken);
        if (summary is null || summary.DiffId != diffId || summary.SnapshotAId == Guid.Empty
            || summary.SnapshotBId == Guid.Empty || summary.SnapshotAId == summary.SnapshotBId
            || !Subscription(summary.SubscriptionId, out Guid subscription))
            return null;

        var prior = await snapshots.TryGetBySnapshotIdAsync(context, summary.SnapshotAId, cancellationToken);
        var target = await snapshots.TryGetBySnapshotIdAsync(context, summary.SnapshotBId, cancellationToken);
        if (!Bound(prior, scope, summary.SnapshotAId, subscription) || !Bound(target, scope, summary.SnapshotBId, subscription))
            return null;

        var (changes, count) = await diffs.ListChangesByDiffIdPagedAsync(context, diffId, page, pageSize,
            cancellationToken: cancellationToken);
        if (count < 0 || count != summary.TotalChanges || changes.Count > pageSize || changes.Count > count)
            throw new InvalidOperationException("Persisted inventory change count does not match the canonical diff.");

        List<InventoryChangeReceipt> normalized = new(changes.Count);
        HashSet<Guid> ids = [];
        foreach (var row in changes)
        {
            if (row is null || row.DiffId != diffId || row.SnapshotAId != summary.SnapshotAId || row.SnapshotBId != summary.SnapshotBId
                || row.ChangeId == Guid.Empty || !ids.Add(row.ChangeId) || !Enum.IsDefined(row.ChangeType) || !Enum.IsDefined(row.ProvenanceKind))
                throw new InvalidOperationException("A persisted inventory change is not bound to this scoped snapshot pair.");

            string key = $"fnd124:ie06:v1:{scope.TenantId:N}:{scope.WorkspaceId:N}:{scope.ProjectId:N}:{subscription:N}:"
                + $"{summary.SnapshotAId:N}:{summary.SnapshotBId:N}:{diffId:N}:{row.ChangeId:N}";
            normalized.Add(new(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key))), row.ChangeId,
                row.CloudResourceId, row.AzureResourceId, row.ChangeType, row.ProvenanceKind));
        }

        // CapturedUtc is when the source observed the snapshot. It does not assert the time of a provider mutation.
        // Keep unknown time unknown. Receipt time comes from the persisted diff, not a replay's wall clock.
        DateTimeOffset? before = prior!.CapturedUtc is DateTime priorCapture ? Utc(priorCapture) : null;
        DateTimeOffset? observed = target!.CapturedUtc is DateTime captured ? Utc(captured) : null;
        return new(ProjectSnapshotScopeKey.Create(scope, target.SnapshotId), prior.SnapshotId, diffId, subscription,
            observed, Utc(summary.CreatedUtc),
            before is not null && observed is not null && before < observed
                ? InventoryChangeOrder.Ordered : InventoryChangeOrder.UnknownOrNotIncreasing,
            Complete(prior) && Complete(target), count, normalized.AsReadOnly());
    }

    private static bool Bound(AzureInventorySnapshotRecord? row, ProjectScopeKey scope, Guid id, Guid subscription) =>
        row is not null && scope.Matches(row.TenantId, row.WorkspaceId, row.ProjectId) && row.SnapshotId == id
        && Subscription(row.SubscriptionId, out Guid actual) && actual == subscription;

    private static bool Subscription(string? value, out Guid subscription)
    {
        subscription = Guid.Empty;
        return value is { Length: 36 } && Guid.TryParseExact(value, "D", out subscription) && subscription != Guid.Empty;
    }

    private static bool Complete(AzureInventorySnapshotRecord row) =>
        row.CaptureStatus == AzureInventoryCaptureStatus.Succeeded && row.ErrorCount == 0 && row.CompletenessScore == 1m;

    private static DateTimeOffset Utc(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
