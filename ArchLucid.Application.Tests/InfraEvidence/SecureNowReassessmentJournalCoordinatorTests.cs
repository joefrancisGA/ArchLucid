using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Application.InfraEvidence.SecurityAssetAssertions;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

/// <summary>Versioned post-materialize coordinator decisions that depend on FND-124 journal receipts (FND-125).</summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SecureNowReassessmentJournalCoordinatorTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    private static readonly Guid PriorSnapshotId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    private static readonly Guid TargetSnapshotId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid Subscription = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid DiffId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly DateTimeOffset Observed = new(2026, 11, 25, 10, 0, 0, TimeSpan.Zero);
    private static readonly byte[] SharedContentHash = SHA256.HashData(Encoding.UTF8.GetBytes("fnd125-unchanged-inventory"));

    [Fact]
    public async Task ResumeJobAsync_without_journal_runs_full_pipeline_not_carry_forward()
    {
        Mock<IPrivilegePathEngine> privilege = new();
        SetupSuccessfulEngine(privilege);
        Mock<ISecureNowArchitectNeighborhoodRunner> neighborhoods = new();
        neighborhoods.Setup(runner => runner.CarryForwardAllAsync(
                Scope, PriorSnapshotId, TargetSnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        (AzureInventorySnapshotPostMaterializeCoordinator coordinator, SecureNowAnalysisRecoveryJob job, _, _, _) =
            await CreateVersionedCoordinatorAsync(privilege, neighborhoods, inventoryChangeJournal: null);

        await coordinator.ResumeJobAsync(job, CancellationToken.None);

        privilege.Verify(
            engine => engine.RunAsync(
                MatchingScope(),
                TargetSnapshotId,
                SecureNowArchitectConstants.SystemActorId,
                It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>(),
                It.IsAny<PrivilegePathEngineOptions?>()),
            Times.Once);
        neighborhoods.Verify(
            runner => runner.CarryForwardAllAsync(MatchingScope(), PriorSnapshotId, TargetSnapshotId, It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ResumeJobAsync_with_unchanged_journal_and_lineage_carries_forward_without_path_engines()
    {
        Mock<IPrivilegePathEngine> privilege = new();
        Mock<ISecureNowArchitectNeighborhoodRunner> neighborhoods = new();
        neighborhoods.Setup(runner => runner.CarryForwardAllAsync(
                Scope, PriorSnapshotId, TargetSnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);
        (AzureInventorySnapshotPostMaterializeCoordinator coordinator, SecureNowAnalysisRecoveryJob job, _, _, _) =
            await CreateVersionedCoordinatorAsync(privilege, neighborhoods, CreateJournal());

        await coordinator.ResumeJobAsync(job, CancellationToken.None);

        privilege.Verify(
            engine => engine.RunAsync(
                MatchingScope(),
                TargetSnapshotId,
                SecureNowArchitectConstants.SystemActorId,
                It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>(),
                It.IsAny<PrivilegePathEngineOptions?>()),
            Times.Never);
        neighborhoods.Verify(
            runner => runner.CarryForwardAllAsync(MatchingScope(), PriorSnapshotId, TargetSnapshotId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ResumeJobAsync_with_bounded_changed_journal_recomputes_neighborhood_not_full_path_engines()
    {
        Mock<IPrivilegePathEngine> privilege = new();
        SetupSuccessfulEngine(privilege);
        Mock<ISecureNowArchitectNeighborhoodRunner> neighborhoods = new();
        neighborhoods.Setup(runner => runner.RecomputeNeighborhoodAsync(
                MatchingScope(),
                It.IsAny<AzureInventoryDiffSummaryRecord>(),
                It.IsAny<IReadOnlyList<AzureInventoryChangeRecord>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecureNowArchitectNeighborhoodRecomputeResult { Succeeded = true });
        InventoryChangeReceipt edge = LocalRelationshipAdded();
        (AzureInventorySnapshotPostMaterializeCoordinator coordinator, SecureNowAnalysisRecoveryJob job, _, _, Mock<ICapabilityToFlowEngine> capability) =
            await CreateVersionedCoordinatorAsync(
                privilege, neighborhoods, new InMemoryInventoryChangeJournal(BuildJournalPage(Observed, edge)), [edge]);

        await coordinator.ResumeJobAsync(job, CancellationToken.None);

        neighborhoods.Verify(
            runner => runner.RecomputeNeighborhoodAsync(
                MatchingScope(),
                It.Is<AzureInventoryDiffSummaryRecord>(summary => summary.DiffId == DiffId && summary.SnapshotBId == TargetSnapshotId),
                It.Is<IReadOnlyList<AzureInventoryChangeRecord>>(changes => changes.Count == 1),
                It.IsAny<CancellationToken>()),
            Times.Once);
        privilege.Verify(
            engine => engine.RunAsync(
                MatchingScope(),
                TargetSnapshotId,
                SecureNowArchitectConstants.SystemActorId,
                It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>(),
                It.IsAny<PrivilegePathEngineOptions?>()),
            Times.Never);
        capability.Verify(
            engine => engine.RunAsync(
                MatchingScope(),
                TargetSnapshotId,
                SecureNowArchitectConstants.SystemActorId,
                It.IsAny<CancellationToken>()),
            Times.Once);
        neighborhoods.Verify(
            runner => runner.CarryForwardAllAsync(MatchingScope(), PriorSnapshotId, TargetSnapshotId, It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ResumeJobAsync_when_neighborhood_recompute_fails_falls_back_to_full_pipeline()
    {
        Mock<IPrivilegePathEngine> privilege = new();
        SetupSuccessfulEngine(privilege);
        Mock<ISecureNowArchitectNeighborhoodRunner> neighborhoods = new();
        neighborhoods.Setup(runner => runner.RecomputeNeighborhoodAsync(
                MatchingScope(),
                It.IsAny<AzureInventoryDiffSummaryRecord>(),
                It.IsAny<IReadOnlyList<AzureInventoryChangeRecord>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecureNowArchitectNeighborhoodRecomputeResult { Succeeded = false, ErrorMessage = "seed missing" });
        InventoryChangeReceipt edge = LocalRelationshipAdded();
        (AzureInventorySnapshotPostMaterializeCoordinator coordinator, SecureNowAnalysisRecoveryJob job, _, _, _) =
            await CreateVersionedCoordinatorAsync(
                privilege, neighborhoods, new InMemoryInventoryChangeJournal(BuildJournalPage(Observed, edge)), [edge]);

        await coordinator.ResumeJobAsync(job, CancellationToken.None);

        neighborhoods.Verify(
            runner => runner.RecomputeNeighborhoodAsync(
                MatchingScope(), It.IsAny<AzureInventoryDiffSummaryRecord>(),
                It.IsAny<IReadOnlyList<AzureInventoryChangeRecord>>(), It.IsAny<CancellationToken>()),
            Times.Once);
        privilege.Verify(
            engine => engine.RunAsync(
                MatchingScope(),
                TargetSnapshotId,
                SecureNowArchitectConstants.SystemActorId,
                It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>(),
                It.IsAny<PrivilegePathEngineOptions?>()),
            Times.Once);
    }

    [Fact]
    public async Task ResumeJobAsync_when_changed_journal_requires_whole_scope_runs_full_pipeline()
    {
        Mock<IPrivilegePathEngine> privilege = new();
        SetupSuccessfulEngine(privilege);
        Mock<ISecureNowArchitectNeighborhoodRunner> neighborhoods = new();
        InventoryChangeReceipt wide = new(
            "wide", Guid.NewGuid(), null, null, AzureInventoryChangeType.RelationshipAdded, ProvenanceKind.ObservedFact);
        (AzureInventorySnapshotPostMaterializeCoordinator coordinator, SecureNowAnalysisRecoveryJob job, _, _, _) =
            await CreateVersionedCoordinatorAsync(
                privilege, neighborhoods, new InMemoryInventoryChangeJournal(BuildJournalPage(Observed, wide)), [wide]);

        await coordinator.ResumeJobAsync(job, CancellationToken.None);

        privilege.Verify(
            engine => engine.RunAsync(
                MatchingScope(),
                TargetSnapshotId,
                SecureNowArchitectConstants.SystemActorId,
                It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>(),
                It.IsAny<PrivilegePathEngineOptions?>()),
            Times.Once);
        neighborhoods.Verify(
            runner => runner.RecomputeNeighborhoodAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<AzureInventoryDiffSummaryRecord>(),
                It.IsAny<IReadOnlyList<AzureInventoryChangeRecord>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ResumeJobAsync_when_journal_observed_time_mismatches_target_capture_runs_full_pipeline()
    {
        Mock<IPrivilegePathEngine> privilege = new();
        SetupSuccessfulEngine(privilege);
        Mock<ISecureNowArchitectNeighborhoodRunner> neighborhoods = new();
        InventoryChangeJournalPage page = BuildJournalPage(Observed.AddMinutes(-5));
        (AzureInventorySnapshotPostMaterializeCoordinator coordinator, SecureNowAnalysisRecoveryJob job, _, _, _) =
            await CreateVersionedCoordinatorAsync(privilege, neighborhoods, new InMemoryInventoryChangeJournal(page));

        await coordinator.ResumeJobAsync(job, CancellationToken.None);

        privilege.Verify(
            engine => engine.RunAsync(
                MatchingScope(),
                TargetSnapshotId,
                SecureNowArchitectConstants.SystemActorId,
                It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>(),
                It.IsAny<PrivilegePathEngineOptions?>()),
            Times.Once);
        neighborhoods.Verify(
            runner => runner.CarryForwardAllAsync(MatchingScope(), PriorSnapshotId, TargetSnapshotId, It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static IInventoryChangeJournal CreateJournal() =>
        new InMemoryInventoryChangeJournal(BuildJournalPage(Observed));

    private static InventoryChangeJournalPage BuildJournalPage(DateTimeOffset observedUtc, params InventoryChangeReceipt[] changes) =>
        new(
            ProjectSnapshotScopeKey.Create(ProjectScopeKey.From(Scope), TargetSnapshotId),
            PriorSnapshotId,
            DiffId,
            Subscription,
            observedUtc,
            Observed,
            InventoryChangeOrder.Ordered,
            true,
            changes.Length,
            changes);

    private static InventoryChangeReceipt LocalRelationshipAdded() =>
        new("edge", Guid.NewGuid(), Guid.NewGuid(), null, AzureInventoryChangeType.RelationshipAdded, ProvenanceKind.ObservedFact);

    private static async Task<(AzureInventorySnapshotPostMaterializeCoordinator Coordinator, SecureNowAnalysisRecoveryJob Job,
        Mock<IAnalysisRecoveryRepository> Checkpoints, ObservedPathStore Paths, Mock<ICapabilityToFlowEngine> Capability)> CreateVersionedCoordinatorAsync(
        Mock<IPrivilegePathEngine> privilege,
        Mock<ISecureNowArchitectNeighborhoodRunner> neighborhoods,
        IInventoryChangeJournal? inventoryChangeJournal,
        IReadOnlyList<InventoryChangeReceipt>? journalReceipts = null)
    {
        FakeTimeProvider clock = new(Observed.AddHours(1));
        ObservedPathStore paths = new();
        Mock<IAzureInventorySnapshotRepository> snapshots = new(MockBehavior.Strict);
        AzureInventorySnapshotRecord prior = SnapshotHeader(PriorSnapshotId);
        AzureInventorySnapshotRecord target = SnapshotHeader(TargetSnapshotId);

        snapshots.Setup(repository => repository.TryGetBySnapshotIdAsync(MatchingScope(), TargetSnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(target);
        snapshots.Setup(repository => repository.TryGetBySnapshotIdAsync(MatchingScope(), PriorSnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(prior);
        snapshots.Setup(repository => repository.TryGetPriorMaterializedSnapshotIdAsync(
                MatchingScope(), Subscription.ToString("D"), TargetSnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(PriorSnapshotId);

        Mock<IAzureInventoryDiffService> diffs = new(MockBehavior.Strict);
        IReadOnlyList<AzureInventoryChangeRecord> diffChanges = journalReceipts is { Count: > 0 }
            ? [new AzureInventoryChangeRecord { ChangeId = journalReceipts[0].ChangeId }]
            : [];
        diffs.Setup(service => service.ComputeAndPersistDiffAsync(
                MatchingScope(), PriorSnapshotId, TargetSnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventoryDiffComputeResult
            {
                Succeeded = true,
                DiffId = DiffId,
                Summary = diffChanges.Count == 0
                    ? null
                    : new AzureInventoryDiffSummaryRecord
                    {
                        DiffId = DiffId,
                        SnapshotAId = PriorSnapshotId,
                        SnapshotBId = TargetSnapshotId,
                        TotalChanges = diffChanges.Count,
                    },
                Changes = diffChanges,
                WasExisting = false,
                ConsumerFanOutSucceeded = true,
            });

        Mock<IAnalysisRecoveryRepository> checkpoints = CreateCheckpointStore();
        Mock<ISecurityAssetAssertionResolver> assertions = new(MockBehavior.Strict);
        assertions.Setup(resolver => resolver.GetActiveCrownJewelAssertionIdsAsync(
                It.IsAny<ProjectScopeKey>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());
        Mock<ISecurityEvidencePathRankRepository> ranks = new(MockBehavior.Strict);
        ranks.Setup(repository => repository.TryGetWeightsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SecurityEvidencePathRankWeightsRecord?)null);
        Mock<IRemediationPatternRepository> patterns = new(MockBehavior.Strict);
        patterns.Setup(repository => repository.ListApprovedVersionsForTenantAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        Mock<IArchitectureDiagramReconciliationRepository> reconciliations = new(MockBehavior.Strict);
        reconciliations.Setup(repository => repository.ListBySnapshotAsync(
                It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        SecureNowDependencyInputs inputs = new(
            new AnalysisDependencyConfiguration(new ConfigurationBuilder().Build()),
            snapshots.Object,
            paths.Repository.Object,
            paths.SearchCoverage.Object,
            assertions.Object,
            ranks.Object,
            patterns.Object,
            checkpoints.Object,
            reconciliations.Object,
            clock);
        SecureNowDependencyVersions versions = await inputs.ConfigurationAsync(ProjectScopeKey.From(Scope), prior.SnapshotId, CancellationToken.None);
        SecureNowDependencyReceipt predecessor = AssertReceipt(
            await inputs.CreateReceiptAsync(Scope, prior, versions.Paths, 24, true, CancellationToken.None));
        AnalysisRecoveryStageKey predecessorKey = new(
            ProjectScopeKey.From(Scope), "securenow", PriorSnapshotId, "job");
        checkpoints.Setup(repository => repository.ReadAsync(predecessorKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AnalysisRecoveryClaim
            {
                State = "succeeded",
                InputVersion = new string('x', 64),
                ResultReference = JsonSerializer.Serialize(predecessor),
                Attempts = 1,
                Fence = 1,
            });

        AnalysisStageExecutionOptions policy = new()
        {
            EnableDurableSecureNowRecovery = true,
            EnableDependencyAwareAnalysisReuse = true,
            EnableAnalyticalDependencyGraph = false,
            RecoveryMaxAttempts = 3,
            SecureNowReuseMaxAgeHours = 24,
        };
        SecureNowAnalysisRecoveryJob job = BuildJob(policy, clock);
        SecureNowAnalysisDurableRecovery durableRecovery = new(
            CreateJobs(job), checkpoints.Object, Monitor(policy), clock,
            NullLogger<SecureNowAnalysisDurableRecovery>.Instance);

        Mock<IIntendedReachabilityEngine> reachability = new();
        Mock<IToxicCombinationEngine> toxic = new();
        Mock<ICapabilityToFlowEngine> capability = new();
        Mock<ISharedControlBlastRadiusEngine> shared = new();
        Mock<IFourRealityDriftEngine> drift = new();
        Mock<IPathRankingEngine> ranking = new();
        Mock<ICutPointAnalysisEngine> cuts = new();
        SetupSuccessfulEngine(reachability);
        SetupSuccessfulEngine(toxic);
        SetupSuccessfulEngine(capability);
        SetupSuccessfulEngine(shared);
        SetupSuccessfulEngine(drift);
        SetupSuccessfulRankingEngine(ranking);
        SetupSuccessfulCutPointEngine(cuts);

        Mock<ISecurityEvidencePathRoutingSyncService> routing = new(MockBehavior.Strict);
        routing.Setup(service => service.SyncSnapshotAsync(MatchingScope(), TargetSnapshotId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        AzureInventorySnapshotPostMaterializeCoordinator coordinator = new(
            snapshots.Object,
            diffs.Object,
            Options.Create(new SecureNowArchitectNeighborhoodOptions { FullRecompute = false }),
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
            inputs,
            inventoryChangeJournal);

        return (coordinator, job, checkpoints, paths, capability);
    }

    private static SecureNowDependencyReceipt AssertReceipt(SecureNowDependencyReceipt? receipt)
    {
        Assert.NotNull(receipt);
        return receipt;
    }

    private static AzureInventorySnapshotRecord SnapshotHeader(Guid snapshotId) => new()
    {
        SnapshotId = snapshotId,
        TenantId = Scope.TenantId,
        WorkspaceId = Scope.WorkspaceId,
        ProjectId = Scope.ProjectId,
        PackageId = Guid.NewGuid(),
        SubscriptionId = Subscription.ToString("D"),
        CapturedUtc = Observed.UtcDateTime,
        CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
        CaptureMethod = AzureInventoryCaptureMethod.CustomerScript,
        CaptureVersion = "fixture-v1",
        CollectorVersion = "fixture-collector-v1",
        ResourceCount = 2,
        RelationshipCount = 0,
        CompletenessScore = 1m,
        ContentHashSha256 = SharedContentHash,
    };

    private static SecureNowAnalysisRecoveryJob BuildJob(AnalysisStageExecutionOptions policy, FakeTimeProvider clock)
    {
        SecureNowAnalysisDurableRecovery bootstrap = new(
            Mock.Of<ISecureNowAnalysisRecoveryJobs>(),
            Mock.Of<IAnalysisRecoveryRepository>(),
            Monitor(policy),
            clock,
            NullLogger<SecureNowAnalysisDurableRecovery>.Instance);
        SecureNowAnalysisRecoveryAdmission admission = bootstrap.PrepareAdmission(fullRecompute: false)!;
        return new SecureNowAnalysisRecoveryJob
        {
            TenantId = Scope.TenantId,
            WorkspaceId = Scope.WorkspaceId,
            ProjectId = Scope.ProjectId,
            SnapshotId = TargetSnapshotId,
            SubscriptionId = Subscription.ToString("D"),
            FullRecompute = false,
            InputVersion = admission.InputVersion,
            AdmittedUtc = clock.UtcNowDateTime(),
            DeadlineUtc = clock.UtcNowDateTime().AddHours(2),
        };
    }

    private static ISecureNowAnalysisRecoveryJobs CreateJobs(SecureNowAnalysisRecoveryJob job)
    {
        Mock<ISecureNowAnalysisRecoveryJobs> jobs = new(MockBehavior.Strict);
        jobs.Setup(repository => repository.TryGetAsync(It.IsAny<ProjectScopeKey>(), job.SnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(job);
        jobs.Setup(repository => repository.RecordOutcomeAsync(
                job, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return jobs.Object;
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
                It.IsAny<IArchLucidUnitOfWork?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnalysisRecoveryStageKey key, Guid owner, long fence, string output, IArchLucidUnitOfWork? _, CancellationToken _) =>
            {
                AnalysisRecoveryClaim claim = saved[key];
                Assert.Equal(owner, claim.Owner);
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
            .ReturnsAsync(true);
        return store;
    }

    private static void SetupSuccessfulEngine(Mock<IPrivilegePathEngine> engine) =>
        engine.Setup(item => item.RunAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>(),
                It.IsAny<PrivilegePathEngineOptions?>()))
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

    private static ScopeContext MatchingScope() =>
        It.Is<ScopeContext>(context =>
            context.TenantId == Scope.TenantId && context.WorkspaceId == Scope.WorkspaceId && context.ProjectId == Scope.ProjectId);

    private static IOptionsMonitor<T> Monitor<T>(T value)
    {
        Mock<IOptionsMonitor<T>> options = new();
        options.SetupGet(monitor => monitor.CurrentValue).Returns(value);
        return options.Object;
    }

    private sealed class InMemoryInventoryChangeJournal(InventoryChangeJournalPage page) : IInventoryChangeJournal
    {
        public Task<InventoryChangeJournalPage?> ReadAsync(ProjectScopeKey scope, Guid diffId, int pageNumber, int pageSize,
            CancellationToken cancellationToken = default) =>
            diffId == page.DiffId && pageNumber == 1
                ? Task.FromResult<InventoryChangeJournalPage?>(page)
                : Task.FromResult<InventoryChangeJournalPage?>(null);
    }

    private sealed class ObservedPathStore
    {
        internal Mock<ISecurityEvidencePathRepository> Repository { get; } = new(MockBehavior.Strict);
        internal Mock<ISecurityEvidencePathSearchCoverageRepository> SearchCoverage { get; } = new(MockBehavior.Strict);

        internal ObservedPathStore()
        {
            Repository.Setup(repository => repository.ListWithHopsBySnapshotAsync(
                    It.IsAny<ProjectSnapshotScopeKey>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);
            SearchCoverage.Setup(repository => repository.ListBySnapshotAsync(
                    It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);
        }
    }
}