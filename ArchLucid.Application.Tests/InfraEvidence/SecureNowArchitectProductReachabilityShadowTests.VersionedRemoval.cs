using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Application.InfraEvidence.SecurityAssetAssertions;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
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
    [Theory]
    [InlineData("exact", "equivalent", "intended_reachability_and_linked_findings")]
    [InlineData("changed-finding", "mismatch", "finding_projection_mismatch")]
    [InlineData("missing-actual", "mismatch", "path_or_hop_evidence_mismatch")]
    [InlineData("missing-predecessor", "inconclusive", "predecessor_receipt_unverified")]
    [InlineData("missing-affected-finding", "inconclusive", "prior_finding_or_evidence_unverified")]
    [InlineData("foreign-journal", "inconclusive", "exact_journal_receipt_unverified")]
    [InlineData("changed-full-evidence", "inconclusive", "full_path_receipt_changed")]
    [InlineData("wrong-target", "inconclusive", "target_binding_or_size")]
    [InlineData("coordinator-mismatch", "mismatch", "finding_projection_mismatch")]
    [InlineData("coordinator-unavailable", "inconclusive", "shadow_unavailable")]
    public async Task Versioned_removal_shadow_compares_only_read_only_exact_receipts(string variation, string outcome, string reason)
    {
        var prior = EarlierCapture(Capture(Id(71), added: true, existingReachability: true));
        var target = Capture(Id(72), added: false, existingReachability: true);
        var snapshotReads = Snapshots(prior, target);
        var stored = new ObservedPaths();
        var engine = CreateEngine(snapshotReads, stored);
        var project = ProjectScopeKey.From(Scope);

        Assert.True((await engine.RunAsync(Scope, prior.Header.SnapshotId, Actor, CancellationToken.None)).Succeeded);

        if (variation == "missing-actual")
            stored.Coverage[target.Header.SnapshotId] = [];
        else
            Assert.True((await engine.RunAsync(Scope, target.Header.SnapshotId, Actor, CancellationToken.None)).Succeeded);

        Assert.Equal(2, stored.Paths.Count(row => row.Path.SnapshotId == Id(71)));

        if (variation != "missing-actual")
        {
            Assert.Single(stored.Paths, row => row.Path.SnapshotId == Id(72));
            Assert.Equal(Disconnected, Assert.Single(stored.Findings, finding => finding.RawEvidenceReference == $"snapshot:{Id(72):D}").ExternalResourceId);
        }

        var indexedFindings = stored.Findings.Where(finding => variation != "missing-affected-finding"
                || finding.ExternalResourceId != Terminal).Select((finding, index) => new OperationalSecurityFindingRecord
        {
            FindingId = Id(750 + index), TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId,
            Provider = finding.Provider, SourceSystem = finding.SourceSystem, SourceFindingId = finding.SourceFindingId,
            ControlId = finding.ControlId, PathId = finding.PathId, CloudResourceId = finding.CloudResourceId,
            ExternalResourceId = finding.ExternalResourceId, ResourceType = finding.ResourceType, Description = finding.Description,
            RawEvidenceReference = finding.RawEvidenceReference, Severity = finding.Severity, BusinessCriticality = finding.BusinessCriticality,
            BlastRadius = finding.BlastRadius,
            Title = (variation is "changed-finding" or "coordinator-mismatch")
                && finding.RawEvidenceReference == $"snapshot:{Id(72):D}" ? "Wrong retained title" : finding.Title,
        }).ToArray();

        for (int i = 0; i < stored.Paths.Count; i++)
        {
            var row = stored.Paths[i];
            var header = row.Path;
            stored.Paths[i] = new(new SecurityEvidencePathRecord
            {
                PathId = header.PathId, TenantId = header.TenantId, WorkspaceId = header.WorkspaceId, ProjectId = header.ProjectId,
                SnapshotId = header.SnapshotId, PathKind = header.PathKind, PathConfidenceBand = header.PathConfidenceBand,
                CanonicalHopHashSha256 = SecurityEvidencePathCanonicalHash.ComputeSha256(row.Hops),
            }, row.Hops);
        }

        var scopedFindings = new Mock<IProjectScopedOperationalSecurityFindingRepository>(MockBehavior.Strict);
        scopedFindings.Setup(r => r.ListFindingIdsBySnapshotInScopeAsync(project, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProjectScopeKey _, Guid capture, CancellationToken _) =>
                (IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>)indexedFindings.Where(row => row.RawEvidenceReference == $"snapshot:{capture:D}")
                    .ToDictionary(row => row.PathId!.Value, row => (IReadOnlyList<Guid>)new[] { row.FindingId }));
        scopedFindings.Setup(r => r.ListByIdsInScopeAsync(project, It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProjectScopeKey _, IReadOnlyList<Guid> requested, CancellationToken _) =>
                indexedFindings.Where(row => requested.Contains(row.FindingId)).ToArray());

        var clock = new FakeTimeProvider(Now);
        var checkpoints = new Mock<IAnalysisRecoveryRepository>(MockBehavior.Strict);
        var assertions = new Mock<ISecurityAssetAssertionResolver>();
        assertions.Setup(r => r.GetActiveCrownJewelAssertionIdsAsync(project, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());
        var patterns = new Mock<IRemediationPatternRepository>();
        patterns.Setup(r => r.ListApprovedVersionsForTenantAsync(project.TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        var diagrams = new Mock<IArchitectureDiagramReconciliationRepository>();
        diagrams.Setup(r => r.ListBySnapshotAsync(project.TenantId, Id(72), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        var dependencies = new SecureNowDependencyInputs(new AnalysisDependencyConfiguration(new ConfigurationBuilder().Build()),
            snapshotReads.Object, stored.Repository.Object, stored.SearchCoverage.Object, assertions.Object,
            Mock.Of<ISecurityEvidencePathRankRepository>(), patterns.Object, checkpoints.Object, diagrams.Object, clock);
        string pinnedConfiguration = (await dependencies.ConfigurationAsync(project, Id(72), CancellationToken.None)).Paths;
        var predecessor = await dependencies.CreateReceiptAsync(Scope, prior.Header, pinnedConfiguration, 24, true, CancellationToken.None);
        var full = await dependencies.CreateReceiptAsync(Scope, target.Header, pinnedConfiguration, 24, true, CancellationToken.None);
        Assert.NotNull(predecessor);
        Assert.NotNull(full);
        checkpoints.Setup(repo => repo.ReadAsync(new AnalysisRecoveryStageKey(project, "securenow", Id(71), "job"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(variation == "missing-predecessor" ? null : new AnalysisRecoveryClaim
            {
                State = "succeeded", InputVersion = new string('a', 64), ResultReference = JsonSerializer.Serialize(predecessor),
            });

        var changes = AzureInventoryDiffComparer.Compare(prior, target, Id(71), Id(72));
        var removed = Assert.Single(changes);
        Assert.Equal("CONNECTS_TO", removed.Property);
        var journalProject = variation == "foreign-journal" ? ProjectScopeKey.Create(Scope.TenantId, Scope.WorkspaceId, Id(73)) : project;
        var journal = new Mock<IInventoryChangeJournal>(MockBehavior.Strict);
        journal.Setup(r => r.ReadAsync(project, Id(74), 1, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new InventoryChangeJournalPage(ProjectSnapshotScopeKey.Create(journalProject, Id(72)), Id(71), Id(74),
                Guid.Parse(Subscription), new DateTimeOffset(target.Header.CapturedUtc!.Value), Now,
                InventoryChangeOrder.Ordered, true, 1,
                [new(new string('b', 64), removed.ChangeId, removed.CloudResourceId, removed.AzureResourceId, removed.ChangeType, removed.ProvenanceKind)]));
        var diff = new AzureInventoryDiffComputeResult { Succeeded = true, ConsumerFanOutSucceeded = true, DiffId = Id(74), Changes = changes };
        var shadowOptions = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [SecureNowRelationshipRemovalShadow.SnapshotKey] = Id(72).ToString("D"),
        }).Build();
        var shadowMessages = new ShadowMessages();
        var shadow = new SecureNowRelationshipRemovalShadow(shadowOptions, journal.Object, snapshotReads.Object, dependencies, scopedFindings.Object, clock,
            shadowMessages);

        Assert.True(shadow.IsSelected(Id(72)));
        Assert.False(shadow.IsSelected(Id(71)));
        var beforePaths = stored.Paths.ToArray();
        var beforeFindings = stored.Findings.ToArray();

        if (variation == "changed-full-evidence")
            full = full with { Paths = new string('1', 64) };

        if (variation == "wrong-target")
            full = full with { SnapshotId = Id(78) };

        if (variation is "coordinator-mismatch" or "coordinator-unavailable")
        {
            if (variation == "coordinator-unavailable")
                journal.Setup(r => r.ReadAsync(project, Id(74), 1, 100, It.IsAny<CancellationToken>()))
                    .ThrowsAsync(new InvalidOperationException("Read fixture failed"));

            foreach (var capture in new[] { prior, target })
                snapshotReads.Setup(repo => repo.TryGetBySnapshotIdAsync(It.Is<ScopeContext>(s =>
                        project.Matches(s.TenantId, s.WorkspaceId, s.ProjectId)), capture.Header.SnapshotId, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(capture.Header);
            snapshotReads.Setup(repo => repo.TryGetPriorMaterializedSnapshotIdAsync(It.IsAny<ScopeContext>(), Subscription, Id(72), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Id(71));
            stored.SearchCoverage.Setup(repo => repo.ListBySnapshotAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ScopeContext _, Guid id, CancellationToken _) => stored.Coverage[id]);
            await RunVersionedRemovalFixtureAsync(project, snapshotReads.Object, diff, dependencies,
                checkpoints, clock, shadow, shadowMessages, full, outcome, reason);
        }
        else
        {
            var result = await shadow.CompareAsync(Scope, target.Header, Id(71), diff, full, 24, CancellationToken.None);
            Assert.Equal(reason, result.Reason);
            Assert.Equal(outcome, result.Outcome);
        }

        // The reported comparison never calls path, coverage, or finding writers.
        Assert.Equal(beforePaths, stored.Paths.ToArray());
        Assert.Equal(beforeFindings, stored.Findings.ToArray());
        Assert.Equal(variation == "missing-actual" ? 2 : 3, stored.Findings.Count);
    }

    private static async Task RunVersionedRemovalFixtureAsync(ProjectScopeKey scope, IAzureInventorySnapshotRepository snapshots,
        AzureInventoryDiffComputeResult diff, SecureNowDependencyInputs dependencies, Mock<IAnalysisRecoveryRepository> checkpoints,
        FakeTimeProvider clock, SecureNowRelationshipRemovalShadow shadow, ShadowMessages messages, SecureNowDependencyReceipt full,
        string outcome, string reason)
    {
        var options = Mock.Of<IOptionsMonitor<AnalysisStageExecutionOptions>>(o => o.CurrentValue ==
            new AnalysisStageExecutionOptions { EnableDurableSecureNowRecovery = true, EnableDependencyAwareAnalysisReuse = true });
        var jobs = new Mock<ISecureNowAnalysisRecoveryJobs>(MockBehavior.Strict);
        var durable = new SecureNowAnalysisDurableRecovery(jobs.Object, checkpoints.Object, options, clock,
            NullLogger<SecureNowAnalysisDurableRecovery>.Instance);
        var job = new SecureNowAnalysisRecoveryJob
        {
            TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
            SnapshotId = Id(72), SubscriptionId = Subscription, InputVersion = durable.PrepareAdmission(false)!.InputVersion,
            AdmittedUtc = Now.UtcDateTime.AddSeconds(-1), DeadlineUtc = Now.UtcDateTime.AddMinutes(1),
        };
        jobs.Setup(j => j.TryGetAsync(scope, job.SnapshotId, It.IsAny<CancellationToken>())).ReturnsAsync(job);
        jobs.Setup(j => j.RecordOutcomeAsync(job, AnalysisStageOutcome.Succeeded, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        checkpoints.Setup(r => r.ReadAsync(It.Is<AnalysisRecoveryStageKey>(key => key.RunId == Id(72)), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnalysisRecoveryClaim?)null);
        checkpoints.Setup(r => r.ClaimAsync(It.Is<AnalysisRecoveryStageKey>(key => key.Scope == scope && key.RunId == Id(72)),
                It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnalysisRecoveryStageKey _, string version, Guid owner, int _, int _, CancellationToken _) =>
                new AnalysisRecoveryClaim { State = "running", Owner = owner, InputVersion = version, Fence = 1, Attempts = 1 });
        string? admittedPlan = null;
        SecureNowDependencyReceipt? published = null;
        checkpoints.Setup(r => r.CompleteAsync(It.IsAny<AnalysisRecoveryStageKey>(), It.IsAny<Guid>(), 1, It.IsAny<string>(),
                null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnalysisRecoveryStageKey key, Guid _, long _, string reference, IArchLucidUnitOfWork? _, CancellationToken _) =>
            {
                if (key.Stage == "securenow.reuse_plan")
                    admittedPlan = JsonSerializer.Deserialize<string>(reference);

                if (key.Stage == "job")
                {
                    Assert.Contains($"Outcome={outcome} Reason={reason}", Assert.Single(messages.Entries), StringComparison.Ordinal);
                    published = JsonSerializer.Deserialize<SecureNowDependencyReceipt>(reference);
                }
                return true;
            });

        var diffService = new Mock<IAzureInventoryDiffService>(MockBehavior.Strict);
        diffService.Setup(r => r.ComputeAndPersistDiffAsync(It.IsAny<ScopeContext>(), Id(71), Id(72), It.IsAny<CancellationToken>()))
            .ReturnsAsync(diff);
        var runner = new Mock<ISecureNowArchitectNeighborhoodRunner>(MockBehavior.Strict);
        var reachability = new Mock<IIntendedReachabilityEngine>(MockBehavior.Strict);
        reachability.Setup(e => e.RunAsync(It.IsAny<ScopeContext>(), Id(72), Actor, It.IsAny<CancellationToken>(), null, null))
            .ReturnsAsync(new PrivilegePathEngineResult { Succeeded = true });
        var coordinator = new AzureInventorySnapshotPostMaterializeCoordinator(snapshots, diffService.Object,
            Options.Create(new SecureNowArchitectNeighborhoodOptions()), runner.Object,
            Mock.Of<IPrivilegePathEngine>(e => e.RunAsync(It.IsAny<ScopeContext>(), Id(72), Actor, It.IsAny<CancellationToken>(), null)
                == Task.FromResult(new PrivilegePathEngineResult { Succeeded = true })),
            reachability.Object,
            Mock.Of<IToxicCombinationEngine>(e => e.RunAsync(It.IsAny<ScopeContext>(), Id(72), Actor, It.IsAny<CancellationToken>(), null)
                == Task.FromResult(new PrivilegePathEngineResult { Succeeded = true })),
            Mock.Of<ICapabilityToFlowEngine>(e => e.RunAsync(It.IsAny<ScopeContext>(), Id(72), Actor, It.IsAny<CancellationToken>(), null)
                == Task.FromResult(new PrivilegePathEngineResult { Succeeded = true })),
            Mock.Of<ISharedControlBlastRadiusEngine>(e => e.RunAsync(It.IsAny<ScopeContext>(), Id(72), Actor, It.IsAny<CancellationToken>())
                == Task.FromResult(new PrivilegePathEngineResult { Succeeded = true })),
            Mock.Of<IFourRealityDriftEngine>(e => e.RunAsync(It.IsAny<ScopeContext>(), Id(72), Actor, It.IsAny<CancellationToken>())
                == Task.FromResult(new PrivilegePathEngineResult { Succeeded = true })),
            Mock.Of<IPathRankingEngine>(e => e.RunAsync(It.IsAny<ScopeContext>(), Id(72), Actor, It.IsAny<CancellationToken>())
                == Task.FromResult(new PathRankingEngineResult { Succeeded = true })),
            Mock.Of<ICutPointAnalysisEngine>(e => e.RunAsync(It.IsAny<ScopeContext>(), Id(72), Actor, It.IsAny<CancellationToken>())
                == Task.FromResult(new CutPointAnalysisEngineResult { Succeeded = true })),
            Mock.Of<ISecurityEvidencePathRoutingSyncService>(), options, clock, durable, dependencies,
            relationshipRemovalShadow: shadow);

        await coordinator.ResumeJobAsync(job, CancellationToken.None);

        Assert.Equal("full_recompute", admittedPlan);
        Assert.NotNull(published);
        Assert.Equal(full.Paths, published.Paths);
        Assert.Equal(full.Evidence, published.Evidence);
        Assert.Null(published.PriorPathReceiptSha256);
        reachability.Verify(e => e.RunAsync(It.IsAny<ScopeContext>(), Id(72), Actor, It.IsAny<CancellationToken>(), null, null), Times.Once);
        runner.VerifyNoOtherCalls();
        jobs.VerifyAll();
    }

    private sealed class ShadowMessages : ILogger<SecureNowRelationshipRemovalShadow>
    {
        public List<string> Entries { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Entries.Add(formatter(state, exception));
    }

    private static AzureInventorySnapshotDetailReadModel EarlierCapture(AzureInventorySnapshotDetailReadModel capture)
    {
        var header = capture.Header;
        return new()
        {
            Header = new()
            {
                SnapshotId = header.SnapshotId, TenantId = header.TenantId, WorkspaceId = header.WorkspaceId, ProjectId = header.ProjectId,
                SubscriptionId = header.SubscriptionId, CapturedUtc = Now.UtcDateTime.AddMinutes(-2), CaptureStatus = header.CaptureStatus,
                CaptureMethod = header.CaptureMethod, CaptureVersion = header.CaptureVersion, CollectorVersion = header.CollectorVersion,
                ResourceCount = header.ResourceCount, RelationshipCount = header.RelationshipCount,
                CompletenessScore = header.CompletenessScore, ContentHashSha256 = header.ContentHashSha256,
            },
            Resources = capture.Resources, Relationships = capture.Relationships,
        };
    }
}
