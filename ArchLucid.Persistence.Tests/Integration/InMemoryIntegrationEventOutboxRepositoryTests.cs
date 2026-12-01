using System.Data;

using ArchLucid.Core.Integration;
using ArchLucid.Persistence.IntegrationOutbox;

using Moq;

namespace ArchLucid.Persistence.Tests.Integration;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class InMemoryIntegrationEventOutboxRepositoryTests
{
    [SkippableFact]
    public async Task EnqueueAsync_with_transaction_overload_throws_when_connection_null()
    {
        InMemoryIntegrationEventOutboxRepository sut = new();
        Mock<IDbTransaction> tx = new();

        Func<Task> act = async () => await sut.EnqueueAsync(
            null,
            "t",
            null,
            ReadOnlyMemory<byte>.Empty,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            null!,
            tx.Object,
            CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("connection");
    }

    [SkippableFact]
    public async Task EnqueueAsync_with_transaction_overload_throws_when_transaction_null()
    {
        InMemoryIntegrationEventOutboxRepository sut = new();
        Mock<IDbConnection> cx = new();

        Func<Task> act = async () => await sut.EnqueueAsync(
            null,
            "t",
            null,
            ReadOnlyMemory<byte>.Empty,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            cx.Object,
            null!,
            CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("transaction");
    }

    [SkippableFact]
    public async Task Full_lifecycle_enqueue_dequeue_mark_processed()
    {
        InMemoryIntegrationEventOutboxRepository sut = new();
        Guid tenant = Guid.NewGuid();
        Guid workspace = Guid.NewGuid();
        Guid project = Guid.NewGuid();
        ReadOnlyMemory<byte> payload = new byte[] { 1, 2, 3 };

        await sut.EnqueueAsync(null, "evt", "mid", payload, tenant, workspace, project, CancellationToken.None);

        IReadOnlyList<IntegrationEventOutboxEntry> batch =
            await sut.DequeuePendingAsync(10, CancellationToken.None);

        batch.Should().ContainSingle();
        IntegrationEventOutboxEntry e = batch[0];
        e.EventType.Should().Be("evt");
        e.MessageId.Should().Be("mid");
        e.PayloadUtf8.Should().Equal(1, 2, 3);

        await sut.MarkProcessedAsync(e.OutboxId, CancellationToken.None);

        (await sut.DequeuePendingAsync(10, CancellationToken.None)).Should().BeEmpty();
        (await sut.CountIntegrationOutboxPublishPendingAsync(CancellationToken.None)).Should().Be(0);
    }

    [Fact]
    public async Task DequeuePendingAsync_returns_an_independent_payload_on_each_read()
    {
        var sut = new InMemoryIntegrationEventOutboxRepository();
        Guid runId = Guid.NewGuid();
        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();
        CancellationToken ct = CancellationToken.None;
        await sut.EnqueueAsync(runId, "test-event", "test-message", new byte[] { 1, 2, 3 },
            tenantId, workspaceId, projectId, ct);

        IntegrationEventOutboxEntry first = Assert.Single(await sut.DequeuePendingAsync(1, ct));
        IntegrationEventOutboxEntry second = Assert.Single(await sut.DequeuePendingAsync(1, ct));

        Assert.NotSame(first.PayloadUtf8, second.PayloadUtf8);
        Assert.Equal(new byte[] { 1, 2, 3 }, second.PayloadUtf8);
        Assert.Equal(first.OutboxId, second.OutboxId);
        Assert.Equal(runId, second.RunId);
        Assert.Equal(tenantId, second.TenantId);
        Assert.Equal(workspaceId, second.WorkspaceId);
        Assert.Equal(projectId, second.ProjectId);
        Assert.Equal("test-event", second.EventType);
        Assert.Equal("test-message", second.MessageId);
        Assert.Equal(first.Priority, second.Priority);
        Assert.Equal(first.CreatedUtc, second.CreatedUtc);
    }

    [Fact]
    public async Task Dead_letter_read_and_requeued_entry_have_independent_payloads()
    {
        var sut = new InMemoryIntegrationEventOutboxRepository();
        Guid tenantId = Guid.NewGuid();
        CancellationToken ct = CancellationToken.None;
        await sut.EnqueueAsync(null, "test-event", null, new byte[] { 1, 2, 3 },
            tenantId, Guid.NewGuid(), Guid.NewGuid(), ct);
        var pending = Assert.Single(await sut.DequeuePendingAsync(1, ct));
        DateTime deadLetteredUtc = TimeProvider.System.GetUtcNow().UtcDateTime;
        await sut.RecordPublishFailureAsync(pending.OutboxId, 3, null, deadLetteredUtc, "fixture failure", ct);

        var deadLetter = Assert.IsType<IntegrationEventOutboxEntry>(
            await sut.TryGetDeadLetterEntryAsync(pending.OutboxId, tenantId, ct));
        Assert.Equal(deadLetteredUtc, deadLetter.DeadLetteredUtc);
        Assert.Equal(3, deadLetter.RetryCount);
        Assert.Equal("fixture failure", deadLetter.LastErrorMessage);

        Assert.True(await sut.ResetDeadLetterForRetryAsync(pending.OutboxId, tenantId, ct));
        var retried = Assert.Single(await sut.DequeuePendingAsync(1, ct));

        Assert.NotSame(deadLetter.PayloadUtf8, retried.PayloadUtf8);
        Assert.Equal(new byte[] { 1, 2, 3 }, retried.PayloadUtf8);
        Assert.Equal(pending.OutboxId, retried.OutboxId);
        Assert.Equal(0, retried.RetryCount);
        Assert.Null(retried.DeadLetteredUtc);
    }

    [SkippableFact]
    public async Task DequeuePendingAsync_respects_next_retry_utc_and_order()
    {
        InMemoryIntegrationEventOutboxRepository sut = new();
        Guid tenant = Guid.NewGuid();
        Guid workspace = Guid.NewGuid();
        Guid project = Guid.NewGuid();

        await sut.EnqueueAsync(null, "a", null, new byte[] { 1 }, tenant, workspace, project, CancellationToken.None);
        IReadOnlyList<IntegrationEventOutboxEntry> first = await sut.DequeuePendingAsync(10, CancellationToken.None);
        Guid idA = first[0].OutboxId;

        await sut.RecordPublishFailureAsync(
            idA,
            1,
            TimeProvider.System.UtcNowDateTime().AddHours(1),
            null,
            "err",
            CancellationToken.None);

        await sut.EnqueueAsync(null, "b", null, new byte[] { 2 }, tenant, workspace, project, CancellationToken.None);

        IReadOnlyList<IntegrationEventOutboxEntry> pending =
            await sut.DequeuePendingAsync(10, CancellationToken.None);

        pending.Should().ContainSingle();
        pending[0].EventType.Should().Be("b");
    }

    [SkippableFact]
    public async Task DequeuePendingAsync_prioritizes_critical_events_before_internal_when_enqueued_later()
    {
        InMemoryIntegrationEventOutboxRepository sut = new();
        Guid tenant = Guid.NewGuid();
        Guid workspace = Guid.NewGuid();
        Guid project = Guid.NewGuid();

        await sut.EnqueueAsync(
            null,
            IntegrationEventTypes.TrialLifecycleEmailV1,
            null,
            new byte[] { 1 },
            tenant,
            workspace,
            project,
            CancellationToken.None);

        await sut.EnqueueAsync(
            null,
            IntegrationEventTypes.AlertFiredV1,
            null,
            new byte[] { 2 },
            tenant,
            workspace,
            project,
            CancellationToken.None);

        IReadOnlyList<IntegrationEventOutboxEntry> batch = await sut.DequeuePendingAsync(10, CancellationToken.None);

        batch.Should().HaveCount(2);
        batch[0].EventType.Should().Be(IntegrationEventTypes.AlertFiredV1);
        batch[1].EventType.Should().Be(IntegrationEventTypes.TrialLifecycleEmailV1);
    }

    [SkippableFact]
    public async Task Dead_letter_list_count_and_reset()
    {
        InMemoryIntegrationEventOutboxRepository sut = new();
        Guid tenant = Guid.NewGuid();
        Guid workspace = Guid.NewGuid();
        Guid project = Guid.NewGuid();

        await sut.EnqueueAsync(null, "dl", null, new byte[] { 9 }, tenant, workspace, project, CancellationToken.None);
        IReadOnlyList<IntegrationEventOutboxEntry> batch = await sut.DequeuePendingAsync(10, CancellationToken.None);
        Guid id = batch[0].OutboxId;

        await sut.RecordPublishFailureAsync(
            id,
            3,
            null,
            TimeProvider.System.UtcNowDateTime(),
            "boom",
            CancellationToken.None);

        (await sut.CountIntegrationOutboxPublishPendingAsync(CancellationToken.None)).Should().Be(0);
        (await sut.CountIntegrationOutboxDeadLetterAsync(CancellationToken.None)).Should().Be(1);

        IReadOnlyList<IntegrationEventOutboxDeadLetterRow> letters =
            await sut.ListDeadLettersAsync(10, tenantId: null, skip: 0, CancellationToken.None);

        letters.Should().ContainSingle();
        letters[0].OutboxId.Should().Be(id);
        letters[0].TenantId.Should().Be(tenant);
        letters[0].LastErrorMessage.Should().Be("boom");

        bool reset = await sut.ResetDeadLetterForRetryAsync(id, tenantId: null, CancellationToken.None);
        reset.Should().BeTrue();

        (await sut.CountIntegrationOutboxDeadLetterAsync(CancellationToken.None)).Should().Be(0);
        (await sut.DequeuePendingAsync(10, CancellationToken.None)).Should().ContainSingle(x => x.OutboxId == id);

        bool missing = await sut.ResetDeadLetterForRetryAsync(Guid.NewGuid(), tenantId: null, CancellationToken.None);
        missing.Should().BeFalse();
    }

    [SkippableFact]
    public async Task AcknowledgeDeadLetterAsync_removes_row_without_requeue()
    {
        InMemoryIntegrationEventOutboxRepository sut = new();
        Guid tenant = Guid.NewGuid();
        Guid workspace = Guid.NewGuid();
        Guid project = Guid.NewGuid();

        await sut.EnqueueAsync(null, "suppress-me", null, new byte[] { 1 }, tenant, workspace, project, CancellationToken.None);
        IReadOnlyList<IntegrationEventOutboxEntry> batch = await sut.DequeuePendingAsync(10, CancellationToken.None);
        Guid id = batch[0].OutboxId;

        await sut.RecordPublishFailureAsync(
            id,
            5,
            null,
            TimeProvider.System.UtcNowDateTime(),
            "give up",
            CancellationToken.None);

        bool suppressed = await sut.AcknowledgeDeadLetterAsync(id, tenantId: null, CancellationToken.None);
        suppressed.Should().BeTrue();

        (await sut.CountIntegrationOutboxDeadLetterAsync(CancellationToken.None)).Should().Be(0);
        (await sut.DequeuePendingAsync(10, CancellationToken.None)).Should().BeEmpty();

        bool missing = await sut.AcknowledgeDeadLetterAsync(Guid.NewGuid(), tenantId: null, CancellationToken.None);
        missing.Should().BeFalse();
    }

    [SkippableFact]
    public async Task Dead_letter_operations_honor_tenant_filter()
    {
        InMemoryIntegrationEventOutboxRepository sut = new();
        Guid tenantA = Guid.NewGuid();
        Guid tenantB = Guid.NewGuid();
        Guid workspace = Guid.NewGuid();
        Guid project = Guid.NewGuid();

        await sut.EnqueueAsync(null, "tenant-a", null, new byte[] { 1 }, tenantA, workspace, project, CancellationToken.None);
        await sut.EnqueueAsync(null, "tenant-b", null, new byte[] { 2 }, tenantB, workspace, project, CancellationToken.None);

        IReadOnlyList<IntegrationEventOutboxEntry> batch = await sut.DequeuePendingAsync(10, CancellationToken.None);
        Guid tenantAId = batch.Single(e => e.TenantId == tenantA).OutboxId;
        Guid tenantBId = batch.Single(e => e.TenantId == tenantB).OutboxId;

        foreach (Guid id in new[] { tenantAId, tenantBId })
        {
            await sut.RecordPublishFailureAsync(
                id,
                3,
                null,
                TimeProvider.System.UtcNowDateTime(),
                "boom",
                CancellationToken.None);
        }

        (await sut.ListDeadLettersAsync(10, tenantA, skip: 0, CancellationToken.None)).Should().ContainSingle(x => x.OutboxId == tenantAId);
        (await sut.ListDeadLettersAsync(10, tenantB, skip: 0, CancellationToken.None)).Should().ContainSingle(x => x.OutboxId == tenantBId);

        (await sut.ResetDeadLetterForRetryAsync(tenantBId, tenantA, CancellationToken.None)).Should().BeFalse();
        (await sut.ResetDeadLetterForRetryAsync(tenantAId, tenantA, CancellationToken.None)).Should().BeTrue();

        (await sut.AcknowledgeDeadLetterAsync(tenantBId, tenantA, CancellationToken.None)).Should().BeFalse();
        (await sut.AcknowledgeDeadLetterAsync(tenantBId, tenantB, CancellationToken.None)).Should().BeTrue();

        (await sut.TryGetDeadLetterEntryAsync(tenantBId, tenantA, CancellationToken.None)).Should().BeNull();
    }

    [SkippableFact]
    public async Task RecordPublishFailureAsync_ignores_unknown_outbox_id()
    {
        InMemoryIntegrationEventOutboxRepository sut = new();

        await sut.RecordPublishFailureAsync(
            Guid.NewGuid(),
            1,
            null,
            null,
            "x",
            CancellationToken.None);

        (await sut.CountIntegrationOutboxDeadLetterAsync(CancellationToken.None)).Should().Be(0);
    }
}
