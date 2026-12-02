using ArchLucid.Core.Analytics;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Host.Core.Configuration;
using ArchLucid.Host.Core.Hosted;
using ArchLucid.Persistence.Coordination.Diagnostics;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Tenancy.Diagnostics;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Host.Core.Tests.Hosted;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class BackgroundCollectorRegressionTests
{
    [Fact]
    public async Task Rollup_disabled_after_startup_check_performs_no_refresh()
    {
        Mock<IOptionsMonitor<InternalCrossTenantAnalyticsOptions>> options = new();
        int reads = 0;
        options.Setup(o => o.CurrentValue)
            .Returns(() => new InternalCrossTenantAnalyticsOptions { RollupJobEnabled = ++reads == 1 });

        Mock<IInternalCrossTenantAnalyticsService> analytics = new();
        ServiceCollection services = new();
        services.AddSingleton(analytics.Object);
        await using ServiceProvider provider = services.BuildServiceProvider();

        using InternalCrossTenantRollupHostedService worker = new(
            provider, CreateCoordinator(), options.Object, NullLogger<InternalCrossTenantRollupHostedService>.Instance);
        await worker.StartAsync(CancellationToken.None);
        await worker.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(5));

        analytics.Verify(a => a.RefreshDailyRollupsAsync(It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Outbox_snapshot_is_published_when_optional_trial_count_is_absent_or_fails(bool trialFails)
    {
        using CancellationTokenSource cancellation = new();
        Mock<IOutboxOperationalMetricsReader> outbox = new();
        outbox.Setup(r => r.ReadSnapshotAsync(cancellation.Token))
            .ReturnsAsync(new OutboxOperationalMetricsSnapshot
            {
                AuthorityPipelineWorkPending = 137,
                AuthorityPipelineWorkOldestPendingAgeSeconds = 605
            });
        Mock<ITrialFunnelOperationalMetricsReader> trials = new();
        if (trialFails)
        {
            trials.Setup(r => r.CountActiveSelfServiceTrialsAsync(cancellation.Token))
                .ThrowsAsync(new InvalidOperationException("trial metrics unavailable"));
        }

        ServiceCollection services = new();
        services.AddSingleton(outbox.Object);
        if (trialFails)
            services.AddSingleton(trials.Object);
        await using ServiceProvider provider = services.BuildServiceProvider();
        using OutboxOperationalMetricsHostedService worker = new(
            provider.GetRequiredService<IServiceScopeFactory>(),
            CreateCoordinator(),
            NullLogger<OutboxOperationalMetricsHostedService>.Instance);

        OutboxDepthGaugeValues original = ArchLucidInstrumentation.OutboxDepthGauges.Current;
        ArchLucidInstrumentation.OutboxDepthGauges.Publish(default);
        try
        {
            if (trialFails)
                await Assert.ThrowsAsync<InvalidOperationException>(() => worker.CollectOnceAsync(cancellation.Token));
            else
                await worker.CollectOnceAsync(cancellation.Token);

            OutboxDepthGaugeValues snapshot = ArchLucidInstrumentation.OutboxDepthGauges.Current;
            Assert.Equal(137L, snapshot.AuthorityPipelineWorkPending);
            Assert.Equal(605d, snapshot.AuthorityPipelineWorkOldestPendingAgeSeconds);
        }
        finally
        {
            ArchLucidInstrumentation.OutboxDepthGauges.Publish(in original);
        }

        trials.Verify(
            r => r.CountActiveSelfServiceTrialsAsync(cancellation.Token),
            trialFails ? Times.Once() : Times.Never());
    }

    private static HostLeaderElectionCoordinator CreateCoordinator()
    {
        Mock<IOptionsMonitor<HostLeaderElectionOptions>> options = new();
        options.Setup(o => o.CurrentValue).Returns(new HostLeaderElectionOptions { Enabled = false });

        return new HostLeaderElectionCoordinator(
            options.Object,
            Mock.Of<IHostLeaderLeaseRepository>(),
            HostInstanceIdentifier.ForTests("background-collector-regression"),
            NullLogger<HostLeaderElectionCoordinator>.Instance);
    }
}
