using ArchLucid.Persistence.Cosmos;

namespace ArchLucid.Persistence.Tests.Cosmos;

[Trait("Category", "Unit")]
public sealed class AuditEventChangeFeedSingleBatchProcessorTests
{
    [SkippableFact]
    public async Task WaitForBatchOrIdleAsync_PropagatesCallerCancellation()
    {
        TaskCompletionSource batch = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using CancellationTokenSource cancellation = new();
        Task wait = AuditEventChangeFeedSingleBatchProcessor.WaitForBatchOrIdleAsync(
            batch.Task,
            TimeSpan.FromMinutes(1),
            cancellation.Token);

        cancellation.Cancel();

        OperationCanceledException exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => wait);
        Assert.Equal(cancellation.Token, exception.CancellationToken);
    }

    [SkippableFact]
    public async Task WaitForBatchOrIdleAsync_AllowsTrueIdleExpiry()
    {
        TaskCompletionSource batch = new(TaskCreationOptions.RunContinuationsAsynchronously);

        await AuditEventChangeFeedSingleBatchProcessor.WaitForBatchOrIdleAsync(
            batch.Task,
            TimeSpan.Zero,
            CancellationToken.None);

        Assert.False(batch.Task.IsCompleted);
    }

    [SkippableFact]
    public async Task WaitForBatchOrIdleAsync_AllowsCompletedBatch()
    {
        await AuditEventChangeFeedSingleBatchProcessor.WaitForBatchOrIdleAsync(
            Task.CompletedTask,
            TimeSpan.Zero,
            CancellationToken.None);
    }

    [SkippableFact]
    public async Task WaitForBatchOrIdleAsync_PropagatesHandlerTimeout()
    {
        TimeoutException handlerError = new("The audit handler timed out.");

        TimeoutException exception = await Assert.ThrowsAsync<TimeoutException>(() =>
            AuditEventChangeFeedSingleBatchProcessor.WaitForBatchOrIdleAsync(
                Task.FromException(handlerError),
                TimeSpan.Zero,
                CancellationToken.None));

        Assert.Same(handlerError, exception);
    }
}
