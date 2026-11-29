using ArchLucid.Application.Advisory;

namespace ArchLucid.Application.Tests.Advisory;

[Trait("Category", "Unit")]
public sealed class RecommendationLearningBuildGateTests
{
    [Fact]
    public async Task Disposing_a_lease_twice_does_not_release_a_second_permit()
    {
        RecommendationLearningBuildGate gate = new();
        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();
        IAsyncDisposable lease = await gate.AcquireAsync(tenantId, workspaceId, projectId, CancellationToken.None);

        await lease.DisposeAsync();
        await lease.DisposeAsync();

        await using IAsyncDisposable successor =
            await gate.AcquireAsync(tenantId, workspaceId, projectId, CancellationToken.None);
    }

    [Fact]
    public async Task Redisposing_an_old_lease_does_not_unlock_the_current_holder()
    {
        RecommendationLearningBuildGate gate = new();
        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();
        IAsyncDisposable oldLease = await gate.AcquireAsync(tenantId, workspaceId, projectId, CancellationToken.None);
        await oldLease.DisposeAsync();

        await using IAsyncDisposable currentLease =
            await gate.AcquireAsync(tenantId, workspaceId, projectId, CancellationToken.None);
        await oldLease.DisposeAsync();

        using CancellationTokenSource cancellation = new();
        Task<IAsyncDisposable> waiting = gate.AcquireAsync(tenantId, workspaceId, projectId, cancellation.Token);
        cancellation.Cancel();

        Assert.False(waiting.IsCompletedSuccessfully, "The old lease released the permit owned by the current holder.");
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await waiting);
        await using IAsyncDisposable otherProject =
            await gate.AcquireAsync(tenantId, workspaceId, Guid.NewGuid(), CancellationToken.None);
    }
}
