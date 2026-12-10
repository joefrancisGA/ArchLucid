using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Application.InfraEvidence.SecurityAssetAssertions;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using Moq;

using Xunit;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed partial class SecureNowArchitectProductReachabilityShadowTests
{
    [Fact]
    public async Task Versioned_added_relationship_uses_neighborhood_recompute_and_matches_full_oracle()
    {
        var clock = new FakeTimeProvider(Now);
        DateTime capturedUtc = Now.UtcDateTime;
        var prior = EarlierCapture(Capture(Id(80), added: false));
        var target = Capture(Id(81), added: true, capturedMinutesAgo: 0);
        var snapshots = Snapshots(prior, target);
        snapshots.Setup(repository => repository.TryGetPriorMaterializedSnapshotIdAsync(
                It.Is<ScopeContext>(s => SameScope(s)), Subscription, Id(81), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Id(80));

        var incremental = new ObservedPaths();
        var engine = CreateEngine(snapshots, incremental);
        Assert.True((await engine.RunAsync(Scope, Id(80), Actor, CancellationToken.None)).Succeeded);
        Assert.Empty(incremental.Paths);

        var changes = AzureInventoryDiffComparer.Compare(prior, target, Id(80), Id(81));
        var added = Assert.Single(changes);
        Assert.Equal(AzureInventoryChangeType.RelationshipAdded, added.ChangeType);
        Guid bridgeCloudResourceId = target.Resources.Single(resource => resource.AzureResourceId == Bridge).CloudResourceId
            ?? throw new InvalidOperationException("Bridge cloud resource id is required for a local journal receipt.");
        Guid diffId = Id(82);
        IReadOnlyList<AzureInventoryChangeRecord> committed =
        [
            new()
            {
                ChangeId = added.ChangeId,
                DiffId = diffId,
                SnapshotAId = Id(80),
                SnapshotBId = Id(81),
                ChangeType = added.ChangeType,
                CloudResourceId = bridgeCloudResourceId,
                AzureResourceId = added.AzureResourceId,
                ProvenanceKind = added.ProvenanceKind,
                Property = added.Property,
                OldValue = added.OldValue,
                NewValue = added.NewValue,
            },
        ];

        var project = ProjectScopeKey.From(Scope);
        var journalReceipt = new InventoryChangeReceipt(
            new string('c', 64), added.ChangeId, bridgeCloudResourceId, added.AzureResourceId,
            added.ChangeType, added.ProvenanceKind);
        var journalPage = new InventoryChangeJournalPage(
            ProjectSnapshotScopeKey.Create(project, Id(81)),
            Id(80),
            diffId,
            Guid.Parse(Subscription),
            new DateTimeOffset(capturedUtc, TimeSpan.Zero),
            clock.GetUtcNow(),
            InventoryChangeOrder.Ordered,
            true,
            1,
            [journalReceipt]);
        var journal = new InMemoryInventoryChangeJournal(journalPage);

        string? admittedPlan = null;
        Mock<IAnalysisRecoveryRepository> checkpoints = CreateVersionedCheckpointStore(plan => admittedPlan = plan);
        var assertions = new Mock<ISecurityAssetAssertionResolver>();
        assertions.Setup(resolver => resolver.GetActiveCrownJewelAssertionIdsAsync(
                project, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());
        var patterns = new Mock<IRemediationPatternRepository>();
        patterns.Setup(repository => repository.ListApprovedVersionsForTenantAsync(project.TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        var diagrams = new Mock<IArchitectureDiagramReconciliationRepository>();
        diagrams.Setup(repository => repository.ListBySnapshotAsync(project.TenantId, Id(81), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        var dependencies = new SecureNowDependencyInputs(
            new AnalysisDependencyConfiguration(new ConfigurationBuilder().Build()),
            snapshots.Object,
            incremental.Repository.Object,
            incremental.SearchCoverage.Object,
            assertions.Object,
            Mock.Of<ISecurityEvidencePathRankRepository>(),
            patterns.Object,
            checkpoints.Object,
            diagrams.Object,
            clock);
        string pinnedConfiguration = (await dependencies.ConfigurationAsync(project, Id(81), CancellationToken.None)).Paths;
        Assert.NotNull(await dependencies.CreateReceiptAsync(Scope, prior.Header, pinnedConfiguration, 24, true, CancellationToken.None));

        var diff = new AzureInventoryDiffComputeResult
        {
            Succeeded = true,
            ConsumerFanOutSucceeded = true,
            DiffId = diffId,
            Summary = new AzureInventoryDiffSummaryRecord
            {
                DiffId = diffId,
                SnapshotAId = Id(80),
                SnapshotBId = Id(81),
                TotalChanges = committed.Count,
            },
            Changes = committed,
            WasExisting = false,
        };

        var privilege = new Mock<IPrivilegePathEngine>(MockBehavior.Strict);
        privilege.Setup(e => e.RunAsync(
                It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>(), It.IsAny<PrivilegePathEngineOptions?>()))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
        var capability = new Mock<ICapabilityToFlowEngine>(MockBehavior.Strict);
        capability.Setup(e => e.RunAsync(
                It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>()))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
        var toxic = new Mock<IToxicCombinationEngine>(MockBehavior.Strict);
        toxic.Setup(e => e.RunAsync(
                It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>()))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
        var audit = new Mock<IAuditService>(MockBehavior.Strict);
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var runner = new SecureNowArchitectNeighborhoodRunner(
            snapshots.Object,
            new SecureNowArchitectPathCarryForwardService(incremental.Repository.Object),
            privilege.Object,
            engine,
            capability.Object,
            toxic.Object,
            audit.Object,
            NullLogger<SecureNowArchitectNeighborhoodRunner>.Instance);

        SecureNowReassessmentJournalWindow journalWindow = new(journal, clock);
        SecureNowReassessmentJournalWindow.ChangedDeliveryBinding? delivery = await journalWindow.ConfirmChangedDeliveryAsync(
            ProjectSnapshotScopeKey.Create(project, Id(81)), Id(80), Guid.Parse(Subscription), diffId, TimeSpan.FromHours(24),
            CancellationToken.None);
        Assert.NotNull(delivery);
        Assert.False(delivery.WholeScopeRequired);
        Assert.Equal(capturedUtc, delivery.ObservedUtc.UtcDateTime);
        Assert.Equal(target.Header.CapturedUtc, delivery.ObservedUtc.UtcDateTime);

        (AzureInventorySnapshotPostMaterializeCoordinator coordinator, SecureNowAnalysisRecoveryJob job) =
            BuildVersionedCoordinator(snapshots.Object, diff, dependencies, checkpoints.Object, clock, journal, runner,
                privilege, toxic, Id(80), Id(81));

        await coordinator.ResumeJobAsync(job, CancellationToken.None);

        Assert.Equal("neighborhood_recompute", admittedPlan);
        (string From, string Kind, string To)[] expected =
        [
            (PublicIp, "EXPOSES", Bridge),
            (Bridge, "CONNECTS_TO", Terminal),
        ];
        var incrementalObserved = AssertPath(incremental, expected, Id(81));

        var full = new ObservedPaths();
        Assert.True((await CreateEngine(Snapshots(target), full).RunAsync(Scope, Id(81), Actor, CancellationToken.None)).Succeeded);
        Assert.Equal(incrementalObserved, AssertPath(full, expected, Id(81)));
        privilege.VerifyAll();
        toxic.VerifyAll();
    }

    private static SecureNowAnalysisRecoveryJob BuildVersionedJob(FakeTimeProvider clock, Guid targetSnapshotId)
    {
        var policy = new AnalysisStageExecutionOptions
        {
            EnableDurableSecureNowRecovery = true,
            EnableDependencyAwareAnalysisReuse = true,
            SecureNowReuseMaxAgeHours = 24,
        };
        var bootstrap = new SecureNowAnalysisDurableRecovery(
            Mock.Of<ISecureNowAnalysisRecoveryJobs>(),
            Mock.Of<IAnalysisRecoveryRepository>(),
            OptionsMonitor(policy),
            clock,
            NullLogger<SecureNowAnalysisDurableRecovery>.Instance);
        SecureNowAnalysisRecoveryAdmission admission = bootstrap.PrepareAdmission(fullRecompute: false)!;
        return new SecureNowAnalysisRecoveryJob
        {
            TenantId = Scope.TenantId,
            WorkspaceId = Scope.WorkspaceId,
            ProjectId = Scope.ProjectId,
            SnapshotId = targetSnapshotId,
            SubscriptionId = Subscription,
            FullRecompute = false,
            InputVersion = admission.InputVersion,
            AdmittedUtc = clock.GetUtcNow().UtcDateTime,
            DeadlineUtc = clock.GetUtcNow().UtcDateTime.AddHours(1),
        };
    }

    private static (AzureInventorySnapshotPostMaterializeCoordinator Coordinator, SecureNowAnalysisRecoveryJob Job) BuildVersionedCoordinator(
        IAzureInventorySnapshotRepository snapshots,
        AzureInventoryDiffComputeResult diff,
        SecureNowDependencyInputs dependencies,
        IAnalysisRecoveryRepository checkpoints,
        FakeTimeProvider clock,
        IInventoryChangeJournal journal,
        ISecureNowArchitectNeighborhoodRunner runner,
        Mock<IPrivilegePathEngine> privilege,
        Mock<IToxicCombinationEngine> toxic,
        Guid priorSnapshotId,
        Guid targetSnapshotId)
    {
        var policy = new AnalysisStageExecutionOptions
        {
            EnableDurableSecureNowRecovery = true,
            EnableDependencyAwareAnalysisReuse = true,
            SecureNowReuseMaxAgeHours = 24,
            RecoveryMaxAttempts = 3,
        };
        var job = BuildVersionedJob(clock, targetSnapshotId);
        var jobs = new Mock<ISecureNowAnalysisRecoveryJobs>(MockBehavior.Strict);
        jobs.Setup(j => j.TryGetAsync(ProjectScopeKey.From(Scope), job.SnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(job);
        jobs.Setup(j => j.RecordOutcomeAsync(job, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var durable = new SecureNowAnalysisDurableRecovery(
            jobs.Object, checkpoints, OptionsMonitor(policy), clock, NullLogger<SecureNowAnalysisDurableRecovery>.Instance);

        var diffService = new Mock<IAzureInventoryDiffService>(MockBehavior.Strict);
        diffService.Setup(service => service.ComputeAndPersistDiffAsync(
                It.IsAny<ScopeContext>(), priorSnapshotId, targetSnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(diff);
        var reachability = new Mock<IIntendedReachabilityEngine>(MockBehavior.Strict);
        reachability.Setup(engine => engine.RunAsync(It.IsAny<ScopeContext>(), targetSnapshotId, Actor, It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>(), It.IsAny<PrivilegePathEngineOptions?>()))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
        var capability = new Mock<ICapabilityToFlowEngine>(MockBehavior.Strict);
        capability.Setup(engine => engine.RunAsync(It.IsAny<ScopeContext>(), targetSnapshotId, Actor, It.IsAny<CancellationToken>(),
                It.IsAny<SecureNowArchitectEngineRunScope?>()))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
        var shared = new Mock<ISharedControlBlastRadiusEngine>(MockBehavior.Strict);
        shared.Setup(engine => engine.RunAsync(It.IsAny<ScopeContext>(), targetSnapshotId, Actor, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
        var drift = new Mock<IFourRealityDriftEngine>(MockBehavior.Strict);
        drift.Setup(engine => engine.RunAsync(It.IsAny<ScopeContext>(), targetSnapshotId, Actor, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
        var ranking = new Mock<IPathRankingEngine>(MockBehavior.Strict);
        ranking.Setup(engine => engine.RunAsync(It.IsAny<ScopeContext>(), targetSnapshotId, Actor, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PathRankingEngineResult { Succeeded = true });
        var cuts = new Mock<ICutPointAnalysisEngine>(MockBehavior.Strict);
        cuts.Setup(engine => engine.RunAsync(It.IsAny<ScopeContext>(), targetSnapshotId, Actor, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CutPointAnalysisEngineResult { Succeeded = true });
        var routing = new Mock<ISecurityEvidencePathRoutingSyncService>(MockBehavior.Strict);
        routing.Setup(service => service.SyncSnapshotAsync(It.IsAny<ScopeContext>(), targetSnapshotId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        AzureInventorySnapshotPostMaterializeCoordinator coordinator = new(
            snapshots, diffService.Object,
            Options.Create(new SecureNowArchitectNeighborhoodOptions { FullRecompute = false }),
            runner, privilege.Object, reachability.Object, toxic.Object, capability.Object,
            shared.Object, drift.Object, ranking.Object, cuts.Object, routing.Object,
            OptionsMonitor(policy), clock, durable, dependencies, journal);
        return (coordinator, job);
    }

    private static Mock<IAnalysisRecoveryRepository> CreateVersionedCheckpointStore(Action<string?> onReusePlanPinned)
    {
        Dictionary<AnalysisRecoveryStageKey, AnalysisRecoveryClaim> saved = [];
        Mock<IAnalysisRecoveryRepository> store = new(MockBehavior.Strict);
        store.Setup(repository => repository.ReadAsync(It.IsAny<AnalysisRecoveryStageKey>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnalysisRecoveryStageKey key, CancellationToken _) => saved.GetValueOrDefault(key));
        store.Setup(repository => repository.ClaimAsync(
                It.IsAny<AnalysisRecoveryStageKey>(), It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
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
            .ReturnsAsync((AnalysisRecoveryStageKey key, Guid _, long fence, string output, IArchLucidUnitOfWork? _, CancellationToken _) =>
            {
                if (key.Stage == "securenow.reuse_plan")
                    onReusePlanPinned(JsonSerializer.Deserialize<string>(output));
                saved[key] = new AnalysisRecoveryClaim
                {
                    State = "succeeded",
                    InputVersion = saved[key].InputVersion,
                    ResultReference = output,
                    Attempts = 1,
                    Fence = fence,
                };
                return true;
            });
        store.Setup(repository => repository.RenewAsync(
                It.IsAny<AnalysisRecoveryStageKey>(), It.IsAny<Guid>(), It.IsAny<long>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        store.Setup(repository => repository.ReleaseAsync(
                It.IsAny<AnalysisRecoveryStageKey>(), It.IsAny<Guid>(), It.IsAny<long>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        return store;
    }

    private static IOptionsMonitor<T> OptionsMonitor<T>(T value)
    {
        var options = new Mock<IOptionsMonitor<T>>();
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

}