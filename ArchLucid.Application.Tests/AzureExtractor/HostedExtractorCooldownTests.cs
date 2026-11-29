using ArchLucid.Application.AwsExtractor;
using ArchLucid.Application.AzureExtractor;
using ArchLucid.Core.AwsExtractor;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.Concurrency;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Tenancy;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.AzureExtractor;

[Trait("Category", "Unit")]
public sealed class HostedExtractorCooldownTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Aws_releases_lock_then_observes_cooldown_after_success_or_throttle(bool throttled)
    {
        Guid tenantId = Guid.NewGuid();
        Guid[] connectionIds = [Guid.NewGuid(), Guid.NewGuid()];
        Mock<ITenantRepository> tenants = CreateTenantRepository(tenantId);
        Mock<ITenantAwsConnectionRepository> connections = new();
        connections.Setup(r => r.ListActiveConnectionsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(connectionIds.Select(id => new TenantAwsConnectionRecord
            {
                TenantId = tenantId,
                ConnectionId = id,
                AccountId = "example",
                Region = "test-region",
                RoleArn = "test-role",
                UpdatedByActorId = "test",
            }).ToArray());
        HostedAwsExtractorRunResult result = throttled
            ? HostedAwsExtractorRunResult.CreateThrottled("Throttled")
            : HostedAwsExtractorRunResult.CreateSuccess(Guid.NewGuid(), 1);
        Mock<IHostedAwsExtractorRunService> runs = new();
        runs.Setup(s => s.RunAsync(tenantId, It.IsAny<Guid>(), null, It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        Mock<IOptionsMonitor<AwsExtractorAutoPullOptions>> options = new();
        options.SetupGet(o => o.CurrentValue).Returns(new AwsExtractorAutoPullOptions { ConnectionCooldownSeconds = 60 });
        (Mock<IDistributedCreateRunIdempotencyLock> locks, Mock<IAsyncDisposable> acquired) = CreateLock();
        AwsExtractorAutoPullOrchestrator orchestrator = new(
            tenants.Object, connections.Object, runs.Object, locks.Object, options.Object,
            NullLogger<AwsExtractorAutoPullOrchestrator>.Instance);

        await AssertCancellablePauseAsync(orchestrator.RunScheduledPullAsync, acquired);

        runs.Verify(s => s.RunAsync(tenantId, connectionIds[0], null, It.IsAny<string>(), null, It.IsAny<CancellationToken>()), Times.Once);
        runs.Verify(s => s.RunAsync(tenantId, connectionIds[1], null, It.IsAny<string>(), null, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Azure_releases_lock_then_observes_cooldown_after_success_or_throttle(bool throttled)
    {
        Guid tenantId = Guid.NewGuid();
        string[] subscriptions = [Guid.NewGuid().ToString(), Guid.NewGuid().ToString()];
        Mock<ITenantRepository> tenants = CreateTenantRepository(tenantId);
        Mock<ITenantHostedExtractorConfigurationRepository> configurations = new();
        configurations.Setup(r => r.ListByTenantAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(subscriptions.Select(id => new TenantHostedExtractorConfigurationRecord
            {
                TenantId = tenantId,
                SubscriptionId = id,
                CustomerTenantId = Guid.NewGuid().ToString(),
                CustomerAppId = Guid.NewGuid().ToString(),
            }).ToArray());
        HostedAzureExtractorRunResult result = throttled
            ? HostedAzureExtractorRunResult.CreateThrottled("Throttled")
            : HostedAzureExtractorRunResult.CreateSuccess(Guid.NewGuid(), 1);
        Mock<IHostedAzureExtractorRunService> runs = new();
        runs.Setup(s => s.RunAsync(tenantId, It.IsAny<string>(), null, It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        Mock<IOptionsMonitor<AzureExtractorAutoPullOptions>> options = new();
        options.SetupGet(o => o.CurrentValue).Returns(new AzureExtractorAutoPullOptions { SubscriptionCooldownSeconds = 60 });
        (Mock<IDistributedCreateRunIdempotencyLock> locks, Mock<IAsyncDisposable> acquired) = CreateLock();
        AzureExtractorAutoPullOrchestrator orchestrator = new(
            tenants.Object, configurations.Object, runs.Object, locks.Object, options.Object,
            NullLogger<AzureExtractorAutoPullOrchestrator>.Instance);

        await AssertCancellablePauseAsync(orchestrator.RunScheduledPullAsync, acquired);

        runs.Verify(s => s.RunAsync(tenantId, subscriptions[0], null, It.IsAny<string>(), null, It.IsAny<CancellationToken>()), Times.Once);
        runs.Verify(s => s.RunAsync(tenantId, subscriptions[1], null, It.IsAny<string>(), null, It.IsAny<CancellationToken>()), Times.Never);
    }

    private static Mock<ITenantRepository> CreateTenantRepository(Guid tenantId)
    {
        TenantRecord tenant = new() { Id = tenantId };
        Mock<ITenantRepository> tenants = new();
        tenants.Setup(r => r.ListAsync(It.IsAny<CancellationToken>())).ReturnsAsync([tenant]);
        tenants.Setup(r => r.GetByIdAsync(tenantId, It.IsAny<CancellationToken>())).ReturnsAsync(tenant);
        tenants.Setup(r => r.GetFirstWorkspaceAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TenantWorkspaceLink { WorkspaceId = Guid.NewGuid(), DefaultProjectId = Guid.NewGuid() });

        return tenants;
    }

    private static (Mock<IDistributedCreateRunIdempotencyLock>, Mock<IAsyncDisposable>) CreateLock()
    {
        Mock<IAsyncDisposable> acquired = new();
        acquired.Setup(l => l.DisposeAsync()).Returns(ValueTask.CompletedTask);
        Mock<IDistributedCreateRunIdempotencyLock> locks = new();
        locks.Setup(l => l.AcquireExclusiveSessionLockAsync(It.IsAny<string>(), 0, It.IsAny<CancellationToken>()))
            .ReturnsAsync(acquired.Object);

        return (locks, acquired);
    }

    private static async Task AssertCancellablePauseAsync(
        Func<CancellationToken, Task> run,
        Mock<IAsyncDisposable> acquired)
    {
        using CancellationTokenSource cts = new();
        Task pass = run(cts.Token);
        bool completedBeforeCancellation = pass.IsCompleted;
        int releasesBeforeCancellation = acquired.Invocations.Count;
        cts.Cancel();
        Exception? failure = await Record.ExceptionAsync(() => pass);

        Assert.False(completedBeforeCancellation, "Completed dependencies should lead to the configured pause.");
        Assert.Equal(1, releasesBeforeCancellation);
        Assert.IsAssignableFrom<OperationCanceledException>(failure);
    }
}
