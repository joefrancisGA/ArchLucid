using System.Collections.Concurrent;
using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Application.InfraEvidence.SecurityAssetAssertions;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using FluentAssertions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

/// <summary>
/// Proves a resumed SecureNow analysis cannot mix durable evidence from a newer sibling snapshot.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SecureNowResumedAnalysisSnapshotEvidenceTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    private static readonly Guid SnapshotA = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid SnapshotB = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    private static readonly Guid Subscription = Guid.Parse("11111111-1111-1111-1111-111111111111");

    internal const string MarkerAPathTerminal =
        "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/snapshot-a-marker";

    internal const string MarkerBOnlyPathTerminal =
        "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/snapshot-b-only-marker";

    private static readonly byte[] ContentHashA = Enumerable.Repeat((byte)0xAA, 32).ToArray();
    private static readonly byte[] ContentHashB = Enumerable.Repeat((byte)0xBB, 32).ToArray();

    [Fact]
    public async Task Resumed_analysis_cannot_mix_evidence_from_a_newer_sibling_snapshot()
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));
        int rankingRunsForA = 0;
        TwoSnapshotRecoveryFixture fixture = await TwoSnapshotRecoveryFixture.CreateAsync(
            clock,
            interruptSnapshotARankingOnAttempt: 1,
            rankingRunsForA: () => Interlocked.Increment(ref rankingRunsForA));

        await Assert.ThrowsAsync<AnalysisRecoveryLeaseLostException>(() =>
            fixture.Coordinator.OnSnapshotMaterializedAsync(Scope, SnapshotA, Subscription.ToString("D"), CancellationToken.None));
        rankingRunsForA.Should().Be(1);

        await fixture.Coordinator.OnSnapshotMaterializedAsync(Scope, SnapshotB, Subscription.ToString("D"), CancellationToken.None);
        fixture.PathStore.ContainsMarker(SnapshotB, MarkerBOnlyPathTerminal).Should().BeTrue();
        fixture.PathStore.ContainsMarker(SnapshotA, MarkerBOnlyPathTerminal).Should().BeFalse();

        SecureNowAnalysisRecoveryJob jobA = fixture.RequireJobA();
        await fixture.Coordinator.ResumeJobAsync(jobA, CancellationToken.None);
        rankingRunsForA.Should().Be(2);

        SecurityEvidencePathReportResponse? report = await fixture.ReportQuery.TryGetReportAsync(Scope, SnapshotA);
        report.Should().NotBeNull();
        report!.SnapshotId.Should().Be(SnapshotA);
        report.AnalysisCoverage.Should().NotBeNull();
        report.AnalysisCoverage!.ReasonCodes.Should().NotContain("stale_inventory_binding");
        report.AnalysisCoverage.ReasonCodes.Should().NotContain("stale_path_outputs");
        report.AnalysisCoverage.Recovery.Should().BeOneOf("recovered", "completed");

        report.VulnerableAttackPaths.Should().NotBeEmpty();
        report.VulnerableAttackPaths.Select(path => path.PathId).Should().OnlyHaveUniqueItems();
        fixture.PathStore.AllPathsForSnapshot(SnapshotA).Select(path => path.Path.PathId)
            .Should().Contain(report.VulnerableAttackPaths.Select(path => path.PathId));

        IReadOnlyList<SecurityEvidencePathRankRecord> ranksA = fixture.PathStore.RanksForSnapshot(SnapshotA);
        ranksA.Should().NotBeEmpty();
        ranksA.Should().OnlyContain(rank => rank.SnapshotId == SnapshotA);
        report.VulnerableAttackPaths.Select(path => path.RankOrder).Should().OnlyContain(order => order > 0);

        string serialized = JsonSerializer.Serialize(report);
        serialized.Should().NotContain(MarkerBOnlyPathTerminal);
        fixture.PathStore.ContainsMarker(SnapshotA, MarkerAPathTerminal).Should().BeTrue();
        fixture.PathStore.ContainsMarker(SnapshotA, MarkerBOnlyPathTerminal).Should().BeFalse();
        SecureNowAnalysisRecoveryJob completedJobA = fixture.RequireJobA();
        completedJobA.Outcome.Should().Be(AnalysisStageOutcome.Succeeded);
        completedJobA.SnapshotId.Should().Be(SnapshotA);
    }

    [Fact]
    public async Task Resumed_analysis_withholds_verified_coverage_when_A_path_witness_missing_never_falls_back_to_B()
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 10, 13, 0, 0, TimeSpan.Zero));
        TwoSnapshotRecoveryFixture fixture = await TwoSnapshotRecoveryFixture.CreateAsync(clock, interruptSnapshotARankingOnAttempt: 1);

        await Assert.ThrowsAsync<AnalysisRecoveryLeaseLostException>(() =>
            fixture.Coordinator.OnSnapshotMaterializedAsync(Scope, SnapshotA, Subscription.ToString("D"), CancellationToken.None));
        await fixture.Coordinator.OnSnapshotMaterializedAsync(Scope, SnapshotB, Subscription.ToString("D"), CancellationToken.None);
        fixture.PathStore.ClearSnapshot(SnapshotA);

        SecureNowAnalysisRecoveryJob jobA = fixture.RequireJobA();
        await fixture.Coordinator.ResumeJobAsync(jobA, CancellationToken.None);

        SecurityEvidencePathReportResponse? report = await fixture.ReportQuery.TryGetReportAsync(Scope, SnapshotA);
        report.Should().NotBeNull();
        report!.SnapshotId.Should().Be(SnapshotA);
        report.AnalysisCoverage!.CanAssertAbsence.Should().BeFalse();
        report.AnalysisCoverage.State.Should().NotBe("complete");
        report.VulnerableAttackPaths.Should().BeEmpty();
        JsonSerializer.Serialize(report).Should().NotContain(MarkerBOnlyPathTerminal);
    }

    private sealed class TwoSnapshotRecoveryFixture
    {
        private readonly InMemorySecureNowAnalysisRecoveryJobs _jobs;

        internal AzureInventorySnapshotPostMaterializeCoordinator Coordinator { get; }
        internal SecurityEvidencePathReportQueryService ReportQuery { get; }
        internal InMemoryEvidenceStores PathStore { get; }

        private TwoSnapshotRecoveryFixture(
            AzureInventorySnapshotPostMaterializeCoordinator coordinator,
            SecurityEvidencePathReportQueryService reportQuery,
            InMemorySecureNowAnalysisRecoveryJobs jobs,
            InMemoryEvidenceStores pathStore)
        {
            Coordinator = coordinator;
            ReportQuery = reportQuery;
            _jobs = jobs;
            PathStore = pathStore;
        }

        internal SecureNowAnalysisRecoveryJob RequireJobA()
        {
            SecureNowAnalysisRecoveryJob? job = _jobs.TryGet(SnapshotA);
            job.Should().NotBeNull();
            return job!;
        }

        internal static async Task<TwoSnapshotRecoveryFixture> CreateAsync(
            FakeTimeProvider clock,
            int? interruptSnapshotARankingOnAttempt,
            Func<int>? rankingRunsForA = null)
        {
            InMemoryEvidenceStores stores = new();
            Mock<IAzureInventorySnapshotRepository> snapshots = CreateSnapshots(clock);
            Mock<IAnalysisRecoveryRepository> checkpoints = CreateCheckpointStore();
            stores.Wire(snapshots);

            AnalysisStageExecutionOptions policy = new()
            {
                EnableDurableSecureNowRecovery = true,
                EnableDependencyAwareAnalysisReuse = true,
                EnableAnalyticalDependencyGraph = false,
                RecoveryMaxAttempts = 3,
                SecureNowReuseMaxAgeHours = 24,
            };

            InMemorySecureNowAnalysisRecoveryJobs jobs = new();
            SecureNowAnalysisDurableRecovery durableRecovery = new(
                jobs,
                checkpoints.Object,
                Monitor(policy),
                clock,
                NullLogger<SecureNowAnalysisDurableRecovery>.Instance);

            SecureNowDependencyInputs dependencyInputs = CreateDependencyInputs(
                snapshots.Object, stores, checkpoints.Object, clock);

            Mock<IPrivilegePathEngine> privilege = CreatePrivilegeEngine(stores);
            Mock<IIntendedReachabilityEngine> reachability = CreateReachabilityEngine();
            Mock<IToxicCombinationEngine> toxic = CreateToxicEngine();
            Mock<ICapabilityToFlowEngine> capability = CreateCapabilityEngine();
            Mock<ISharedControlBlastRadiusEngine> shared = CreateSharedEngine();
            Mock<IFourRealityDriftEngine> drift = CreateDriftEngine();
            Mock<IPathRankingEngine> ranking = CreateRankingEngine(
                stores, interruptSnapshotARankingOnAttempt, rankingRunsForA);
            Mock<ICutPointAnalysisEngine> cuts = CreateCutEngine();

            Mock<ISecureNowArchitectNeighborhoodRunner> neighborhoods = new();
            Mock<IAzureInventoryDiffService> diffs = new(MockBehavior.Strict);
            diffs.Setup(service => service.ComputeAndPersistDiffAsync(
                    MatchingScope(), SnapshotA, SnapshotB, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AzureInventoryDiffComputeResult
                {
                    Succeeded = true,
                    DiffId = Guid.NewGuid(),
                    ConsumerFanOutSucceeded = true,
                    Summary = new AzureInventoryDiffSummaryRecord { SnapshotAId = SnapshotA, SnapshotBId = SnapshotB },
                    Changes = [new AzureInventoryChangeRecord()],
                });

            Mock<ISecurityEvidencePathRoutingSyncService> routing = new(MockBehavior.Strict);
            routing.Setup(service => service.SyncSnapshotAsync(MatchingScope(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            AzureInventorySnapshotPostMaterializeCoordinator coordinator = new(
                snapshots.Object,
                diffs.Object,
                Options.Create(new SecureNowArchitectNeighborhoodOptions { FullRecompute = true }),
                neighborhoods.Object,
                privilege.Object,
                reachability.Object,
                toxic.Object,
                capability.Object,
                shared.Object,
                drift.Object,
                ranking.Object,
                cuts.Object,
                routing.Object,
                Monitor(policy),
                clock,
                durableRecovery,
                dependencyInputs);

            SecurityEvidencePathReportQueryService reportQuery = new(
                snapshots.Object,
                stores.Paths.Object,
                stores.Ranks.Object,
                stores.SearchCoverage.Object,
                stores.Explanations.Object,
                jobs,
                checkpoints.Object,
                dependencyInputs,
                Monitor(policy),
                clock);

            await dependencyInputs.ConfigurationAsync(ProjectScopeKey.From(Scope), SnapshotA, CancellationToken.None);
            return new(coordinator, reportQuery, jobs, stores);
        }

        private static Mock<IAzureInventorySnapshotRepository> CreateSnapshots(FakeTimeProvider clock)
        {
            Mock<IAzureInventorySnapshotRepository> snapshots = new(MockBehavior.Strict);
            AzureInventorySnapshotRecord headerA = SnapshotHeader(SnapshotA, clock.GetUtcNow().UtcDateTime.AddHours(-2), ContentHashA);
            AzureInventorySnapshotRecord headerB = SnapshotHeader(SnapshotB, clock.GetUtcNow().UtcDateTime, ContentHashB);

            snapshots.Setup(repository => repository.TryGetBySnapshotIdAsync(MatchingScope(), SnapshotA, It.IsAny<CancellationToken>()))
                .ReturnsAsync(headerA);
            snapshots.Setup(repository => repository.TryGetBySnapshotIdAsync(MatchingScope(), SnapshotB, It.IsAny<CancellationToken>()))
                .ReturnsAsync(headerB);
            snapshots.Setup(repository => repository.TryGetPriorMaterializedSnapshotIdAsync(
                    MatchingScope(), Subscription.ToString("D"), SnapshotA, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Guid?)null);
            snapshots.Setup(repository => repository.TryGetPriorMaterializedSnapshotIdAsync(
                    MatchingScope(), Subscription.ToString("D"), SnapshotB, It.IsAny<CancellationToken>()))
                .ReturnsAsync(SnapshotA);
            snapshots.Setup(repository => repository.TryGetSnapshotDetailAsync(MatchingScope(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ScopeContext _, Guid id, CancellationToken _) => new AzureInventorySnapshotDetailReadModel
                {
                    Header = SnapshotHeader(id, clock.GetUtcNow().UtcDateTime, id == SnapshotA ? ContentHashA : ContentHashB),
                    Resources = [],
                });
            snapshots.Setup(repository => repository.TryGetCanonicalSnapshotDetailAsync(MatchingScope(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ScopeContext _, Guid id, CancellationToken _) => new AzureInventorySnapshotDetailReadModel
                {
                    Header = SnapshotHeader(id, clock.GetUtcNow().UtcDateTime, id == SnapshotA ? ContentHashA : ContentHashB),
                    Resources = [],
                });

            return snapshots;
        }

        private static SecureNowDependencyInputs CreateDependencyInputs(
            IAzureInventorySnapshotRepository snapshots,
            InMemoryEvidenceStores stores,
            IAnalysisRecoveryRepository checkpoints,
            FakeTimeProvider clock)
        {
            Mock<ISecurityAssetAssertionResolver> assertions = new(MockBehavior.Strict);
            assertions.Setup(resolver => resolver.GetActiveCrownJewelAssertionIdsAsync(
                    It.IsAny<ProjectScopeKey>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new HashSet<Guid>());
            assertions.Setup(resolver => resolver.GetActiveDeclaredInfluenceAssertionIdsAsync(
                    It.IsAny<ProjectScopeKey>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new HashSet<Guid>());

            Mock<IRemediationPatternRepository> patterns = new(MockBehavior.Strict);
            patterns.Setup(repository => repository.ListApprovedVersionsForTenantAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);

            Mock<IArchitectureDiagramReconciliationRepository> diagrams = new(MockBehavior.Strict);
            diagrams.Setup(repository => repository.ListBySnapshotAsync(
                    It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);

            return new SecureNowDependencyInputs(
                new AnalysisDependencyConfiguration(new ConfigurationBuilder().Build()),
                snapshots,
                stores.Paths.Object,
                stores.SearchCoverage.Object,
                assertions.Object,
                stores.Ranks.Object,
                patterns.Object,
                checkpoints,
                diagrams.Object,
                clock);
        }

        private static Mock<IPrivilegePathEngine> CreatePrivilegeEngine(InMemoryEvidenceStores stores)
        {
            Mock<IPrivilegePathEngine> engine = new();
            engine.Setup(item => item.RunAsync(
                    MatchingScope(),
                    It.IsAny<Guid>(),
                    SecureNowArchitectConstants.SystemActorId,
                    It.IsAny<CancellationToken>(),
                    It.IsAny<SecureNowArchitectEngineRunScope?>(),
                    It.IsAny<PrivilegePathEngineOptions?>()))
                .ReturnsAsync((ScopeContext _, Guid snapshotId, string _, CancellationToken _, SecureNowArchitectEngineRunScope? _, PrivilegePathEngineOptions? _) =>
                {
                    stores.InsertMarkerPath(snapshotId, snapshotId == SnapshotA ? MarkerAPathTerminal : MarkerBOnlyPathTerminal);
                    return new PrivilegePathEngineResult { Succeeded = true };
                });
            return engine;
        }

        private static Mock<IIntendedReachabilityEngine> CreateReachabilityEngine()
        {
            Mock<IIntendedReachabilityEngine> engine = new();
            engine.Setup(item => item.RunAsync(
                    MatchingScope(),
                    It.IsAny<Guid>(),
                    SecureNowArchitectConstants.SystemActorId,
                    It.IsAny<CancellationToken>(),
                    It.IsAny<SecureNowArchitectEngineRunScope?>(),
                    It.IsAny<PrivilegePathEngineOptions?>()))
                .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
            return engine;
        }

        private static Mock<IToxicCombinationEngine> CreateToxicEngine()
        {
            Mock<IToxicCombinationEngine> engine = new();
            engine.Setup(item => item.RunAsync(
                    MatchingScope(),
                    It.IsAny<Guid>(),
                    SecureNowArchitectConstants.SystemActorId,
                    It.IsAny<CancellationToken>(),
                    It.IsAny<SecureNowArchitectEngineRunScope?>()))
                .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
            return engine;
        }

        private static Mock<ICapabilityToFlowEngine> CreateCapabilityEngine()
        {
            Mock<ICapabilityToFlowEngine> engine = new();
            engine.Setup(item => item.RunAsync(
                    MatchingScope(), It.IsAny<Guid>(), SecureNowArchitectConstants.SystemActorId, It.IsAny<CancellationToken>(),
                    It.IsAny<SecureNowArchitectEngineRunScope?>()))
                .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
            return engine;
        }

        private static Mock<ISharedControlBlastRadiusEngine> CreateSharedEngine()
        {
            Mock<ISharedControlBlastRadiusEngine> engine = new();
            engine.Setup(item => item.RunAsync(
                    MatchingScope(), It.IsAny<Guid>(), SecureNowArchitectConstants.SystemActorId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
            return engine;
        }

        private static Mock<IFourRealityDriftEngine> CreateDriftEngine()
        {
            Mock<IFourRealityDriftEngine> engine = new();
            engine.Setup(item => item.RunAsync(
                    MatchingScope(), It.IsAny<Guid>(), SecureNowArchitectConstants.SystemActorId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
            return engine;
        }

        private static Mock<ICutPointAnalysisEngine> CreateCutEngine()
        {
            Mock<ICutPointAnalysisEngine> engine = new();
            engine.Setup(item => item.RunAsync(
                    MatchingScope(), It.IsAny<Guid>(), SecureNowArchitectConstants.SystemActorId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new CutPointAnalysisEngineResult { Succeeded = true });
            return engine;
        }

        private static Mock<IPathRankingEngine> CreateRankingEngine(
            InMemoryEvidenceStores stores,
            int? interruptSnapshotARankingOnAttempt,
            Func<int>? rankingRunsForA)
        {
            Mock<IPathRankingEngine> ranking = new();
            int attempts = 0;

            ranking.Setup(item => item.RunAsync(
                    MatchingScope(),
                    It.IsAny<Guid>(),
                    SecureNowArchitectConstants.SystemActorId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((ScopeContext _, Guid snapshotId, string _, CancellationToken _) =>
                {
                    if (snapshotId == SnapshotA)
                    {
                        int run = Interlocked.Increment(ref attempts);
                        rankingRunsForA?.Invoke();

                        if (interruptSnapshotARankingOnAttempt == run)
                            throw new AnalysisRecoveryLeaseLostException("securenow.ranking");
                    }

                    stores.RankPaths(snapshotId);
                    return new PathRankingEngineResult { Succeeded = true };
                });

            return ranking;
        }

        private static AzureInventorySnapshotRecord SnapshotHeader(Guid snapshotId, DateTime capturedUtc, byte[] contentHash) => new()
        {
            SnapshotId = snapshotId,
            TenantId = Scope.TenantId,
            WorkspaceId = Scope.WorkspaceId,
            ProjectId = Scope.ProjectId,
            PackageId = Guid.NewGuid(),
            SubscriptionId = Subscription.ToString("D"),
            CapturedUtc = capturedUtc,
            CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
            CaptureMethod = AzureInventoryCaptureMethod.HostedReader,
            CaptureVersion = "fixture-v1",
            CollectorVersion = "fixture-collector-v1",
            ResourceCount = snapshotId == SnapshotA ? 2 : 3,
            RelationshipCount = 1,
            CompletenessScore = 1m,
            ContentHashSha256 = contentHash,
        };

        private static ScopeContext MatchingScope() =>
            It.Is<ScopeContext>(context =>
                context.TenantId == Scope.TenantId && context.WorkspaceId == Scope.WorkspaceId && context.ProjectId == Scope.ProjectId);

        private static IOptionsMonitor<T> Monitor<T>(T value)
        {
            Mock<IOptionsMonitor<T>> options = new();
            options.SetupGet(monitor => monitor.CurrentValue).Returns(value);
            return options.Object;
        }

        private static Mock<IAnalysisRecoveryRepository> CreateCheckpointStore()
        {
            Dictionary<AnalysisRecoveryStageKey, AnalysisRecoveryClaim> saved = [];
            Mock<IAnalysisRecoveryRepository> store = new(MockBehavior.Strict);
            store.Setup(repository => repository.ReadAsync(It.IsAny<AnalysisRecoveryStageKey>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((AnalysisRecoveryStageKey key, CancellationToken _) => saved.GetValueOrDefault(key));
            store.Setup(repository => repository.ClaimAsync(
                    It.IsAny<AnalysisRecoveryStageKey>(), It.IsAny<string>(), It.IsAny<Guid>(), 30, 3, It.IsAny<CancellationToken>()))
                .ReturnsAsync((AnalysisRecoveryStageKey key, string version, Guid owner, int _, int _, CancellationToken _) =>
                {
                    if (saved.TryGetValue(key, out AnalysisRecoveryClaim? cached))
                        return cached;

                    AnalysisRecoveryClaim claim = new()
                    {
                        State = "running",
                        InputVersion = version,
                        Owner = owner,
                        Attempts = 1,
                        Fence = 1,
                    };
                    saved[key] = claim;
                    return claim;
                });
            store.Setup(repository => repository.CompleteAsync(
                    It.IsAny<AnalysisRecoveryStageKey>(), It.IsAny<Guid>(), It.IsAny<long>(), It.IsAny<string>(),
                    It.IsAny<ArchLucid.Core.Transactions.IArchLucidUnitOfWork?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((AnalysisRecoveryStageKey key, Guid owner, long fence, string output, ArchLucid.Core.Transactions.IArchLucidUnitOfWork? _, CancellationToken _) =>
                {
                    AnalysisRecoveryClaim claim = saved[key];
                    saved[key] = new AnalysisRecoveryClaim
                    {
                        State = "succeeded",
                        InputVersion = claim.InputVersion,
                        ResultReference = output,
                        Attempts = 1,
                        Fence = fence,
                    };
                    return true;
                });
            store.Setup(repository => repository.RenewAsync(
                    It.IsAny<AnalysisRecoveryStageKey>(), It.IsAny<Guid>(), It.IsAny<long>(), 30, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            store.Setup(repository => repository.ReleaseAsync(
                    It.IsAny<AnalysisRecoveryStageKey>(), It.IsAny<Guid>(), It.IsAny<long>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((AnalysisRecoveryStageKey key, Guid owner, long _, bool retryable, CancellationToken _) =>
                {
                    if (!saved.TryGetValue(key, out AnalysisRecoveryClaim? claim) || claim.Owner != owner)
                        return false;

                    if (retryable)
                        saved.Remove(key);
                    else
                    {
                        saved[key] = new AnalysisRecoveryClaim
                        {
                            State = "failed",
                            InputVersion = claim.InputVersion,
                            Owner = owner,
                            Attempts = claim.Attempts + 1,
                            Fence = claim.Fence + 1,
                        };
                    }

                    return true;
                });
            return store;
        }
    }

    internal sealed class InMemoryEvidenceStores
    {
        private readonly ConcurrentDictionary<Guid, List<SecurityEvidencePathWithHops>> _paths = new();
        private readonly ConcurrentDictionary<Guid, List<SecurityEvidencePathRankRecord>> _ranks = new();

        internal Mock<ISecurityEvidencePathRepository> Paths { get; } = new(MockBehavior.Strict);
        internal Mock<ISecurityEvidencePathRankRepository> Ranks { get; } = new(MockBehavior.Strict);
        internal Mock<ISecurityEvidencePathSearchCoverageRepository> SearchCoverage { get; } = new(MockBehavior.Strict);
        internal Mock<ISecurityEvidencePathExplanationRepository> Explanations { get; } = new(MockBehavior.Strict);

        internal void Wire(Mock<IAzureInventorySnapshotRepository> snapshots)
        {
            Paths.Setup(repository => repository.ListBySnapshotAsync(It.IsAny<ProjectSnapshotScopeKey>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ProjectSnapshotScopeKey key, CancellationToken _) =>
                    (IReadOnlyList<SecurityEvidencePathRecord>)PathsFor(key.SnapshotId).Select(path => path.Path).ToList());
            Paths.Setup(repository => repository.ListWithHopsBySnapshotAsync(It.IsAny<ProjectSnapshotScopeKey>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ProjectSnapshotScopeKey key, CancellationToken _) => PathsFor(key.SnapshotId));
            Paths.Setup(repository => repository.ListHopEdgeTypesBySnapshotAsync(It.IsAny<ProjectSnapshotScopeKey>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);
            Paths.Setup(repository => repository.ListHopsByPathInScopeAsync(
                    It.IsAny<ProjectScopeKey>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ProjectScopeKey _, Guid pathId, CancellationToken _) =>
                    PathsForAll().Single(path => path.Path.PathId == pathId).Hops);

            Ranks.Setup(repository => repository.ListBySnapshotAsync(It.IsAny<ProjectSnapshotScopeKey>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ProjectSnapshotScopeKey key, CancellationToken _) => RanksForSnapshot(key.SnapshotId));
            Ranks.Setup(repository => repository.TryGetWeightsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((SecurityEvidencePathRankWeightsRecord?)null);

            SearchCoverage.Setup(repository => repository.ListBySnapshotAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);
            Explanations.Setup(repository => repository.ListLatestVerificationByPathsAsync(
                    It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);
        }

        internal void InsertMarkerPath(Guid snapshotId, string terminalNodeId)
        {
            Guid pathId = Guid.NewGuid();
            List<SecurityEvidencePathHopRecord> hops =
            [
                new()
                {
                    HopRowId = Guid.NewGuid(),
                    PathId = pathId,
                    TenantId = Scope.TenantId,
                    HopOrdinal = 1,
                    FromNodeId = "principal:fixture",
                    ToNodeId = terminalNodeId,
                    EdgeType = GraphEdgeTypes.CanRead,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                    HopConfidenceBand = PathConfidenceBand.Confirmed,
                    EvidenceReference = "fixture",
                },
            ];
            SecurityEvidencePathRecord header = new()
            {
                PathId = pathId,
                TenantId = Scope.TenantId,
                WorkspaceId = Scope.WorkspaceId,
                ProjectId = Scope.ProjectId,
                SnapshotId = snapshotId,
                PathKind = PathKind.Privilege,
                PathConfidenceBand = PathConfidenceBand.Confirmed,
                CreatedUtc = DateTime.UtcNow,
                UpdatedUtc = DateTime.UtcNow,
            };
            SecurityEvidencePathGuard.ValidatedPath validated = SecurityEvidencePathGuard.ValidateAndMaterialize(header, hops);
            List<SecurityEvidencePathWithHops> bucket = _paths.GetOrAdd(snapshotId, _ => []);
            bucket.Add(new SecurityEvidencePathWithHops(validated.Path, validated.Hops));
        }

        internal void RankPaths(Guid snapshotId)
        {
            List<SecurityEvidencePathRankRecord> ranks = [];
            int order = 1;

            foreach (SecurityEvidencePathWithHops path in PathsFor(snapshotId))
            {
                ranks.Add(new SecurityEvidencePathRankRecord
                {
                    PathId = path.Path.PathId,
                    TenantId = Scope.TenantId,
                    SnapshotId = snapshotId,
                    RuleVersion = SecurityEvidencePathRankConstants.RuleVersion,
                    RankOrder = order++,
                    CompositeSortScore = 2m,
                    ConfidenceBandScore = 2m,
                    PrivilegeDepthScore = 1m,
                    TechnicalExposureScore = 1m,
                    BlastRadiusScore = 1m,
                    ExplanationSummary = $"fixture:{snapshotId:D}",
                    BreakdownJson = "[]",
                    ComputedUtc = DateTime.UtcNow,
                });
            }

            _ranks[snapshotId] = ranks;
        }

        internal bool ContainsMarker(Guid snapshotId, string marker) =>
            PathsFor(snapshotId).Any(path => path.Hops.Any(hop => hop.ToNodeId == marker));

        internal IReadOnlyList<SecurityEvidencePathWithHops> AllPathsForSnapshot(Guid snapshotId) => PathsFor(snapshotId);

        internal IReadOnlyList<SecurityEvidencePathRankRecord> RanksForSnapshot(Guid snapshotId) =>
            _ranks.TryGetValue(snapshotId, out List<SecurityEvidencePathRankRecord>? ranks) ? ranks : [];

        internal void ClearSnapshot(Guid snapshotId)
        {
            _paths.TryRemove(snapshotId, out _);
            _ranks.TryRemove(snapshotId, out _);
        }

        private IReadOnlyList<SecurityEvidencePathWithHops> PathsFor(Guid snapshotId) =>
            _paths.TryGetValue(snapshotId, out List<SecurityEvidencePathWithHops>? paths) ? paths : [];

        private IEnumerable<SecurityEvidencePathWithHops> PathsForAll() => _paths.Values.SelectMany(paths => paths);
    }

    private sealed class InMemorySecureNowAnalysisRecoveryJobs : ISecureNowAnalysisRecoveryJobs
    {
        private readonly Dictionary<Guid, SecureNowAnalysisRecoveryJob> _jobs = [];

        internal SecureNowAnalysisRecoveryJob? TryGet(Guid snapshotId) => _jobs.GetValueOrDefault(snapshotId);

        public Task<SecureNowAnalysisRecoveryJob> AdmitAsync(
            ProjectScopeKey scope, Guid snapshotId, string? subscriptionId, bool fullRecompute, string inputVersion,
            DateTime admittedUtc, DateTime deadlineUtc, CancellationToken cancellationToken)
        {
            SecureNowAnalysisRecoveryJob admitted = new()
            {
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                SnapshotId = snapshotId,
                SubscriptionId = subscriptionId,
                FullRecompute = fullRecompute,
                InputVersion = inputVersion,
                AdmittedUtc = admittedUtc,
                DeadlineUtc = deadlineUtc,
            };
            _jobs[snapshotId] = admitted;
            return Task.FromResult(admitted);
        }

        public Task<IReadOnlyList<SecureNowAnalysisRecoveryJob>> ListPendingAsync(Guid tenantId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<SecureNowAnalysisRecoveryJob>>([]);

        public Task<IReadOnlyList<SecureNowAnalysisRecoveryJob>> ReconcileInventoryAdmissionsAsync(
            Guid tenantId, SecureNowAnalysisRecoveryAdmission admission, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<SecureNowAnalysisRecoveryJob>>([]);

        public Task<SecureNowAnalysisRecoveryJob?> TryGetAsync(
            ProjectScopeKey scope, Guid snapshotId, CancellationToken cancellationToken) =>
            Task.FromResult(_jobs.GetValueOrDefault(snapshotId));

        public Task RecordOutcomeAsync(SecureNowAnalysisRecoveryJob job, string outcome, CancellationToken cancellationToken)
        {
            if (_jobs.TryGetValue(job.SnapshotId, out SecureNowAnalysisRecoveryJob? stored))
            {
                _jobs[job.SnapshotId] = new SecureNowAnalysisRecoveryJob
                {
                    TenantId = stored.TenantId,
                    WorkspaceId = stored.WorkspaceId,
                    ProjectId = stored.ProjectId,
                    SnapshotId = stored.SnapshotId,
                    SubscriptionId = stored.SubscriptionId,
                    FullRecompute = stored.FullRecompute,
                    InputVersion = stored.InputVersion,
                    AdmittedUtc = stored.AdmittedUtc,
                    DeadlineUtc = stored.DeadlineUtc,
                    Outcome = outcome,
                };
            }

            return Task.CompletedTask;
        }
    }
}