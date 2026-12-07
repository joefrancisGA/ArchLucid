using System.Data.Common;

using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Read-only bounded chain preparation for selective reassessment. This never authorizes reuse.</summary>
internal sealed class SecureNowReassessmentJournalWindow(IInventoryChangeJournal journal, TimeProvider clock)
{
    private const int MaxDiffs = 8;
    private const int PageSize = 100;
    private const int MaxChanges = 400;

    internal sealed record Transition(Guid Source, Guid Target, Guid Diff, DateTimeOffset ObservedUtc,
        IReadOnlyList<InventoryChangeReceipt> Changes);

    internal sealed record Result(string? Rejection, IReadOnlyList<Transition> Transitions, bool WholeScopeRequired);

    internal sealed record UnchangedBinding(Guid Source, Guid Target, Guid Subscription, Guid Diff, DateTimeOffset ObservedUtc);

    internal sealed record ChangedDeliveryBinding(
        Guid Source, Guid Target, Guid Subscription, Guid Diff, DateTimeOffset ObservedUtc,
        bool WholeScopeRequired, IReadOnlyList<InventoryChangeReceipt> Changes);

    /// <summary>Confirms journal lineage. The caller still needs a compatible predecessor and equivalent inventory.</summary>
    internal async Task<UnchangedBinding?> ConfirmUnchangedAsync(ProjectSnapshotScopeKey target, Guid source,
        Guid subscription, Guid diff, TimeSpan maxAge, CancellationToken ct)
    {
        Result? window = await TryReadAsync(target, source, subscription, [diff], maxAge, maxAge, ct);

        if (window is null || window.Rejection is not null || window.WholeScopeRequired ||
            window.Transitions is not [{ Changes.Count: 0 } transition])
            return null;

        return new(transition.Source, transition.Target, subscription, transition.Diff, transition.ObservedUtc);
    }

    /// <summary>Confirms a single changed delivery chain. The coordinator still chooses full recompute unless the delivery is local and the diff summary matches.</summary>
    internal async Task<ChangedDeliveryBinding?> ConfirmChangedDeliveryAsync(ProjectSnapshotScopeKey target, Guid source,
        Guid subscription, Guid diff, TimeSpan maxAge, CancellationToken ct)
    {
        Result? window = await TryReadAsync(target, source, subscription, [diff], maxAge, maxAge, ct);

        if (window is null || window.Rejection is not null ||
            window.Transitions is not [{ Changes.Count: > 0 } transition])
            return null;

        return new(transition.Source, transition.Target, subscription, transition.Diff, transition.ObservedUtc,
            window.WholeScopeRequired, transition.Changes);
    }

    private async Task<Result?> TryReadAsync(ProjectSnapshotScopeKey target, Guid source, Guid subscription,
        IReadOnlyList<Guid> diffIds, TimeSpan maxAge, TimeSpan maxCoalescingSpan, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        try
        {
            return await ReadAsync(target, source, subscription, diffIds, maxAge, maxCoalescingSpan, ct);
        }
        catch (DbException)
        {
            ct.ThrowIfCancellationRequested();
            return null;
        }
        catch (InvalidOperationException error) when (error.InnerException is DbException)
        {
            ct.ThrowIfCancellationRequested();
            return null;
        }
        catch (InvalidOperationException)
        {
            ct.ThrowIfCancellationRequested();
            return null;
        }
    }

    internal async Task<Result> ReadAsync(ProjectSnapshotScopeKey target, Guid source, Guid subscription,
        IReadOnlyList<Guid> diffIds, TimeSpan maxAge, TimeSpan maxCoalescingSpan, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(diffIds);
        if (source == Guid.Empty || source == target.SnapshotId || subscription == Guid.Empty ||
            maxAge <= TimeSpan.Zero || maxAge > TimeSpan.FromDays(30) ||
            maxCoalescingSpan <= TimeSpan.Zero || maxCoalescingSpan > maxAge)
            return Reject("invalid_journal_window");
        if (diffIds.Count is < 1 or > MaxChanges || diffIds.Contains(Guid.Empty))
            return Reject("journal_delivery_limit");
        Guid[] ids = diffIds.Distinct().ToArray();
        if (ids.Length > MaxDiffs)
            return Reject("journal_coalescing_limit");

        DateTimeOffset now = clock.GetUtcNow();
        DateTimeOffset? previousTime = null;
        Guid previousCapture = source;
        HashSet<Guid> captures = [source];
        HashSet<string> deliveries = new(StringComparer.Ordinal);
        List<Transition> transitions = [];
        int total = 0;
        bool wide = false;
        foreach (Guid id in ids)
        {
            InventoryChangeJournalPage? first = await journal.ReadAsync(target.Project, id, 1, PageSize, ct);
            if (first is null || first.Scope.Project != target.Project || first.SubscriptionId != subscription ||
                first.DiffId != id || first.PriorSnapshotId != previousCapture || !captures.Add(first.Scope.SnapshotId))
                return Reject("journal_lineage_missing");
            if (!first.BothCapturesComplete || first.Order != InventoryChangeOrder.Ordered ||
                first.SourceObservedUtc is not { } observed || observed > now || now - observed > maxAge ||
                (previousTime is not null && observed <= previousTime) ||
                (transitions.Count != 0 && observed - transitions[0].ObservedUtc > maxCoalescingSpan))
                return Reject("journal_evidence_incomplete_or_stale");
            if (first.TotalCount < 0 || first.TotalCount > MaxChanges - total)
                return Reject("journal_change_limit");

            List<InventoryChangeReceipt> changes = new(first.TotalCount);
            int pages = Math.Max(1, (first.TotalCount + PageSize - 1) / PageSize);
            for (int page = 1; page <= pages; page++)
            {
                var current = page == 1 ? first : await journal.ReadAsync(target.Project, id, page, PageSize, ct);
                if (current is null || current with { Changes = first.Changes } != first ||
                    current.Changes.Count != Math.Min(PageSize, first.TotalCount - changes.Count))
                    return Reject("journal_page_incomplete_or_changed");
                foreach (var change in current.Changes)
                {
                    if (!deliveries.Add(change.DeduplicationKey))
                        return Reject("journal_change_repeated");
                    changes.Add(change);
                    wide |= RequiresWholeScope(change);
                }
            }

            total += changes.Count;
            transitions.Add(new(previousCapture, first.Scope.SnapshotId, id, observed, changes.AsReadOnly()));
            previousTime = observed;
            previousCapture = first.Scope.SnapshotId;
        }

        return previousCapture == target.SnapshotId ? new(null, transitions.AsReadOnly(), wide)
            : Reject("journal_target_missing");
    }

    // Receipt classifications do not describe the transitive impact of identity, firewall, deletion or policy changes.
    // Even a syntactically local receipt is only a candidate for a separate full-equivalence and predecessor guard.
    private static bool RequiresWholeScope(InventoryChangeReceipt change) =>
        (change.CloudResourceId is null || change.CloudResourceId == Guid.Empty) ||
        change.Provenance is not (ProvenanceKind.ObservedFact or ProvenanceKind.DerivedFact or ProvenanceKind.DeterministicInference) ||
        change.Kind is not (AzureInventoryChangeType.ResourceUnchanged or AzureInventoryChangeType.RelationshipAdded);

    private static Result Reject(string reason) => new(reason, [], true);
}
