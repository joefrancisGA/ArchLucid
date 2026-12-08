using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SecureNowReassessmentJournalWindowTests
{
    private readonly ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
    private readonly Guid subscription = Guid.NewGuid();
    private readonly Guid start = Guid.NewGuid();
    private readonly Guid intermediate = Guid.NewGuid();
    private readonly Guid end = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 11, 25, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Duplicate_diff_delivery_keeps_both_distinct_contiguous_changes_in_order()
    {
        var first = Diff(start, intermediate, -2, Change("one"));
        var last = Diff(intermediate, end, -1, Change("two"));
        var answer = await Read([first, last], [first.DiffId, first.DiffId, last.DiffId]);
        Assert.Null(answer.Rejection);
        Assert.False(answer.WholeScopeRequired);
        Assert.Equal(new[] { first.DiffId, last.DiffId }, answer.Transitions.Select(x => x.Diff));
        Assert.Equal(new[] { "one", "two" }, answer.Transitions.SelectMany(x => x.Changes).Select(x => x.DeduplicationKey));
    }

    [Theory]
    [InlineData("foreign")]
    [InlineData("gap")]
    [InlineData("missing-target")]
    [InlineData("incomplete")]
    [InlineData("out-of-order")]
    [InlineData("stale")]
    [InlineData("wide-window")]
    public async Task Bad_chain_cannot_be_used_for_selective_work(string kind)
    {
        var first = Diff(start, intermediate, -2, Change("one"));
        var last = Diff(intermediate, end, -1, Change("two"));
        last = kind switch
        {
            "foreign" => last with { SubscriptionId = Guid.NewGuid() },
            "gap" => last with { PriorSnapshotId = Guid.NewGuid() },
            "missing-target" => last with { Scope = ProjectSnapshotScopeKey.Create(scope, Guid.NewGuid()) },
            "incomplete" => last with { BothCapturesComplete = false },
            "out-of-order" => last with { SourceObservedUtc = Now.AddMinutes(-3) },
            "stale" => last with { SourceObservedUtc = Now.AddDays(-1) },
            "wide-window" => last,
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

        if (kind == "wide-window")
            first = first with { SourceObservedUtc = Now.AddHours(-1) };
        var result = await Read([first, last], [first.DiffId, last.DiffId]);
        Assert.NotNull(result.Rejection);
        Assert.True(result.WholeScopeRequired);
        Assert.Empty(result.Transitions);
    }

    [Fact]
    public async Task Permission_network_and_removal_receipts_are_retained_but_require_wider_analysis()
    {
        var changes = new[] { Change("role") with { Kind = AzureInventoryChangeType.PermissionChanged },
            Change("network") with { Kind = AzureInventoryChangeType.NetworkExposureChanged },
            Change("delete") with { Kind = AzureInventoryChangeType.ResourceRemoved } };
        var diff = Diff(start, end, -1, changes);
        var result = await Read([diff], [diff.DiffId]);
        Assert.Null(result.Rejection);
        Assert.True(result.WholeScopeRequired);
        Assert.Equal(changes, Assert.Single(result.Transitions).Changes);
    }

    [Fact]
    public async Task Rejects_partial_paginated_results_and_duplicates_across_diffs()
    {
        var first = Diff(start, intermediate, -2, Change("duplicate"));
        var last = Diff(intermediate, end, -1, Change("duplicate"));
        var replay = await Read([first, last], [first.DiffId, last.DiffId]);
        Assert.Equal("journal_change_repeated", replay.Rejection);
        var truncated = Diff(start, end, -1, Change("one")) with { TotalCount = 2 };
        var page = await Read([truncated], [truncated.DiffId]);
        Assert.Equal("journal_page_incomplete_or_changed", page.Rejection);
    }

    [Fact]
    public async Task All_persisted_pages_must_have_the_same_capture_binding()
    {
        var first = Diff(start, end, -1, Enumerable.Range(0, 100).Select(i => Change(i.ToString())).ToArray())
            with { TotalCount = 101 };
        var second = first with { Changes = [Change("last")] };
        var valid = await Read([first, second], [first.DiffId]);
        Assert.Null(valid.Rejection);
        Assert.Equal(101, Assert.Single(valid.Transitions).Changes.Count);
        var raced = await Read([first, second with { RecordedUtc = Now.AddSeconds(1) }], [first.DiffId]);
        Assert.Equal("journal_page_incomplete_or_changed", raced.Rejection);
    }

    [Fact]
    public async Task Exact_unchanged_receipt_produces_a_stable_binding_and_a_changed_receipt_does_not()
    {
        var unchanged = Diff(start, end, -1);
        var before = await ConfirmAsync(new Journal([unchanged]), unchanged.DiffId);
        Assert.NotNull(before);
        Assert.Equal(new SecureNowReassessmentJournalWindow.UnchangedBinding(start, end, subscription,
            unchanged.DiffId, Now.AddMinutes(-1)), before);
        Assert.Equal(before, await ConfirmAsync(new Journal([unchanged]), unchanged.DiffId));

        var raced = unchanged with { SourceObservedUtc = Now.AddMinutes(-3) };
        Assert.NotEqual(before, await ConfirmAsync(new Journal([raced]), unchanged.DiffId));
    }

    [Theory]
    [InlineData(AzureInventoryChangeType.RelationshipAdded)]
    [InlineData(AzureInventoryChangeType.PermissionChanged)]
    public async Task Changed_receipts_cannot_authorize_unchanged_reuse(AzureInventoryChangeType kind)
    {
        var changed = Diff(start, end, -1, Change("changed") with { Kind = kind });
        Assert.Null(await ConfirmAsync(new Journal([changed]), changed.DiffId));
    }

    [Fact]
    public async Task Relationship_added_without_cloud_resource_id_requires_whole_scope()
    {
        var changed = Diff(start, end, -1,
            Change("edge") with { Kind = AzureInventoryChangeType.RelationshipAdded, CloudResourceId = null });
        var result = await Read([changed], [changed.DiffId]);
        Assert.Null(result.Rejection);
        Assert.True(result.WholeScopeRequired);
        Assert.Single(Assert.Single(result.Transitions).Changes);
    }

    [Fact]
    public async Task Local_changed_delivery_produces_a_changed_binding_without_whole_scope()
    {
        var changed = Diff(start, end, -1, Change("edge"));
        var binding = await ConfirmChangedAsync(new Journal([changed]), changed.DiffId);
        Assert.NotNull(binding);
        Assert.False(binding.WholeScopeRequired);
        Assert.Single(binding.Changes);
    }

    [Fact]
    public async Task Wide_changed_delivery_still_produces_binding_for_coordinator_classification()
    {
        var wide = Diff(start, end, -1, Change("role") with { Kind = AzureInventoryChangeType.PermissionChanged });
        var binding = await ConfirmChangedAsync(new Journal([wide]), wide.DiffId);
        Assert.NotNull(binding);
        Assert.True(binding.WholeScopeRequired);
    }

    [Fact]
    public async Task Missing_or_invalid_receipts_fail_closed_and_cancellation_is_preserved()
    {
        Guid diff = Guid.NewGuid();
        Assert.Null(await ConfirmAsync(new Journal([]), diff));
        Assert.Null(await ConfirmAsync(new UnavailableJournal(), diff));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            ConfirmAsync(new UnavailableJournal(), diff, new CancellationToken(canceled: true)));
    }

    private Task<SecureNowReassessmentJournalWindow.UnchangedBinding?> ConfirmAsync(
        IInventoryChangeJournal journal, Guid diff, CancellationToken ct = default) =>
        new SecureNowReassessmentJournalWindow(journal, new Clock()).ConfirmUnchangedAsync(
            ProjectSnapshotScopeKey.Create(scope, end), start, subscription, diff, TimeSpan.FromHours(2), ct);

    private Task<SecureNowReassessmentJournalWindow.ChangedDeliveryBinding?> ConfirmChangedAsync(
        IInventoryChangeJournal journal, Guid diff, CancellationToken ct = default) =>
        new SecureNowReassessmentJournalWindow(journal, new Clock()).ConfirmChangedDeliveryAsync(
            ProjectSnapshotScopeKey.Create(scope, end), start, subscription, diff, TimeSpan.FromHours(2), ct);

    private Task<SecureNowReassessmentJournalWindow.Result> Read(InventoryChangeJournalPage[] pages, Guid[] ids) =>
        new SecureNowReassessmentJournalWindow(new Journal(pages), new Clock()).ReadAsync(
            ProjectSnapshotScopeKey.Create(scope, end), start, subscription, ids, TimeSpan.FromHours(2),
            TimeSpan.FromMinutes(10), default);

    private InventoryChangeJournalPage Diff(Guid before, Guid after, int minutes, params InventoryChangeReceipt[] changes) =>
        new(ProjectSnapshotScopeKey.Create(scope, after), before, Guid.NewGuid(), subscription,
            Now.AddMinutes(minutes), Now, InventoryChangeOrder.Ordered, true, changes.Length, changes);

    private static InventoryChangeReceipt Change(string key) =>
        new(key, Guid.NewGuid(), Guid.NewGuid(), null, AzureInventoryChangeType.RelationshipAdded, ProvenanceKind.ObservedFact);

    private sealed class Journal(InventoryChangeJournalPage[] pages) : IInventoryChangeJournal
    {
        public Task<InventoryChangeJournalPage?> ReadAsync(ProjectScopeKey scope, Guid diffId, int page, int pageSize,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(pages.Where(x => x.DiffId == diffId).ElementAtOrDefault(page - 1));
    }

    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class UnavailableJournal : IInventoryChangeJournal
    {
        public Task<InventoryChangeJournalPage?> ReadAsync(ProjectScopeKey scope, Guid diffId, int page, int pageSize,
            CancellationToken cancellationToken = default) => throw new InvalidOperationException("Inconsistent receipt.");
    }
}
