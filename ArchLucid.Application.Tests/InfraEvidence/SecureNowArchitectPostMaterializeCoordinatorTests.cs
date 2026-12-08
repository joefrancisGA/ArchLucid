using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Resilience;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using ArchLucid.Core.Configuration;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SecureNowArchitectPostMaterializeCoordinatorTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    private static readonly Guid SnapshotId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid PriorSnapshotId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    private const string SubscriptionId = "11111111-1111-1111-1111-111111111111";

    [Fact]
    public async Task OnSnapshotMaterializedAsync_incremental_mode_skips_full_path_engines()
    {
        Mock<IPrivilegePathEngine> privilegePathEngine = new();
        Mock<IIntendedReachabilityEngine> reachabilityEngine = new();
        Mock<IToxicCombinationEngine> toxicEngine = new();
        Mock<ICapabilityToFlowEngine> capabilityEngine = new();
        Mock<ISharedControlBlastRadiusEngine> sharedEngine = new();
        Mock<IFourRealityDriftEngine> driftEngine = new();
        Mock<IPathRankingEngine> rankingEngine = new();
        Mock<ICutPointAnalysisEngine> cutPointEngine = new();
        Mock<ISecureNowArchitectNeighborhoodRunner> neighborhoodRunner = new();

        SetupSuccessfulEngine(driftEngine);
        SetupSuccessfulRankingEngine(rankingEngine);
        SetupSuccessfulCutPointEngine(cutPointEngine);

        neighborhoodRunner
            .Setup(runner => runner.CarryForwardAllAsync(
                Scope,
                PriorSnapshotId,
                SnapshotId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        AzureInventorySnapshotPostMaterializeCoordinator sut = CreateCoordinator(
            fullRecompute: false,
            hasPrior: true,
            emptyDiff: true,
            diffWasExisting: false,
            diffSucceeded: true,
            privilegePathEngine,
            reachabilityEngine,
            toxicEngine,
            capabilityEngine,
            sharedEngine,
            driftEngine,
            rankingEngine,
            cutPointEngine,
            neighborhoodRunner);

        await sut.OnSnapshotMaterializedAsync(Scope, SnapshotId, SubscriptionId, CancellationToken.None);

        privilegePathEngine.Verify(
            engine => engine.RunAsync(
                Scope,
                SnapshotId,
                SecureNowArchitectConstants.SystemActorId,
                It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>()),
            Times.Never);

        driftEngine.Verify(
            engine => engine.RunAsync(
                Scope,
                SnapshotId,
                SecureNowArchitectConstants.SystemActorId,
                It.IsAny<CancellationToken>()),
            Times.Once);

        neighborhoodRunner.Verify(
            runner => runner.CarryForwardAllAsync(Scope, PriorSnapshotId, SnapshotId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task OnSnapshotMaterializedAsync_when_empty_diff_already_persisted_still_carries_forward_neighborhoods()
    {
        Mock<IPrivilegePathEngine> privilegePathEngine = new();
        Mock<IIntendedReachabilityEngine> reachabilityEngine = new();
        Mock<IToxicCombinationEngine> toxicEngine = new();
        Mock<ICapabilityToFlowEngine> capabilityEngine = new();
        Mock<ISharedControlBlastRadiusEngine> sharedEngine = new();
        Mock<IFourRealityDriftEngine> driftEngine = new();
        Mock<IPathRankingEngine> rankingEngine = new();
        Mock<ICutPointAnalysisEngine> cutPointEngine = new();
        Mock<ISecureNowArchitectNeighborhoodRunner> neighborhoodRunner = new();

        SetupSuccessfulEngine(driftEngine);
        SetupSuccessfulRankingEngine(rankingEngine);
        SetupSuccessfulCutPointEngine(cutPointEngine);

        neighborhoodRunner
            .Setup(runner => runner.CarryForwardAllAsync(
                Scope,
                PriorSnapshotId,
                SnapshotId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        AzureInventorySnapshotPostMaterializeCoordinator sut = CreateCoordinator(
            fullRecompute: false,
            hasPrior: true,
            emptyDiff: true,
            diffWasExisting: true,
            diffSucceeded: true,
            privilegePathEngine,
            reachabilityEngine,
            toxicEngine,
            capabilityEngine,
            sharedEngine,
            driftEngine,
            rankingEngine,
            cutPointEngine,
            neighborhoodRunner);

        await sut.OnSnapshotMaterializedAsync(Scope, SnapshotId, SubscriptionId, CancellationToken.None);

        neighborhoodRunner.Verify(
            runner => runner.CarryForwardAllAsync(Scope, PriorSnapshotId, SnapshotId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task OnSnapshotMaterializedAsync_when_prior_snapshot_id_is_empty_guid_runs_full_securenow_pipeline()
    {
        Mock<IPrivilegePathEngine> privilegePathEngine = new();
        Mock<IIntendedReachabilityEngine> reachabilityEngine = new();
        Mock<IToxicCombinationEngine> toxicEngine = new();
        Mock<ICapabilityToFlowEngine> capabilityEngine = new();
        Mock<ISharedControlBlastRadiusEngine> sharedEngine = new();
        Mock<IFourRealityDriftEngine> driftEngine = new();
        Mock<IPathRankingEngine> rankingEngine = new();
        Mock<ICutPointAnalysisEngine> cutPointEngine = new();
        Mock<ISecureNowArchitectNeighborhoodRunner> neighborhoodRunner = new();

        SetupSuccessfulEngine(privilegePathEngine);
        SetupSuccessfulEngine(reachabilityEngine);
        SetupSuccessfulEngine(toxicEngine);
        SetupSuccessfulEngine(capabilityEngine);
        SetupSuccessfulEngine(sharedEngine);
        SetupSuccessfulEngine(driftEngine);
        SetupSuccessfulRankingEngine(rankingEngine);
        SetupSuccessfulCutPointEngine(cutPointEngine);

        Mock<IAzureInventorySnapshotRepository> snapshotRepository = new();
        snapshotRepository
            .Setup(repository => repository.TryGetPriorMaterializedSnapshotIdAsync(
                Scope,
                SubscriptionId,
                SnapshotId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Guid.Empty);

        Mock<IAzureInventoryDiffService> diffService = new();

        IOptions<SecureNowArchitectNeighborhoodOptions> options = Options.Create(
            new SecureNowArchitectNeighborhoodOptions { FullRecompute = false });

        AzureInventorySnapshotPostMaterializeCoordinator sut = new(
            snapshotRepository.Object,
            diffService.Object,
            options,
            neighborhoodRunner.Object,
            privilegePathEngine.Object,
            reachabilityEngine.Object,
            toxicEngine.Object,
            capabilityEngine.Object,
            sharedEngine.Object,
            driftEngine.Object,
            rankingEngine.Object,
            cutPointEngine.Object,
            Mock.Of<ISecurityEvidencePathRoutingSyncService>());

        await sut.OnSnapshotMaterializedAsync(Scope, SnapshotId, SubscriptionId, CancellationToken.None);

        privilegePathEngine.Verify(
            engine => engine.RunAsync(
                Scope,
                SnapshotId,
                SecureNowArchitectConstants.SystemActorId,
                It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>()),
            Times.Once);

        diffService.Verify(
            service => service.ComputeAndPersistDiffAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task OnSnapshotMaterializedAsync_when_diff_computation_fails_runs_full_securenow_pipeline()
    {
        Mock<IPrivilegePathEngine> privilegePathEngine = new();
        Mock<IIntendedReachabilityEngine> reachabilityEngine = new();
        Mock<IToxicCombinationEngine> toxicEngine = new();
        Mock<ICapabilityToFlowEngine> capabilityEngine = new();
        Mock<ISharedControlBlastRadiusEngine> sharedEngine = new();
        Mock<IFourRealityDriftEngine> driftEngine = new();
        Mock<IPathRankingEngine> rankingEngine = new();
        Mock<ICutPointAnalysisEngine> cutPointEngine = new();
        Mock<ISecureNowArchitectNeighborhoodRunner> neighborhoodRunner = new();

        SetupSuccessfulEngine(privilegePathEngine);
        SetupSuccessfulEngine(reachabilityEngine);
        SetupSuccessfulEngine(toxicEngine);
        SetupSuccessfulEngine(capabilityEngine);
        SetupSuccessfulEngine(sharedEngine);
        SetupSuccessfulEngine(driftEngine);
        SetupSuccessfulRankingEngine(rankingEngine);
        SetupSuccessfulCutPointEngine(cutPointEngine);

        AzureInventorySnapshotPostMaterializeCoordinator sut = CreateCoordinator(
            fullRecompute: false,
            hasPrior: true,
            emptyDiff: false,
            diffWasExisting: false,
            diffSucceeded: false,
            privilegePathEngine,
            reachabilityEngine,
            toxicEngine,
            capabilityEngine,
            sharedEngine,
            driftEngine,
            rankingEngine,
            cutPointEngine,
            neighborhoodRunner);

        await sut.OnSnapshotMaterializedAsync(Scope, SnapshotId, SubscriptionId, CancellationToken.None);

        privilegePathEngine.Verify(
            engine => engine.RunAsync(
                Scope,
                SnapshotId,
                SecureNowArchitectConstants.SystemActorId,
                It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>()),
            Times.Once);
    }

    [Fact]
    public async Task OnSnapshotMaterializedAsync_when_diff_consumer_fan_out_fails_runs_full_securenow_pipeline()
    {
        Mock<IPrivilegePathEngine> privilegePathEngine = new();
        Mock<IIntendedReachabilityEngine> reachabilityEngine = new();
        Mock<IToxicCombinationEngine> toxicEngine = new();
        Mock<ICapabilityToFlowEngine> capabilityEngine = new();
        Mock<ISharedControlBlastRadiusEngine> sharedEngine = new();
        Mock<IFourRealityDriftEngine> driftEngine = new();
        Mock<IPathRankingEngine> rankingEngine = new();
        Mock<ICutPointAnalysisEngine> cutPointEngine = new();
        Mock<ISecureNowArchitectNeighborhoodRunner> neighborhoodRunner = new();

        SetupSuccessfulEngine(privilegePathEngine);
        SetupSuccessfulEngine(reachabilityEngine);
        SetupSuccessfulEngine(toxicEngine);
        SetupSuccessfulEngine(capabilityEngine);
        SetupSuccessfulEngine(sharedEngine);
        SetupSuccessfulEngine(driftEngine);
        SetupSuccessfulRankingEngine(rankingEngine);
        SetupSuccessfulCutPointEngine(cutPointEngine);

        AzureInventorySnapshotPostMaterializeCoordinator sut = CreateCoordinator(
            fullRecompute: false,
            hasPrior: true,
            emptyDiff: false,
            diffWasExisting: false,
            diffSucceeded: true,
            privilegePathEngine,
            reachabilityEngine,
            toxicEngine,
            capabilityEngine,
            sharedEngine,
            driftEngine,
            rankingEngine,
            cutPointEngine,
            neighborhoodRunner,
            consumerFanOutSucceeded: false);

        await sut.OnSnapshotMaterializedAsync(Scope, SnapshotId, SubscriptionId, CancellationToken.None);

        privilegePathEngine.Verify(
            engine => engine.RunAsync(
                Scope,
                SnapshotId,
                SecureNowArchitectConstants.SystemActorId,
                It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>()),
            Times.Once);
    }

    [Fact]
    public async Task OnSnapshotMaterializedAsync_when_subscription_id_missing_skips_diff_compute_and_runs_full_pipeline()
    {
        Mock<IAzureInventoryDiffService> diffService = new();
        Mock<IPrivilegePathEngine> privilegePathEngine = new();
        Mock<IIntendedReachabilityEngine> reachabilityEngine = new();
        Mock<IToxicCombinationEngine> toxicEngine = new();
        Mock<ICapabilityToFlowEngine> capabilityEngine = new();
        Mock<ISharedControlBlastRadiusEngine> sharedEngine = new();
        Mock<IFourRealityDriftEngine> driftEngine = new();
        Mock<IPathRankingEngine> rankingEngine = new();
        Mock<ICutPointAnalysisEngine> cutPointEngine = new();
        Mock<ISecureNowArchitectNeighborhoodRunner> neighborhoodRunner = new();

        SetupSuccessfulEngine(privilegePathEngine);

        SetupSuccessfulEngine(reachabilityEngine);
        SetupSuccessfulEngine(toxicEngine);
        SetupSuccessfulEngine(capabilityEngine);
        SetupSuccessfulEngine(sharedEngine);
        SetupSuccessfulEngine(driftEngine);
        SetupSuccessfulRankingEngine(rankingEngine);
        SetupSuccessfulCutPointEngine(cutPointEngine);

        AzureInventorySnapshotPostMaterializeCoordinator sut = new(
            Mock.Of<IAzureInventorySnapshotRepository>(),
            diffService.Object,
            Options.Create(new SecureNowArchitectNeighborhoodOptions { FullRecompute = false }),
            neighborhoodRunner.Object,
            privilegePathEngine.Object,
            reachabilityEngine.Object,
            toxicEngine.Object,
            capabilityEngine.Object,
            sharedEngine.Object,
            driftEngine.Object,
            rankingEngine.Object,
            cutPointEngine.Object,
            Mock.Of<ISecurityEvidencePathRoutingSyncService>());

        await sut.OnSnapshotMaterializedAsync(Scope, SnapshotId, subscriptionId: null, CancellationToken.None);

        diffService.Verify(
            service => service.ComputeAndPersistDiffAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        privilegePathEngine.Verify(
            engine => engine.RunAsync(
                Scope,
                SnapshotId,
                SecureNowArchitectConstants.SystemActorId,
                It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>()),
            Times.Once);
    }

    [Fact]
    public async Task OnSnapshotMaterializedAsync_full_recompute_runs_all_engines()
    {
        Mock<IPrivilegePathEngine> privilegePathEngine = new();
        Mock<IIntendedReachabilityEngine> reachabilityEngine = new();
        Mock<IToxicCombinationEngine> toxicEngine = new();
        Mock<ICapabilityToFlowEngine> capabilityEngine = new();
        Mock<ISharedControlBlastRadiusEngine> sharedEngine = new();
        Mock<IFourRealityDriftEngine> driftEngine = new();
        Mock<IPathRankingEngine> rankingEngine = new();
        Mock<ICutPointAnalysisEngine> cutPointEngine = new();
        Mock<ISecureNowArchitectNeighborhoodRunner> neighborhoodRunner = new();

        SetupSuccessfulEngine(privilegePathEngine);
        SetupSuccessfulEngine(reachabilityEngine);
        SetupSuccessfulEngine(toxicEngine);
        SetupSuccessfulEngine(capabilityEngine);
        SetupSuccessfulEngine(sharedEngine);
        SetupSuccessfulEngine(driftEngine);
        SetupSuccessfulRankingEngine(rankingEngine);
        SetupSuccessfulCutPointEngine(cutPointEngine);

        AzureInventorySnapshotPostMaterializeCoordinator sut = CreateCoordinator(
            fullRecompute: true,
            hasPrior: true,
            emptyDiff: false,
            diffWasExisting: false,
            diffSucceeded: true,
            privilegePathEngine,
            reachabilityEngine,
            toxicEngine,
            capabilityEngine,
            sharedEngine,
            driftEngine,
            rankingEngine,
            cutPointEngine,
            neighborhoodRunner);

        await sut.OnSnapshotMaterializedAsync(Scope, SnapshotId, SubscriptionId, CancellationToken.None);

        privilegePathEngine.Verify(
            engine => engine.RunAsync(
                Scope,
                SnapshotId,
                SecureNowArchitectConstants.SystemActorId,
                It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>()),
            Times.Once);

        capabilityEngine.Verify(
            engine => engine.RunAsync(
                Scope,
                SnapshotId,
                SecureNowArchitectConstants.SystemActorId,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task OnSnapshotMaterializedAsync_runs_cut_points_only_after_successful_ranking(
        bool fullRecompute,
        bool rankingSucceeded)
    {
        Mock<IPathRankingEngine> ranking = new();
        ranking
            .Setup(engine => engine.RunAsync(Scope, SnapshotId, SecureNowArchitectConstants.SystemActorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PathRankingEngineResult { Succeeded = rankingSucceeded });
        Mock<ICutPointAnalysisEngine> cutPoints = new();
        Mock<IPrivilegePathEngine> privilege = new();
        Mock<IIntendedReachabilityEngine> reachability = new();
        Mock<IToxicCombinationEngine> toxic = new();
        Mock<ICapabilityToFlowEngine> capability = new();
        Mock<ISharedControlBlastRadiusEngine> shared = new();
        Mock<IFourRealityDriftEngine> drift = new();
        SetupSuccessfulEngine(privilege);
        SetupSuccessfulEngine(reachability);
        SetupSuccessfulEngine(toxic);
        SetupSuccessfulEngine(capability);
        SetupSuccessfulEngine(shared);
        SetupSuccessfulEngine(drift);
        SetupSuccessfulCutPointEngine(cutPoints);

        AzureInventorySnapshotPostMaterializeCoordinator sut = CreateCoordinator(
            fullRecompute, hasPrior: true, emptyDiff: false, diffWasExisting: false, diffSucceeded: true,
            privilege, reachability, toxic, capability, shared, drift, ranking, cutPoints,
            new Mock<ISecureNowArchitectNeighborhoodRunner>());

        if (rankingSucceeded)
        {
            await sut.OnSnapshotMaterializedAsync(Scope, SnapshotId, SubscriptionId);
        }
        else
        {
            AnalysisStageExecutionException failure = await Assert.ThrowsAsync<AnalysisStageExecutionException>(() =>
                sut.OnSnapshotMaterializedAsync(Scope, SnapshotId, SubscriptionId));
            Assert.Equal(AnalysisStageOutcome.Failed, failure.Outcome);
        }

        ranking.Verify(engine => engine.RunAsync(
            Scope, SnapshotId, SecureNowArchitectConstants.SystemActorId, It.IsAny<CancellationToken>()), Times.Once);
        cutPoints.Verify(engine => engine.RunAsync(
            Scope, SnapshotId, SecureNowArchitectConstants.SystemActorId, It.IsAny<CancellationToken>()),
            rankingSucceeded ? Times.Once() : Times.Never());
    }

    [Fact]
    public async Task Privilege_stage_timeout_preserves_independent_outputs_and_blocks_dependents()
    {
        FakeTimeProvider clock = new();
        Mock<IPrivilegePathEngine> privilege = new();
        privilege.Setup(engine => engine.RunAsync(Scope, SnapshotId, SecureNowArchitectConstants.SystemActorId,
                It.IsAny<CancellationToken>(), It.IsAny<SecureNowArchitectEngineRunScope?>()))
            .ReturnsAsync(() =>
            {
                clock.Advance(TimeSpan.FromSeconds(1));

                return new PrivilegePathEngineResult { Succeeded = true };
            });
        Mock<IIntendedReachabilityEngine> reachability = new();
        Mock<IToxicCombinationEngine> toxic = new();
        Mock<ICapabilityToFlowEngine> capability = new();
        Mock<ISharedControlBlastRadiusEngine> shared = new();
        Mock<IFourRealityDriftEngine> drift = new();
        Mock<IPathRankingEngine> ranking = new();
        SetupSuccessfulEngine(reachability);
        SetupSuccessfulEngine(capability);
        SetupSuccessfulEngine(shared);

        AnalysisStageExecutionOptions options = new() { StageTimeoutSeconds = { ["securenow.privilege"] = 1 } };
        AzureInventorySnapshotPostMaterializeCoordinator sut = CreateCoordinator(
            fullRecompute: true, hasPrior: false, emptyDiff: true, diffWasExisting: false, diffSucceeded: true,
            privilege, reachability, toxic, capability, shared, drift, ranking, new Mock<ICutPointAnalysisEngine>(),
            new Mock<ISecureNowArchitectNeighborhoodRunner>(), executionOptions: options, clock: clock);

        AnalysisStageExecutionException failure = await Assert.ThrowsAsync<AnalysisStageExecutionException>(() =>
            sut.OnSnapshotMaterializedAsync(Scope, SnapshotId, SubscriptionId));
        Assert.Equal(AnalysisStageOutcome.TimedOut, failure.Outcome);
        Assert.Equal("securenow.privilege", failure.Stage);
        Assert.Single(reachability.Invocations);
        Assert.Single(capability.Invocations);
        Assert.Single(shared.Invocations);
        Assert.Empty(toxic.Invocations);
        Assert.Empty(drift.Invocations);
        Assert.Empty(ranking.Invocations);
    }

    [Theory]
    [InlineData("retry")]
    [InlineData("permanent")]
    [InlineData("cancel")]
    public async Task Coordinator_prior_snapshot_read_honors_retry_and_caller_cancellation(string scenario)
    {
        FakeTimeProvider clock = new();
        using CancellationTokenSource caller = new();
        var failure = new InvalidOperationException("Synthetic repository read failure.");
        var privilege = new Mock<IPrivilegePathEngine>();
        var reachability = new Mock<IIntendedReachabilityEngine>();
        var toxic = new Mock<IToxicCombinationEngine>();
        var capability = new Mock<ICapabilityToFlowEngine>();
        var shared = new Mock<ISharedControlBlastRadiusEngine>();
        var drift = new Mock<IFourRealityDriftEngine>();
        var ranking = new Mock<IPathRankingEngine>();
        var cuts = new Mock<ICutPointAnalysisEngine>();
        SetupSuccessfulEngine(privilege);
        SetupSuccessfulEngine(reachability);
        SetupSuccessfulEngine(toxic);
        SetupSuccessfulEngine(capability);
        SetupSuccessfulEngine(shared);
        SetupSuccessfulEngine(drift);
        SetupSuccessfulRankingEngine(ranking);
        SetupSuccessfulCutPointEngine(cuts);
        int reads = 0;
        var coordinator = CreateCoordinator(true, false, true, false, true, privilege, reachability, toxic,
            capability, shared, drift, ranking, cuts, new Mock<ISecureNowArchitectNeighborhoodRunner>(),
            clock: clock, readPrior: _ =>
            {
                if (++reads > 1)
                    return Task.FromResult<Guid?>(null);

                return Task.FromException<Guid?>(scenario == "permanent" ? failure
                    : new ReplaySafeAnalysisReadException(failure, TimeSpan.FromSeconds(3)));
            });

        Task analysis = coordinator.OnSnapshotMaterializedAsync(Scope, SnapshotId, SubscriptionId, caller.Token);
        Assert.Equal(1, reads);
        if (scenario == "retry")
        {
            clock.Advance(TimeSpan.FromMilliseconds(2999));
            Assert.False(analysis.IsCompleted);
            Assert.Equal(1, reads);
            clock.Advance(TimeSpan.FromMilliseconds(1));
            await analysis;
            Assert.Equal(2, reads);
            Assert.Single(privilege.Invocations);
            Assert.Single(ranking.Invocations);
            return;
        }

        if (scenario == "cancel")
        {
            caller.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => analysis);
        }
        else
        {
            Assert.Same(failure, await Record.ExceptionAsync(() => analysis));
        }
        Assert.Equal(1, reads);
        Assert.Empty(privilege.Invocations);
        Assert.Empty(ranking.Invocations);
    }

    [Fact]
    public async Task Cancellation_after_independent_work_does_not_replay_it_or_publish_cut_points()
    {
        using CancellationTokenSource caller = new();
        var privilege = new Mock<IPrivilegePathEngine>();
        var reachability = new Mock<IIntendedReachabilityEngine>();
        var toxic = new Mock<IToxicCombinationEngine>();
        var capability = new Mock<ICapabilityToFlowEngine>();
        var shared = new Mock<ISharedControlBlastRadiusEngine>();
        var drift = new Mock<IFourRealityDriftEngine>();
        var ranking = new Mock<IPathRankingEngine>();
        var cuts = new Mock<ICutPointAnalysisEngine>();
        SetupSuccessfulEngine(privilege);
        SetupSuccessfulEngine(reachability);
        SetupSuccessfulEngine(toxic);
        SetupSuccessfulEngine(capability);
        SetupSuccessfulEngine(shared);
        SetupSuccessfulEngine(drift);
        ranking.Setup(engine => engine.RunAsync(Scope, SnapshotId, SecureNowArchitectConstants.SystemActorId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                Assert.Single(privilege.Invocations);
                Assert.Single(reachability.Invocations);
                Assert.Single(capability.Invocations);
                Assert.Single(shared.Invocations);
                caller.Cancel();
                return new PathRankingEngineResult { Succeeded = true };
            });

        var coordinator = CreateCoordinator(true, false, true, false, true, privilege, reachability, toxic,
            capability, shared, drift, ranking, cuts, new Mock<ISecureNowArchitectNeighborhoodRunner>());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            coordinator.OnSnapshotMaterializedAsync(Scope, SnapshotId, SubscriptionId, caller.Token));
        Assert.Single(privilege.Invocations);
        Assert.Single(reachability.Invocations);
        Assert.Single(capability.Invocations);
        Assert.Single(shared.Invocations);
        Assert.Empty(cuts.Invocations);
    }

    private static AzureInventorySnapshotPostMaterializeCoordinator CreateCoordinator(
        bool fullRecompute,
        bool hasPrior,
        bool emptyDiff,
        bool diffWasExisting,
        bool diffSucceeded,
        Mock<IPrivilegePathEngine> privilegePathEngine,
        Mock<IIntendedReachabilityEngine> reachabilityEngine,
        Mock<IToxicCombinationEngine> toxicEngine,
        Mock<ICapabilityToFlowEngine> capabilityEngine,
        Mock<ISharedControlBlastRadiusEngine> sharedEngine,
        Mock<IFourRealityDriftEngine> driftEngine,
        Mock<IPathRankingEngine> rankingEngine,
        Mock<ICutPointAnalysisEngine> cutPointEngine,
        Mock<ISecureNowArchitectNeighborhoodRunner> neighborhoodRunner,
        bool consumerFanOutSucceeded = true,
        AnalysisStageExecutionOptions? executionOptions = null,
        TimeProvider? clock = null,
        Func<CancellationToken, Task<Guid?>>? readPrior = null)
    {
        Mock<IAzureInventorySnapshotRepository> snapshotRepository = new();

        if (readPrior is not null)
        {
            snapshotRepository.Setup(repository => repository.TryGetPriorMaterializedSnapshotIdAsync(
                Scope, SubscriptionId, SnapshotId, It.IsAny<CancellationToken>())).Returns(
                    (ScopeContext _, string _, Guid _, CancellationToken token) => readPrior(token));
        }
        else if (hasPrior)
        {
            snapshotRepository
                .Setup(repository => repository.TryGetPriorMaterializedSnapshotIdAsync(
                    Scope,
                    SubscriptionId,
                    SnapshotId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(PriorSnapshotId);
        }

        Mock<IAzureInventoryDiffService> diffService = new();

        if (hasPrior)
        {
            diffService
                .Setup(service => service.ComputeAndPersistDiffAsync(
                    Scope,
                    PriorSnapshotId,
                    SnapshotId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AzureInventoryDiffComputeResult
                {
                    Succeeded = diffSucceeded,
                    DiffId = Guid.NewGuid(),
                    Changes = emptyDiff ? [] : [new AzureInventoryChangeRecord()],
                    WasExisting = diffWasExisting,
                    ErrorMessage = diffSucceeded ? null : "diff failed",
                    ConsumerFanOutSucceeded = consumerFanOutSucceeded,
                });
        }

        IOptions<SecureNowArchitectNeighborhoodOptions> options = Options.Create(
            new SecureNowArchitectNeighborhoodOptions { FullRecompute = fullRecompute });

        Mock<IOptionsMonitor<AnalysisStageExecutionOptions>> budgetOptions = new();
        budgetOptions.SetupGet(monitor => monitor.CurrentValue).Returns(executionOptions ?? new AnalysisStageExecutionOptions());

        return new AzureInventorySnapshotPostMaterializeCoordinator(
            snapshotRepository.Object,
            diffService.Object,
            options,
            neighborhoodRunner.Object,
            privilegePathEngine.Object,
            reachabilityEngine.Object,
            toxicEngine.Object,
            capabilityEngine.Object,
            sharedEngine.Object,
            driftEngine.Object,
            rankingEngine.Object,
            cutPointEngine.Object,
            Mock.Of<ISecurityEvidencePathRoutingSyncService>(), budgetOptions.Object, clock);
    }

    private static void SetupSuccessfulEngine(Mock<IPrivilegePathEngine> engine) =>
        engine.Setup(item => item.RunAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>()))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });

    private static void SetupSuccessfulEngine(Mock<IIntendedReachabilityEngine> engine) =>
        engine.Setup(item => item.RunAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>()))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });

    private static void SetupSuccessfulEngine(Mock<IToxicCombinationEngine> engine) =>
        engine.Setup(item => item.RunAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>()))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });

    private static void SetupSuccessfulEngine(Mock<ICapabilityToFlowEngine> engine) =>
        engine.Setup(item => item.RunAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>()))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });

    private static void SetupSuccessfulEngine(Mock<ISharedControlBlastRadiusEngine> engine) =>
        engine.Setup(item => item.RunAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });

    private static void SetupSuccessfulEngine(Mock<IFourRealityDriftEngine> engine) =>
        engine.Setup(item => item.RunAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });

    private static void SetupSuccessfulRankingEngine(Mock<IPathRankingEngine> engine) =>
        engine.Setup(item => item.RunAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PathRankingEngineResult { Succeeded = true });

    private static void SetupSuccessfulCutPointEngine(Mock<ICutPointAnalysisEngine> engine) =>
        engine.Setup(item => item.RunAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CutPointAnalysisEngineResult { Succeeded = true });
}
