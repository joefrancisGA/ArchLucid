using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class InventoryChangeJournalTests
{
    [Fact]
    public async Task Identical_delivery_is_stable_and_immaterial_rows_are_retained()
    {
        var f = new Fixture();
        var tagged = f.Row(AzureInventoryChangeType.TagChanged);
        var removed = f.Row(AzureInventoryChangeType.ResourceRemoved);
        f.SetRows(tagged, removed);
        var first = await f.ReadAsync();
        var replay = await f.ReadAsync();
        Assert.NotNull(first);
        Assert.NotNull(replay);
        Assert.Equal(first.Changes, replay.Changes);
        Assert.Equal(2, first.Changes.Select(c => c.DeduplicationKey).Distinct().Count());
        Assert.Equal([AzureInventoryChangeType.TagChanged, AzureInventoryChangeType.ResourceRemoved],
            first.Changes.Select(c => c.Kind).ToArray());
        Assert.Equal(InventoryChangeOrder.Ordered, first.Order);
        Assert.Equal(f.Target, first.Scope.SnapshotId);
        Assert.Equal(f.From, first.PriorSnapshotId);
        Assert.True(first.BothCapturesComplete);
        Assert.False(first.EstablishesEffectiveState);
    }

    [Theory]
    [InlineData("foreign-caller")]
    [InlineData("foreign-target")]
    [InlineData("foreign-subscription")]
    [InlineData("foreign-diff")]
    public async Task Foreign_or_unbound_scope_never_reads_change_rows(string defect)
    {
        var f = new Fixture();
        if (defect == "foreign-caller")
            f.Active.ProjectId = Guid.NewGuid();
        else if (defect == "foreign-target")
            f.BindTarget(f.Header(f.Target, new DateTime(2030, 1, 1), tenant: Guid.NewGuid()));
        else if (defect == "foreign-subscription")
            f.BindTarget(f.Header(f.Target, new DateTime(2030, 1, 1), subscription: Guid.NewGuid()));
        else
            f.Summary(Guid.NewGuid(), 0);

        Assert.Null(await f.ReadAsync());
        f.Diffs.Verify(x => x.ListChangesByDiffIdPagedAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<int>(),
            It.IsAny<int>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("partial")]
    [InlineData("unknown-clock")]
    [InlineData("reordered")]
    public async Task Partial_or_out_of_order_evidence_does_not_become_a_delete_assertion(string defect)
    {
        var f = new Fixture();
        f.SetRows(f.Row(AzureInventoryChangeType.ResourceRemoved));
        var capture = defect == "unknown-clock" ? (DateTime?)null : defect == "reordered"
            ? new DateTime(2020, 1, 1) : new DateTime(2030, 1, 1);
        f.BindTarget(f.Header(f.Target, capture, status: defect == "partial"
            ? AzureInventoryCaptureStatus.Partial : AzureInventoryCaptureStatus.Succeeded));

        var page = Assert.IsType<InventoryChangeJournalPage>(await f.ReadAsync());
        Assert.False(page.EstablishesEffectiveState);
        if (defect == "partial")
            Assert.False(page.BothCapturesComplete);
        else
            Assert.Equal(InventoryChangeOrder.UnknownOrNotIncreasing, page.Order);
        if (defect == "unknown-clock")
            Assert.Null(page.SourceObservedUtc);
    }

    [Fact]
    public async Task Corrupt_change_binding_or_duplicate_ids_cannot_emit_a_partial_receipt_page()
    {
        var f = new Fixture();
        var row = f.Row(AzureInventoryChangeType.ResourceModified);
        f.SetRows(row, row);
        await Assert.ThrowsAsync<InvalidOperationException>(f.ReadAsync);
        f.SetRows(f.Row(AzureInventoryChangeType.ResourceModified, target: Guid.NewGuid()));
        await Assert.ThrowsAsync<InvalidOperationException>(f.ReadAsync);
    }

    [Fact]
    public async Task Missed_intermediate_capture_is_reconciled_against_independently_observed_inventory()
    {
        var f = new Fixture();
        // Stored IE-06 catch-up diff: one resource was removed while no event was delivered and another appeared.
        Guid retained = Guid.NewGuid(), deleted = Guid.NewGuid(), added = Guid.NewGuid();
        Guid[] independentlyObserved = [retained, added];
        f.SetRows(f.Row(AzureInventoryChangeType.ResourceRemoved, resource: deleted),
            f.Row(AzureInventoryChangeType.ResourceAdded, resource: added));
        var conveyor = Assert.IsType<InventoryChangeJournalPage>(await f.ReadAsync());
        var replay = Assert.IsType<InventoryChangeJournalPage>(await f.ReadAsync());

        // Independent test reconstruction, not a product inventory writer.
        HashSet<Guid> expectation = [retained, deleted];
        HashSet<string> applied = [];
        foreach (var notice in conveyor.Changes.Concat(replay.Changes))
        {
            if (!applied.Add(notice.DeduplicationKey))
                continue;
            if (notice.Kind == AzureInventoryChangeType.ResourceRemoved)
                Assert.True(expectation.Remove(notice.CloudResourceId!.Value));
            if (notice.Kind == AzureInventoryChangeType.ResourceAdded)
                Assert.True(expectation.Add(notice.CloudResourceId!.Value));
        }
        Assert.Equal(independentlyObserved.Order(), expectation.Order());
        Assert.Equal(2, applied.Count);
    }

    private sealed class Fixture
    {
        internal ProjectScopeKey Scope { get; } = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        internal Guid From { get; } = Guid.NewGuid();
        internal Guid Target { get; } = Guid.NewGuid();
        internal Guid Diff { get; } = Guid.NewGuid();
        internal Guid Subscription { get; } = Guid.NewGuid();
        internal Mock<IAzureInventoryDiffRepository> Diffs { get; } = new(MockBehavior.Strict);
        internal ScopeContext Active { get; }
        private readonly Mock<IAzureInventorySnapshotRepository> snapshots = new(MockBehavior.Strict);
        private readonly InventoryChangeJournal journal;
        private static DateTime Utc(int year) => new(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        internal Fixture()
        {
            Active = new() { TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId };
            var provider = new Mock<IScopeContextProvider>(MockBehavior.Strict);
            provider.Setup(x => x.GetCurrentScope()).Returns(Active);
            journal = new(snapshots.Object, Diffs.Object, provider.Object);
            snapshots.Setup(x => x.TryGetBySnapshotIdAsync(It.IsAny<ScopeContext>(), From, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Header(From, Utc(2025)));
            BindTarget(Header(Target, Utc(2026)));
            SetRows();
        }

        internal Task<InventoryChangeJournalPage?> ReadAsync() => journal.ReadAsync(Scope, Diff, 1, 20);

        internal AzureInventoryChangeRecord Row(AzureInventoryChangeType kind, Guid? target = null, Guid? resource = null) => new()
        {
            ChangeId = Guid.NewGuid(), DiffId = Diff, SnapshotAId = From, SnapshotBId = target ?? Target,
            ChangeType = kind, CloudResourceId = resource ?? Guid.NewGuid(), ProvenanceKind = ProvenanceKind.ObservedFact,
        };

        internal void SetRows(params AzureInventoryChangeRecord[] items)
        {
            Summary(Diff, items.Length);
            Diffs.Setup(x => x.ListChangesByDiffIdPagedAsync(It.IsAny<ScopeContext>(), Diff, 1, 20, null,
                It.IsAny<CancellationToken>())).ReturnsAsync((items, items.Length));
        }

        internal void Summary(Guid diffId, int count) =>
            Diffs.Setup(x => x.TryGetByDiffIdAsync(It.IsAny<ScopeContext>(), Diff, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AzureInventoryDiffSummaryRecord
                {
                    DiffId = diffId, SnapshotAId = From, SnapshotBId = Target, SubscriptionId = Subscription.ToString("D"),
                    TotalChanges = count, CreatedUtc = Utc(2031),
                });

        internal void BindTarget(AzureInventorySnapshotRecord row) =>
            snapshots.Setup(x => x.TryGetBySnapshotIdAsync(It.IsAny<ScopeContext>(), Target, It.IsAny<CancellationToken>()))
                .ReturnsAsync(row);

        internal AzureInventorySnapshotRecord Header(Guid id, DateTime? captured, Guid? tenant = null, Guid? subscription = null,
            AzureInventoryCaptureStatus status = AzureInventoryCaptureStatus.Succeeded) => new()
        {
            SnapshotId = id, TenantId = tenant ?? Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId,
            SubscriptionId = (subscription ?? Subscription).ToString("D"), CapturedUtc = captured, CaptureStatus = status,
            CompletenessScore = status == AzureInventoryCaptureStatus.Succeeded ? 1m : 0m,
        };
    }
}
