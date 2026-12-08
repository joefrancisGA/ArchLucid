using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Application.InfraEvidence.SecurityAssetAssertions;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed partial class SecureNowArchitectProductReachabilityShadowTests
{
    private const string Prefix = "/subscriptions/11111111-1111-1111-1111-111111111111/resourcegroups/rg/providers/";
    private const string PublicIp = Prefix + "microsoft.network/publicipaddresses/entry";
    private const string Bridge = Prefix + "microsoft.network/networkinterfaces/bridge";
    private const string Terminal = Prefix + "microsoft.storage/storageaccounts/target";
    private const string Disconnected = Prefix + "microsoft.storage/storageaccounts/other";
    private const string Subscription = "11111111-1111-1111-1111-111111111111";
    private const string Actor = SecureNowArchitectConstants.SystemActorId;
    private const string Configuration = "fnd086-path-policy-v1";
    private static readonly DateTimeOffset Now = new(2026, 11, 27, 18, 0, 0, TimeSpan.Zero);
    private static readonly ScopeContext Scope = new() { TenantId = Id(1), WorkspaceId = Id(2), ProjectId = Id(3) };

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Added_relationship_discovers_the_same_new_reachability_as_an_independent_full_run(bool existingReachability)
    {
        var before = Capture(Id(10), added: false, existingReachability: existingReachability);
        var after = Capture(Id(11), added: true, existingReachability: existingReachability);
        var snapshots = Snapshots(before, after);
        var incremental = new ObservedPaths();
        var full = new ObservedPaths();
        var engine = CreateEngine(snapshots, incremental);

        var initial = await engine.RunAsync(Scope, before.Header.SnapshotId, Actor, CancellationToken.None);
        Assert.True(initial.Succeeded);
        Assert.Equal(existingReachability ? 1 : 0, initial.PathsDiscovered);
        if (existingReachability)
            Assert.Equal(Disconnected, Assert.Single(incremental.Findings).ExternalResourceId);
        else
            Assert.Empty(incremental.Paths);
        Assert.Empty(incremental.Coverage[before.Header.SnapshotId]);

        var changes = AzureInventoryDiffComparer.Compare(before, after, before.Header.SnapshotId, after.Header.SnapshotId);
        var added = Assert.Single(changes);
        Assert.Equal(AzureInventoryChangeType.RelationshipAdded, added.ChangeType);
        Assert.Equal(Bridge, added.AzureResourceId);
        Assert.Equal(Terminal, added.NewValue);

        var privilege = new Mock<IPrivilegePathEngine>();
        privilege.Setup(e => e.RunAsync(Scope, after.Header.SnapshotId, Actor, It.IsAny<CancellationToken>(),
                It.Is<SecureNowArchitectEngineRunScope>(s => !s.IsFullEstate), null))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
        var capability = new Mock<ICapabilityToFlowEngine>();
        capability.Setup(e => e.RunAsync(Scope, after.Header.SnapshotId, Actor, It.IsAny<CancellationToken>(),
                It.Is<SecureNowArchitectEngineRunScope>(s => !s.IsFullEstate)))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
        var toxic = new Mock<IToxicCombinationEngine>();
        toxic.Setup(e => e.RunAsync(Scope, after.Header.SnapshotId, Actor, It.IsAny<CancellationToken>(),
                It.Is<SecureNowArchitectEngineRunScope>(s => !s.IsFullEstate)))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
        Mock<IAuditService> audit = new();
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var runner = new SecureNowArchitectNeighborhoodRunner(snapshots.Object,
            new SecureNowArchitectPathCarryForwardService(incremental.Repository.Object), privilege.Object,
            engine, capability.Object, toxic.Object, audit.Object, NullLogger<SecureNowArchitectNeighborhoodRunner>.Instance);
        Mock<IScopeContextProvider> scoped = new();
        scoped.Setup(p => p.GetCurrentScope()).Returns(Scope);
        var consumer = new SecureNowArchitectDiffConsumer(scoped.Object,
            Options.Create(new SecureNowArchitectNeighborhoodOptions { FullRecompute = false }), runner);

        await consumer.OnDiffComputedAsync(new AzureInventoryDiffSummaryRecord
        {
            DiffId = Id(12), SnapshotAId = before.Header.SnapshotId, SnapshotBId = after.Header.SnapshotId,
            SubscriptionId = Subscription, TotalChanges = changes.Count,
        }, changes, CancellationToken.None);

        // New engine and repository, same immutable after capture. No incremental path row is visible.
        var clean = await CreateEngine(Snapshots(after), full).RunAsync(Scope, after.Header.SnapshotId, Actor, CancellationToken.None);
        Assert.True(clean.Succeeded);
        int pathCount = existingReachability ? 2 : 1;
        Assert.Equal(pathCount, clean.PathsDiscovered);
        Assert.Equal(pathCount, clean.PathsPersisted);

        // Independent worked answer. The new edge joins the only ingress to the only reachable asset.
        (string From, string Kind, string To)[] expected =
        [
            (PublicIp, "EXPOSES", Bridge),
            (Bridge, "CONNECTS_TO", Terminal),
        ];
        foreach (var store in new[] { incremental, full })
        {
            var paths = store.Paths.Where(path => path.Path.SnapshotId == after.Header.SnapshotId).ToArray();
            Assert.Equal(pathCount, paths.Length);
            Assert.All(paths, path => Assert.Equal(PathKind.IntendedReachability, path.Path.PathKind));
            Assert.Empty(store.Coverage[after.Header.SnapshotId]);
            AssertPathTo(Terminal, expected);
            if (existingReachability)
                AssertPathTo(Disconnected, [(PublicIp, "EXPOSES", Bridge), (Bridge, "CONNECTS_TO", Disconnected)]);

            void AssertPathTo(string resource, (string From, string Kind, string To)[] hopsExpected)
            {
                var path = Assert.Single(paths, row => row.Hops.OrderBy(h => h.HopOrdinal).Last().ToNodeId == resource);
                Assert.All(path.Hops, hop => Assert.Equal(ProvenanceKind.ObservedFact, hop.ProvenanceKind));
                Assert.Equal(hopsExpected,
                    path.Hops.OrderBy(h => h.HopOrdinal).Select(h => (h.FromNodeId, h.EdgeType, h.ToNodeId)).ToArray());
                Assert.Equal(resource, Assert.Single(store.Findings, finding => finding.PathId == path.Path.PathId).ExternalResourceId);
            }
        }
        Assert.Contains(before.Header.SnapshotId, incremental.ReadSnapshotIds);
        Assert.Empty(full.ReadSnapshotIds);
    }

    [Fact]
    public async Task Journaled_relationship_removal_denies_unchanged_reuse_and_matches_independent_full_run()
    {
        var before = Capture(Id(60), added: true, existingReachability: true, capturedMinutesAgo: 2);
        var after = Capture(Id(61), added: false, existingReachability: true);
        var snapshots = Snapshots(before, after);
        var incremental = new ObservedPaths();
        var engine = CreateEngine(snapshots, incremental);

        var initial = await engine.RunAsync(Scope, Id(60), Actor, CancellationToken.None);
        Assert.True(initial.Succeeded);
        Assert.Equal(2, initial.PathsPersisted);
        Assert.Equal(new[] { Disconnected, Terminal },
            incremental.Findings.Select(finding => finding.ExternalResourceId).Order(StringComparer.Ordinal));

        var diff = AzureInventoryDiffComparer.Compare(before, after, Id(60), Id(61));
        var dropped = Assert.Single(diff);
        Assert.Equal(AzureInventoryChangeType.RelationshipRemoved, dropped.ChangeType);
        Assert.Equal(Bridge, dropped.AzureResourceId);
        Assert.Equal(Terminal, dropped.OldValue);
        Assert.Null(dropped.NewValue);

        var privilege = new Mock<IPrivilegePathEngine>(MockBehavior.Strict);
        privilege.Setup(e => e.RunAsync(Scope, Id(61), Actor, It.IsAny<CancellationToken>(),
                It.Is<SecureNowArchitectEngineRunScope>(s => !s.IsFullEstate), null))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
        var capability = new Mock<ICapabilityToFlowEngine>(MockBehavior.Strict);
        capability.Setup(e => e.RunAsync(Scope, Id(61), Actor, It.IsAny<CancellationToken>(),
                It.Is<SecureNowArchitectEngineRunScope>(s => !s.IsFullEstate)))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
        var toxic = new Mock<IToxicCombinationEngine>(MockBehavior.Strict);
        toxic.Setup(e => e.RunAsync(Scope, Id(61), Actor, It.IsAny<CancellationToken>(),
                It.Is<SecureNowArchitectEngineRunScope>(s => !s.IsFullEstate)))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
        var audit = new Mock<IAuditService>(MockBehavior.Strict);
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var runner = new SecureNowArchitectNeighborhoodRunner(snapshots.Object,
            new SecureNowArchitectPathCarryForwardService(incremental.Repository.Object), privilege.Object,
            engine, capability.Object, toxic.Object, audit.Object, NullLogger<SecureNowArchitectNeighborhoodRunner>.Instance);
        var scoped = new Mock<IScopeContextProvider>(MockBehavior.Strict);
        scoped.Setup(p => p.GetCurrentScope()).Returns(Scope);
        var consumer = new SecureNowArchitectDiffConsumer(scoped.Object,
            Options.Create(new SecureNowArchitectNeighborhoodOptions { FullRecompute = false }), runner);

        var summary = new AzureInventoryDiffSummaryRecord
        {
            DiffId = Id(62), SnapshotAId = Id(60), SnapshotBId = Id(61), SubscriptionId = Subscription,
            TotalChanges = diff.Count, CreatedUtc = Now.UtcDateTime,
        };
        // Model the durable IE-06 row with the diff ID assigned at persistence.
        IReadOnlyList<AzureInventoryChangeRecord> committed =
        [
            new()
            {
                ChangeId = dropped.ChangeId, DiffId = summary.DiffId,
                SnapshotAId = dropped.SnapshotAId, SnapshotBId = dropped.SnapshotBId,
                ChangeType = dropped.ChangeType, CloudResourceId = dropped.CloudResourceId,
                AzureResourceId = dropped.AzureResourceId, ProvenanceKind = dropped.ProvenanceKind,
                Property = dropped.Property, OldValue = dropped.OldValue, NewValue = dropped.NewValue,
            },
        ];
        var persisted = new Mock<IAzureInventoryDiffRepository>(MockBehavior.Strict);
        persisted.Setup(r => r.TryGetByDiffIdAsync(It.Is<ScopeContext>(s => SameScope(s)), summary.DiffId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(summary);
        persisted.Setup(r => r.ListChangesByDiffIdPagedAsync(It.Is<ScopeContext>(s => SameScope(s)), summary.DiffId, 1, 100, null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((committed, committed.Count));
        var journal = new SecureNowReassessmentJournalWindow(
            new InventoryChangeJournal(snapshots.Object, persisted.Object, scoped.Object), new FakeTimeProvider(Now));
        var target = ProjectSnapshotScopeKey.Create(ProjectScopeKey.From(Scope), Id(61));
        Guid subscriptionId = Guid.Parse(Subscription);
        var window = await journal.ReadAsync(target, Id(60), subscriptionId, [summary.DiffId],
            TimeSpan.FromHours(1), TimeSpan.FromMinutes(5), CancellationToken.None);
        Assert.Null(window.Rejection);
        Assert.True(window.WholeScopeRequired); // The versioned coordinator must not take the unchanged fast path.
        var receipt = Assert.Single(Assert.Single(window.Transitions).Changes);
        Assert.Equal(dropped.ChangeId, receipt.ChangeId);
        Assert.Equal(AzureInventoryChangeType.RelationshipRemoved, receipt.Kind);
        Assert.Null(await journal.ConfirmUnchangedAsync(target, Id(60), subscriptionId, summary.DiffId,
            TimeSpan.FromHours(1), CancellationToken.None));

        // The separately configured legacy shadow consumes the same exact persisted delta.
        await consumer.OnDiffComputedAsync(summary, committed, CancellationToken.None);

        var full = new ObservedPaths();
        var fromScratch = await CreateEngine(Snapshots(after), full).RunAsync(Scope, Id(61), Actor, CancellationToken.None);
        Assert.True(fromScratch.Succeeded);
        Assert.Equal(1, fromScratch.PathsPersisted);

        // The deleted edge must not reappear after carry-forward. The sibling still has both original hops.
        (string From, string Kind, string To)[] expected =
            [(PublicIp, "EXPOSES", Bridge), (Bridge, "CONNECTS_TO", Disconnected)];
        foreach (var store in new[] { incremental, full })
        {
            var path = Assert.Single(store.Paths, row => row.Path.SnapshotId == Id(61));
            Assert.Equal(PathKind.IntendedReachability, path.Path.PathKind);
            Assert.All(path.Hops, hop => Assert.Equal(ProvenanceKind.ObservedFact, hop.ProvenanceKind));
            Assert.Equal(expected, path.Hops.OrderBy(h => h.HopOrdinal)
                .Select(h => (h.FromNodeId, h.EdgeType, h.ToNodeId)).ToArray());
            Assert.Equal(Disconnected, Assert.Single(store.Findings, finding => finding.PathId == path.Path.PathId).ExternalResourceId);
            Assert.Empty(store.Coverage[Id(61)]);
        }
        Assert.Equal(2, incremental.Paths.Count(row => row.Path.SnapshotId == Id(60)));
        Assert.Contains(Id(60), incremental.ReadSnapshotIds);
        Assert.Empty(full.ReadSnapshotIds);
        privilege.VerifyAll();
        toxic.VerifyAll();
    }

    [Fact]
    public async Task An_actual_empty_witness_is_reusable_only_with_complete_unchanged_evidence()
    {
        var before = Capture(Id(20), added: false);
        var complete = Capture(Id(21), added: false);
        var incomplete = Capture(Id(22), added: false, incomplete: true);
        var changed = Capture(Id(23), added: true);
        var snapshots = Snapshots(before, complete, incomplete, changed);
        var observed = new ObservedPaths();
        var empty = await CreateEngine(snapshots, observed).RunAsync(Scope, before.Header.SnapshotId, Actor, CancellationToken.None);
        Assert.True(empty.Succeeded);
        Assert.Equal(0, empty.PathsDiscovered);
        Assert.Empty(observed.Paths);
        Assert.Empty(observed.Coverage[before.Header.SnapshotId]);
        Mock<IAnalysisRecoveryRepository> checkpoints = new(MockBehavior.Strict);
        var inputs = new SecureNowDependencyInputs(new AnalysisDependencyConfiguration(new ConfigurationBuilder().Build()),
            snapshots.Object, observed.Repository.Object, observed.SearchCoverage.Object,
            Mock.Of<ISecurityAssetAssertionResolver>(), Mock.Of<ISecurityEvidencePathRankRepository>(),
            Mock.Of<IRemediationPatternRepository>(), checkpoints.Object,
            Mock.Of<IArchitectureDiagramReconciliationRepository>(), new FakeTimeProvider(Now));
        var receipt = await inputs.CreateReceiptAsync(Scope, before.Header, Configuration, 24, true, CancellationToken.None);
        Assert.NotNull(receipt);
        Assert.Equal(SecureNowDependencyReceipt.CurrentSchema, receipt.Schema);
        var key = new AnalysisRecoveryStageKey(ProjectScopeKey.From(Scope), "securenow", before.Header.SnapshotId, "job");
        checkpoints.Setup(r => r.ReadAsync(key, CancellationToken.None)).ReturnsAsync(new AnalysisRecoveryClaim
        {
            State = "succeeded", ResultReference = JsonSerializer.Serialize(receipt),
        });

        Assert.Null(await inputs.CarryForwardRejectionAsync(Scope, complete.Header, before.Header.SnapshotId,
            Configuration, 24, CancellationToken.None));
        // The incomplete target presents the same graph and content hash as the complete one.
        Assert.Equal(complete.Header.ContentHashSha256, incomplete.Header.ContentHashSha256);
        Assert.Empty(AzureInventoryDiffComparer.Compare(before, incomplete, before.Header.SnapshotId, incomplete.Header.SnapshotId));
        Assert.Equal("incomplete_or_stale_inventory", await inputs.CarryForwardRejectionAsync(Scope, incomplete.Header,
            before.Header.SnapshotId, Configuration, 24, CancellationToken.None));
        Assert.Null(await inputs.CreateReceiptAsync(Scope, incomplete.Header, Configuration, 24, true, CancellationToken.None));
        Assert.Equal("changed_inventory", await inputs.CarryForwardRejectionAsync(Scope, changed.Header,
            before.Header.SnapshotId, Configuration, 24, CancellationToken.None));
        checkpoints.Verify(r => r.ReadAsync(key, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task Coalesced_changes_find_a_new_path_even_though_either_change_alone_has_no_path()
    {
        var before = Capture(Id(40), added: false, ingress: false);
        var ingressOnly = Capture(Id(41), added: false);
        var targetOnly = Capture(Id(42), added: true, ingress: false);
        var combined = Capture(Id(43), added: true);
        var incrementalStore = new ObservedPaths();
        var snapshots = Snapshots(before, combined);
        var engine = CreateEngine(snapshots, incrementalStore);

        Assert.Equal(0, (await engine.RunAsync(Scope, before.Header.SnapshotId, Actor, CancellationToken.None)).PathsDiscovered);
        Assert.Empty(incrementalStore.Paths);
        Assert.Empty(incrementalStore.Findings);
        foreach (var control in new[] { ingressOnly, targetOnly })
        {
            var store = new ObservedPaths();
            var clean = await CreateEngine(Snapshots(control), store)
                .RunAsync(Scope, control.Header.SnapshotId, Actor, CancellationToken.None);
            Assert.True(clean.Succeeded);
            Assert.Equal(0, clean.PathsDiscovered);
            Assert.Empty(store.Paths);
            Assert.Empty(store.Findings);

            // The engine may omit dictionary entries for snapshots with no coverage records.
            // Validate "no coverage" without depending on dictionary-population side effects.
            if (store.Coverage.TryGetValue(control.Header.SnapshotId, out var coverage))
            {
                Assert.Empty(coverage);
            }
        }

        var first = Assert.Single(AzureInventoryDiffComparer.Compare(before, ingressOnly, Id(40), Id(41)));
        var second = Assert.Single(AzureInventoryDiffComparer.Compare(before, targetOnly, Id(40), Id(42)));
        var changes = AzureInventoryDiffComparer.Compare(before, combined, Id(40), Id(43)).ToList();
        Assert.All(changes, change => Assert.Equal(AzureInventoryChangeType.RelationshipAdded, change.ChangeType));
        Assert.Equal(new[] { first, second }.Select(x => (x.AzureResourceId, x.NewValue)).Order(),
            changes.Select(x => (x.AzureResourceId, x.NewValue)).Order());

        var privilege = new Mock<IPrivilegePathEngine>(MockBehavior.Strict);
        privilege.Setup(e => e.RunAsync(Scope, Id(43), Actor, It.IsAny<CancellationToken>(),
                It.Is<SecureNowArchitectEngineRunScope>(s => !s.IsFullEstate), null))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
        var capability = new Mock<ICapabilityToFlowEngine>(MockBehavior.Strict);
        capability.Setup(e => e.RunAsync(Scope, Id(43), Actor, It.IsAny<CancellationToken>(),
                It.Is<SecureNowArchitectEngineRunScope>(s => !s.IsFullEstate)))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
        var toxic = new Mock<IToxicCombinationEngine>(MockBehavior.Strict);
        toxic.Setup(e => e.RunAsync(Scope, Id(43), Actor, It.IsAny<CancellationToken>(),
                It.Is<SecureNowArchitectEngineRunScope>(s => !s.IsFullEstate)))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
        var audit = new Mock<IAuditService>(MockBehavior.Strict);
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var runner = new SecureNowArchitectNeighborhoodRunner(snapshots.Object,
            new SecureNowArchitectPathCarryForwardService(incrementalStore.Repository.Object), privilege.Object,
            engine, capability.Object, toxic.Object, audit.Object, NullLogger<SecureNowArchitectNeighborhoodRunner>.Instance);
        var scoped = new Mock<IScopeContextProvider>();
        scoped.Setup(p => p.GetCurrentScope()).Returns(Scope);
        var consumer = new SecureNowArchitectDiffConsumer(scoped.Object,
            Options.Create(new SecureNowArchitectNeighborhoodOptions { FullRecompute = false }), runner);

        await consumer.OnDiffComputedAsync(new AzureInventoryDiffSummaryRecord
        {
            DiffId = Id(44), SnapshotAId = Id(40), SnapshotBId = Id(43),
            SubscriptionId = Subscription, TotalChanges = changes.Count,
        }, changes, CancellationToken.None);

        var fullStore = new ObservedPaths();
        var full = await CreateEngine(Snapshots(combined), fullStore)
            .RunAsync(Scope, Id(43), Actor, CancellationToken.None);
        Assert.True(full.Succeeded);
        Assert.Equal(1, full.PathsDiscovered);
        (string From, string Kind, string To)[] expected =
        [
            (PublicIp, "EXPOSES", Bridge),
            (Bridge, "CONNECTS_TO", Terminal),
        ];

        Assert.Equal(AssertPath(fullStore, expected, Id(43)), AssertPath(incrementalStore, expected, Id(43)));
        Assert.Contains(Id(40), incrementalStore.ReadSnapshotIds);
        Assert.Empty(fullStore.ReadSnapshotIds);
        privilege.VerifyAll();
        toxic.VerifyAll();
    }

    [Fact]
    public async Task Missing_predecessor_lineage_cannot_authorize_reuse_for_a_complete_capture()
    {
        // Identical graph content is not enough to reuse a previous result without a succeeded scoped receipt.
        var before = Capture(Id(50), added: true);
        var target = Capture(Id(51), added: true);
        var snapshots = Snapshots(before, target);
        var missingLineageStore = new ObservedPaths();
        var checkpoints = new Mock<IAnalysisRecoveryRepository>(MockBehavior.Strict);
        var key = new AnalysisRecoveryStageKey(ProjectScopeKey.From(Scope), "securenow", Id(50), "job");
        checkpoints.Setup(r => r.ReadAsync(key, CancellationToken.None)).ReturnsAsync((AnalysisRecoveryClaim?)null);
        var inputs = new SecureNowDependencyInputs(new AnalysisDependencyConfiguration(new ConfigurationBuilder().Build()),
            snapshots.Object, missingLineageStore.Repository.Object, missingLineageStore.SearchCoverage.Object,
            Mock.Of<ISecurityAssetAssertionResolver>(), Mock.Of<ISecurityEvidencePathRankRepository>(),
            Mock.Of<IRemediationPatternRepository>(), checkpoints.Object,
            Mock.Of<IArchitectureDiagramReconciliationRepository>(), new FakeTimeProvider(Now));

        Assert.Empty(AzureInventoryDiffComparer.Compare(before, target, Id(50), Id(51)));
        var rejected = await inputs.VerifyCarryForwardAsync(Scope, target.Header, Id(50), Configuration, 24, CancellationToken.None);
        Assert.Equal("source_lineage_missing", rejected.Rejection);
        Assert.Null(rejected.Receipt);
        // Neither the old positive result nor an inferred negative result was reused.
        Assert.Empty(missingLineageStore.ReadSnapshotIds);
        Assert.Empty(missingLineageStore.Paths);

        var fullStore = new ObservedPaths();
        var full = await CreateEngine(Snapshots(target), fullStore)
            .RunAsync(Scope, Id(51), Actor, CancellationToken.None);
        Assert.True(full.Succeeded);
        Assert.Equal(1, full.PathsDiscovered);
        AssertPath(fullStore, [(PublicIp, "EXPOSES", Bridge), (Bridge, "CONNECTS_TO", Terminal)], Id(51));
        Assert.Empty(fullStore.ReadSnapshotIds);
    }

    private static (string From, string Kind, string To)[] AssertPath(
        ObservedPaths store, (string From, string Kind, string To)[] expected, Guid target)
    {
        var path = Assert.Single(store.Paths);
        Assert.Equal(target, path.Path.SnapshotId);
        Assert.Equal(PathKind.IntendedReachability, path.Path.PathKind);
        Assert.Empty(store.Coverage[target]);
        var finding = Assert.Single(store.Findings);
        Assert.Equal(Terminal, finding.ExternalResourceId);
        Assert.Equal<Guid?>(path.Path.PathId, finding.PathId);
        Assert.All(path.Hops, hop => Assert.Equal(ProvenanceKind.ObservedFact, hop.ProvenanceKind));
        var observed = path.Hops.OrderBy(h => h.HopOrdinal).Select(h => (h.FromNodeId, h.EdgeType, h.ToNodeId)).ToArray();
        Assert.Equal(expected, observed);
        return observed;
    }

    private static IntendedReachabilityEngine CreateEngine(Mock<IAzureInventorySnapshotRepository> snapshots, ObservedPaths observed) =>
        new(snapshots.Object, observed.Repository.Object, observed.Ingest.Object,
            NullLogger<IntendedReachabilityEngine>.Instance, observed.SearchCoverage.Object);

    private static bool SameScope(ScopeContext scope) => ProjectScopeKey.From(Scope)
        .Matches(scope.TenantId, scope.WorkspaceId, scope.ProjectId);

    private static Mock<IAzureInventorySnapshotRepository> Snapshots(params AzureInventorySnapshotDetailReadModel[] captures)
    {
        var repository = new Mock<IAzureInventorySnapshotRepository>(MockBehavior.Strict);
        foreach (var capture in captures)
        {
            repository.Setup(r => r.TryGetSnapshotDetailAsync(
                    It.Is<ScopeContext>(s => s.TenantId == Scope.TenantId && s.WorkspaceId == Scope.WorkspaceId &&
                        s.ProjectId == Scope.ProjectId), capture.Header.SnapshotId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(capture);
            repository.Setup(r => r.TryGetBySnapshotIdAsync(It.Is<ScopeContext>(s => SameScope(s)), capture.Header.SnapshotId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(capture.Header);
        }
        return repository;
    }

    private static AzureInventorySnapshotDetailReadModel Capture(Guid snapshotId, bool added, bool incomplete = false, bool ingress = true,
        bool existingReachability = false, int capturedMinutesAgo = 1)
    {
        List<AzureInventoryResourceRelationshipReadModel> edges = [];
        if (ingress)
            edges.Add(Edge(PublicIp, Bridge, GraphEdgeTypes.Exposes));
        if (added)
            edges.Add(Edge(Bridge, Terminal, GraphEdgeTypes.ConnectsTo));
        if (existingReachability)
            edges.Add(Edge(Bridge, Disconnected, GraphEdgeTypes.ConnectsTo));

        return new()
        {
            Header = new()
            {
                SnapshotId = snapshotId, TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId,
                ProjectId = Scope.ProjectId, SubscriptionId = Subscription, CapturedUtc = Now.UtcDateTime.AddMinutes(-capturedMinutesAgo),
                CaptureStatus = incomplete ? AzureInventoryCaptureStatus.Partial : AzureInventoryCaptureStatus.Succeeded,
                CaptureMethod = AzureInventoryCaptureMethod.CustomerScript, CaptureVersion = "fixture-v1",
                CollectorVersion = "fixture-collector-v1", ResourceCount = 4, RelationshipCount = edges.Count,
                CompletenessScore = incomplete ? 0.75m : 1m,
                ContentHashSha256 = SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n",
                    edges.Select(e => $"{e.FromAzureResourceId}|{e.RelationshipType}|{e.ToAzureResourceId}")))),
            },
            Resources =
            [
                Resource(30, PublicIp, "Microsoft.Network/publicIPAddresses"),
                Resource(31, Bridge, "Microsoft.Network/networkInterfaces"),
                Resource(32, Terminal, "Microsoft.Storage/storageAccounts"),
                Resource(33, Disconnected, "Microsoft.Storage/storageAccounts"),
            ],
            Relationships = edges,
        };

        AzureInventoryResourceRecord Resource(int id, string arm, string type) => new()
        {
            ResourceRowId = Id(id), CloudResourceId = Id(100 + id), AzureResourceId = arm,
            ResourceType = type, SnapshotId = snapshotId, TenantId = Scope.TenantId,
        };
    }

    private static AzureInventoryResourceRelationshipReadModel Edge(string from, string to, string kind) => new()
    {
        FromAzureResourceId = from, ToAzureResourceId = to, RelationshipType = kind, ProvenanceKind = ProvenanceKind.ObservedFact,
    };

    private static Guid Id(int id) => new(id, 0, 0, new byte[8]);

    private sealed class ObservedPaths
    {
        internal Mock<ISecurityEvidencePathRepository> Repository { get; } = new(MockBehavior.Strict);
        internal Mock<ISecurityEvidencePathSearchCoverageRepository> SearchCoverage { get; } = new(MockBehavior.Strict);
        internal Mock<IOperationalSecurityFindingIngestService> Ingest { get; } = new(MockBehavior.Strict);
        internal List<SecurityEvidencePathWithHops> Paths { get; } = [];
        internal List<OperationalSecurityFindingIngestItem> Findings { get; } = [];
        internal List<Guid> ReadSnapshotIds { get; } = [];
        internal Dictionary<Guid, IReadOnlyList<SecurityEvidencePathSearchCoverageRecord>> Coverage { get; } = [];

        internal ObservedPaths()
        {
            Repository.Setup(r => r.InsertBatchIfNotExistsAsync(
                    It.IsAny<IReadOnlyList<SecurityEvidencePathWithHops>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((IReadOnlyList<SecurityEvidencePathWithHops> writes, CancellationToken _) =>
                {
                    Assert.All(writes, w => Assert.True(ProjectScopeKey.From(Scope).Matches(
                        w.Path.TenantId, w.Path.WorkspaceId, w.Path.ProjectId)));
                    Paths.AddRange(writes);
                    return writes.Select(w => new SecurityEvidencePathInsertResult { PathId = w.Path.PathId, Created = true }).ToArray();
                });
            Repository.Setup(r => r.ListWithHopsBySnapshotAsync(
                    It.Is<ProjectSnapshotScopeKey>(s => s.Project == ProjectScopeKey.From(Scope)), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ProjectSnapshotScopeKey key, CancellationToken _) =>
                {
                    ReadSnapshotIds.Add(key.SnapshotId);
                    return Paths.Where(p => p.Path.SnapshotId == key.SnapshotId).ToArray();
                });
            SearchCoverage.Setup(r => r.ReplaceForEngineAsync(
                    It.Is<ScopeContext>(s => SameScope(s)), It.IsAny<Guid>(), It.IsAny<string>(),
                    It.IsAny<IReadOnlyList<SecurityEvidencePathSearchCoverageRecord>>(), It.IsAny<CancellationToken>()))
                .Callback((ScopeContext _, Guid id, string _, IReadOnlyList<SecurityEvidencePathSearchCoverageRecord> rows, CancellationToken _) =>
                    Coverage[id] = rows)
                .Returns(Task.CompletedTask);
            SearchCoverage.Setup(r => r.ListBySnapshotAsync(
                    It.Is<ScopeContext>(s => SameScope(s)), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ScopeContext _, Guid id, CancellationToken _) =>
                    Coverage.TryGetValue(id, out IReadOnlyList<SecurityEvidencePathSearchCoverageRecord>? rows) ? rows : []);
            Ingest.Setup(r => r.IngestBatchAsync(
                    It.Is<ScopeContext>(s => SameScope(s)), It.IsAny<IReadOnlyList<OperationalSecurityFindingIngestItem>>(),
                    Actor, It.IsAny<CancellationToken>()))
                .ReturnsAsync((ScopeContext _, IReadOnlyList<OperationalSecurityFindingIngestItem> rows, string _, CancellationToken _) =>
                {
                    Findings.AddRange(rows);
                    return new OperationalSecurityFindingBatchIngestResult { IngestedCount = rows.Count };
                });
        }
    }
}
