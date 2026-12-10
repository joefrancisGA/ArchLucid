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
    public async Task Versioned_coalesced_relationship_additions_use_neighborhood_recompute_and_match_full_oracle()
    {
        Guid priorSnapshotId = Id(90);
        Guid targetSnapshotId = Id(93);
        var clock = new FakeTimeProvider(Now);
        var prior = EarlierCapture(Capture(priorSnapshotId, added: false, ingress: false));
        var combined = Capture(targetSnapshotId, added: true, capturedMinutesAgo: 0);
        DateTime capturedUtc = combined.Header.CapturedUtc
            ?? throw new InvalidOperationException("Target capture time is required for journal binding.");
        var snapshots = Snapshots(prior, combined);
        snapshots.Setup(repository => repository.TryGetPriorMaterializedSnapshotIdAsync(
                It.Is<ScopeContext>(s => SameScope(s)), Subscription, targetSnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(priorSnapshotId);

        var incremental = new ObservedPaths();
        var engine = CreateEngine(snapshots, incremental);
        Assert.True((await engine.RunAsync(Scope, priorSnapshotId, Actor, CancellationToken.None)).Succeeded);
        Assert.Empty(incremental.Paths);

        List<AzureInventoryChangeRecord> changes = AzureInventoryDiffComparer.Compare(
            prior, combined, priorSnapshotId, targetSnapshotId).ToList();
        Assert.Equal(2, changes.Count);
        Assert.All(changes, change => Assert.Equal(AzureInventoryChangeType.RelationshipAdded, change.ChangeType));

        Guid diffId = Id(94);
        List<AzureInventoryChangeRecord> committed = [];
        List<InventoryChangeReceipt> journalReceipts = [];

        foreach (AzureInventoryChangeRecord change in changes)
        {
            string azureResourceId = change.AzureResourceId
                ?? throw new InvalidOperationException("Azure resource id is required for journal receipts.");
            Guid cloudResourceId = RequireCloudResourceId(combined, azureResourceId);
            committed.Add(new()
            {
                ChangeId = change.ChangeId,
                DiffId = diffId,
                SnapshotAId = priorSnapshotId,
                SnapshotBId = targetSnapshotId,
                ChangeType = change.ChangeType,
                CloudResourceId = cloudResourceId,
                AzureResourceId = change.AzureResourceId,
                ProvenanceKind = change.ProvenanceKind,
                Property = change.Property,
                OldValue = change.OldValue,
                NewValue = change.NewValue,
            });
            journalReceipts.Add(new InventoryChangeReceipt(
                Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(change.ChangeId.ToByteArray())).ToLowerInvariant(),
                change.ChangeId,
                cloudResourceId,
                change.AzureResourceId,
                change.ChangeType,
                change.ProvenanceKind));
        }

        var project = ProjectScopeKey.From(Scope);
        var journalPage = new InventoryChangeJournalPage(
            ProjectSnapshotScopeKey.Create(project, targetSnapshotId),
            priorSnapshotId,
            diffId,
            Guid.Parse(Subscription),
            new DateTimeOffset(capturedUtc, TimeSpan.Zero),
            clock.GetUtcNow(),
            InventoryChangeOrder.Ordered,
            true,
            journalReceipts.Count,
            journalReceipts);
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
        diagrams.Setup(repository => repository.ListBySnapshotAsync(project.TenantId, targetSnapshotId, It.IsAny<CancellationToken>()))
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
        string pinnedConfiguration = (await dependencies.ConfigurationAsync(project, targetSnapshotId, CancellationToken.None)).Paths;
        Assert.NotNull(await dependencies.CreateReceiptAsync(Scope, prior.Header, pinnedConfiguration, 24, true, CancellationToken.None));

        var diff = new AzureInventoryDiffComputeResult
        {
            Succeeded = true,
            ConsumerFanOutSucceeded = true,
            DiffId = diffId,
            Summary = new AzureInventoryDiffSummaryRecord
            {
                DiffId = diffId,
                SnapshotAId = priorSnapshotId,
                SnapshotBId = targetSnapshotId,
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
            ProjectSnapshotScopeKey.Create(project, targetSnapshotId),
            priorSnapshotId,
            Guid.Parse(Subscription),
            diffId,
            TimeSpan.FromHours(24),
            CancellationToken.None);
        Assert.NotNull(delivery);
        Assert.False(delivery.WholeScopeRequired);
        Assert.Equal(2, delivery.Changes.Count);

        (AzureInventorySnapshotPostMaterializeCoordinator coordinator, SecureNowAnalysisRecoveryJob job) =
            BuildVersionedCoordinator(snapshots.Object, diff, dependencies, checkpoints.Object, clock, journal, runner,
                privilege, toxic, priorSnapshotId, targetSnapshotId);

        await coordinator.ResumeJobAsync(job, CancellationToken.None);

        Assert.Equal("neighborhood_recompute", admittedPlan);
        (string From, string Kind, string To)[] expected =
        [
            (PublicIp, "EXPOSES", Bridge),
            (Bridge, "CONNECTS_TO", Terminal),
        ];
        var incrementalObserved = AssertPath(incremental, expected, targetSnapshotId);

        var full = new ObservedPaths();
        Assert.True((await CreateEngine(Snapshots(combined), full).RunAsync(Scope, targetSnapshotId, Actor, CancellationToken.None)).Succeeded);
        Assert.Equal(incrementalObserved, AssertPath(full, expected, targetSnapshotId));
        privilege.VerifyAll();
        toxic.VerifyAll();
    }

    private static Guid RequireCloudResourceId(AzureInventorySnapshotDetailReadModel capture, string azureResourceId) =>
        capture.Resources.Single(resource => resource.AzureResourceId == azureResourceId).CloudResourceId
            ?? throw new InvalidOperationException($"Cloud resource id is required for {azureResourceId}.");
}