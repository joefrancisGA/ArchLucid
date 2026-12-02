using ArchLucid.Core.OperationalErrors;

namespace ArchLucid.Core.Tests.OperationalErrors;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class InMemoryOperationalErrorCaptureQueueTests
{
    [Fact]
    public async Task Full_queue_rejects_new_capture()
    {
        InMemoryOperationalErrorCaptureQueue queue = new(1);
        OperationalErrorRecord first = new();

        Assert.True(queue.TryEnqueue(first));
        Assert.False(queue.TryEnqueue(new OperationalErrorRecord()));
        Assert.Equal(1, queue.ApproximatePendingCount);
        Assert.Equal(first.Id, (await queue.DequeueAsync(CancellationToken.None)).Id);
        queue.NotifyPersistedSuccess();
        Assert.Equal(0, queue.ApproximatePendingCount);
    }

    [Fact]
    public async Task Concurrent_drain_can_only_read_a_record_already_counted_as_pending()
    {
        InMemoryOperationalErrorCaptureQueue queue = new(1);
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));
        const int count = 1000;

        Task<long> drain = Task.Run(async () =>
        {
            long lowestPendingAtDequeue = long.MaxValue;
            for (int i = 0; i < count; i++)
            {
                await queue.DequeueAsync(timeout.Token);
                lowestPendingAtDequeue = Math.Min(lowestPendingAtDequeue, queue.ApproximatePendingCount);
                queue.NotifyPersistedSuccess();
            }

            return lowestPendingAtDequeue;
        });

        for (int i = 0; i < count; i++)
        {
            OperationalErrorRecord record = new();
            while (!queue.TryEnqueue(record))
            {
                timeout.Token.ThrowIfCancellationRequested();
                await Task.Yield();
            }
        }

        Assert.True(await drain > 0, "a dequeued record remains pending until persistence is acknowledged");
        Assert.Equal(0, queue.ApproximatePendingCount);
    }

    [Fact]
    public async Task Full_queue_rejects_retry_and_removes_failed_record_from_pending_count()
    {
        InMemoryOperationalErrorCaptureQueue queue = new(1);
        OperationalErrorRecord next = new();
        Assert.True(queue.TryEnqueue(new OperationalErrorRecord()));
        OperationalErrorRecord failed = await queue.DequeueAsync(CancellationToken.None);
        Assert.True(queue.TryEnqueue(next));

        Assert.False(queue.TryReturnToQueueAfterFailedDrain(failed));
        Assert.Equal(1, queue.ApproximatePendingCount);
        Assert.Equal(next.Id, (await queue.DequeueAsync(CancellationToken.None)).Id);
        queue.NotifyPersistedSuccess();
        Assert.Equal(0, queue.ApproximatePendingCount);
    }
}
