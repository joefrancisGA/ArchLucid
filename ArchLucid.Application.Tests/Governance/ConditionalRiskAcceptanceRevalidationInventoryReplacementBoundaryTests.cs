using ArchLucid.Application.Governance;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Governance.ConditionalRiskAcceptance;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Governance;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Interfaces;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceRevalidationInventoryReplacementBoundaryTests
{
    private const string ArmPath =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa";

    [Fact]
    public async Task Ordinary_inventory_update_keeps_waiver_covered_without_open_review()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        ScopeContext scopeContext = ToScopeContext(scope);
        Guid cloudResourceId = Guid.NewGuid();
        Guid riskExceptionId = Guid.NewGuid();
        RiskExceptionConditionalApprovalBasis basis = CreateBasis(scope, riskExceptionId, cloudResourceId);

        BoundaryHarness harness = CreateHarness(scope, riskExceptionId, basis);

        await harness.Listener.NotifyInventoryMaterializedAsync(
            scopeContext,
            inventorySnapshotId: Guid.NewGuid(),
            diff: new AzureInventoryDiffComputeResult
            {
                Succeeded = true,
                ConsumerFanOutSucceeded = true,
                Changes =
                [
                    OrdinaryPropertyChange(cloudResourceId, "properties.networkAcls.defaultAction", "Deny", "Allow"),
                ],
            });

        ConditionalRiskAcceptanceLifecycleSnapshot? snapshot =
            await harness.LifecycleStore.ReadSnapshotAsync(scope, riskExceptionId);

        snapshot.Should().NotBeNull();
        snapshot!.Outcome.Should().Be(ConditionalRiskAcceptanceLifecycleWireOutcome.Covered);
        snapshot.FindingSuppressed.Should().BeTrue();

        IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode> episodes =
            await harness.LifecycleStore.ListOpenEpisodesAsync(scope);

        episodes.Should().BeEmpty();

        harness.Reader.Verify(
            r => r.ReadLatestAsync(scope, riskExceptionId, basis.FindingId, It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);

        ConditionalApprovalHistoryRead approval =
            await harness.Reader.Object.ReadLatestAsync(scope, riskExceptionId, basis.FindingId);

        approval.Basis!.Revision.Should().Be(1);
        approval.Basis.AcceptedEvidenceSha256.Should().Be(basis.AcceptedEvidenceSha256);
    }

    [Fact]
    public async Task Confirmed_delete_and_recreate_invalidates_waiver_and_opens_one_review_while_preserving_approval_history()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        ScopeContext scopeContext = ToScopeContext(scope);
        Guid cloudResourceId = Guid.NewGuid();
        Guid riskExceptionId = Guid.NewGuid();
        RiskExceptionConditionalApprovalBasis basis = CreateBasis(scope, riskExceptionId, cloudResourceId);
        string originalSha = basis.AcceptedEvidenceSha256;

        BoundaryHarness harness = CreateHarness(scope, riskExceptionId, basis);

        await harness.Listener.NotifyInventoryMaterializedAsync(
            scopeContext,
            inventorySnapshotId: Guid.NewGuid(),
            diff: new AzureInventoryDiffComputeResult
            {
                Succeeded = true,
                ConsumerFanOutSucceeded = true,
                Changes =
                [
                    OrdinaryPropertyChange(cloudResourceId, "properties.supportsHttpsTrafficOnly", "false", "true"),
                    ConfirmedDeleteRecreateChange(cloudResourceId),
                ],
            });

        ConditionalRiskAcceptanceLifecycleSnapshot? snapshot =
            await harness.LifecycleStore.ReadSnapshotAsync(scope, riskExceptionId);

        snapshot.Should().NotBeNull();
        snapshot!.Outcome.Should().Be(ConditionalRiskAcceptanceLifecycleWireOutcome.ReviewRequired);
        snapshot.FindingSuppressed.Should().BeFalse();

        IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode> episodes =
            await harness.LifecycleStore.ListOpenEpisodesAsync(scope);

        episodes.Should().ContainSingle();

        ConditionalApprovalHistoryRead approval =
            await harness.Reader.Object.ReadLatestAsync(scope, riskExceptionId, basis.FindingId);

        approval.Status.Should().Be(ConditionalApprovalHistoryStatus.Recorded);
        approval.Basis!.Revision.Should().Be(1);
        approval.Basis.AcceptedEvidenceSha256.Should().Be(originalSha);
        approval.Basis.FindingId.Should().Be(basis.FindingId);
    }

    [Fact]
    public void Resource_removed_without_trusted_lifecycle_marker_is_not_a_confirmed_replacement()
    {
        Guid cloudResourceId = Guid.NewGuid();

        IReadOnlyList<string> confirmed =
            ConditionalRiskAcceptanceInventoryTrustedLifecycleEvidence.CollectConfirmedDeleteRecreateResourceIds(
            [
                new AzureInventoryChangeRecord
                {
                    CloudResourceId = cloudResourceId,
                    AzureResourceId = ArmPath,
                    ChangeType = AzureInventoryChangeType.ResourceRemoved,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                    EvidenceReference = "azure-inventory-snapshot",
                },
            ]);

        confirmed.Should().BeEmpty();
    }

    private static AzureInventoryChangeRecord OrdinaryPropertyChange(
        Guid cloudResourceId,
        string property,
        string? oldValue,
        string? newValue) =>
        new()
        {
            CloudResourceId = cloudResourceId,
            AzureResourceId = ArmPath,
            ChangeType = AzureInventoryChangeType.NetworkExposureChanged,
            Property = property,
            OldValue = oldValue,
            NewValue = newValue,
            ProvenanceKind = ProvenanceKind.DerivedFact,
            EvidenceReference = "azure-inventory-snapshot",
        };

    private static AzureInventoryChangeRecord ConfirmedDeleteRecreateChange(Guid cloudResourceId) =>
        new()
        {
            CloudResourceId = cloudResourceId,
            AzureResourceId = ArmPath,
            ChangeType = AzureInventoryChangeType.ResourceModified,
            Property = AzureInventoryTrustedLifecyclePropertyKeys.ConfirmedDeleteRecreate,
            NewValue = "true",
            ProvenanceKind = ProvenanceKind.ObservedFact,
            EvidenceReference = "lifecycle-evidence://pinned/delete-recreate-1",
        };

    private static BoundaryHarness CreateHarness(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        RiskExceptionConditionalApprovalBasis basis)
    {
        RiskExceptionRecord record = new()
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            RiskExceptionId = riskExceptionId,
            FindingId = basis.FindingId,
            OwnerUserId = "owner",
            Status = RiskExceptionStatus.Active,
            ExpiresAtUtc = basis.ExpiresUtc,
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
        };

        Mock<IRiskExceptionRepository> repository = new(MockBehavior.Strict);
        repository
            .Setup(row => row.ListActiveForTenantAsync(scope.TenantId, scope.ProjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([record]);

        Mock<IRiskExceptionConditionalApprovalReader> reader = new(MockBehavior.Strict);
        reader
            .Setup(row => row.ReadLatestAsync(scope, riskExceptionId, basis.FindingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConditionalApprovalHistoryRead(ConditionalApprovalHistoryStatus.Recorded, basis));

        Mock<IConditionalRiskAcceptanceCurrentPolicyRevisionResolver> policyResolver = new(MockBehavior.Strict);
        policyResolver
            .Setup(r => r.ResolveAsync(It.IsAny<ScopeContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(basis.PolicyRevision);

        InMemoryConditionalRiskAcceptanceRevalidationIndexStore indexStore = new();
        ConditionalRiskAcceptanceRevalidationIndexSynchronizer synchronizer =
            new(repository.Object, reader.Object, indexStore);

        ConditionalRiskAcceptanceRevalidationCoordinator coordinator = new(
            indexStore,
            new PassThroughConditionalRiskAcceptanceRevalidationChangeExpander());

        ConditionalRiskAcceptanceRevalidationInventoryContext inventoryContext = new();
        InMemoryConditionalRiskAcceptanceLifecycleStore lifecycleStore = new();

        ConditionalRiskAcceptanceRevalidationPostSelectionEvaluator postSelection =
            new(new ConditionalRiskAcceptancePostSelectionLifecycleService(
                indexStore,
                reader.Object,
                new ConditionalRiskAcceptanceObservedEvidenceProducer(),
                inventoryContext,
                lifecycleStore,
                TimeProvider.System));

        OperationalDependencyGraphQuery graphQuery = new(
            Mock.Of<IRunRepository>(),
            Mock.Of<IGraphSnapshotRepository>(),
            Mock.Of<IAzureInventorySnapshotRepository>());

        ConditionalRiskAcceptanceRevalidationListener listener = new(
            coordinator,
            synchronizer,
            postSelection,
            new ConditionalRiskAcceptanceRevalidationPolicyPinState(),
            inventoryContext,
            graphQuery,
            policyResolver.Object,
            TimeProvider.System,
            NullLogger<ConditionalRiskAcceptanceRevalidationListener>.Instance);

        return new BoundaryHarness(listener, reader, lifecycleStore);
    }

    private static RiskExceptionConditionalApprovalBasis CreateBasis(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        Guid cloudResourceId) =>
        new(
            SchemaVersion: 1,
            Revision: 1,
            PreviousRevision: null,
            riskExceptionId,
            scope.TenantId,
            scope.WorkspaceId,
            scope.ProjectId,
            FindingId: "finding-a",
            OwnerUserId: "owner",
            ApproverUserId: "approver",
            ApprovalReceiptId: Guid.NewGuid(),
            ApprovedUtc: DateTimeOffset.UtcNow.AddDays(-1),
            ExpiresUtc: DateTimeOffset.UtcNow.AddDays(30),
            PolicyRevision: "p1",
            PolicyLimitReference: "rule:waiver-maximum",
            BusinessJustification: "justification",
            OriginalSeverity: FindingSeverity.Warning,
            OriginalExposure: "edge-a",
            AssetCriticality: "high",
            AcceptedEvidenceReference: "evidence://1",
            AcceptedEvidenceSha256: new string('b', 64),
            CompensatingControlId: string.Empty,
            ResourceId: cloudResourceId);

    private static ScopeContext ToScopeContext(ProjectScopeKey scope) =>
        new()
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
        };

    private sealed record BoundaryHarness(
        ConditionalRiskAcceptanceRevalidationListener Listener,
        Mock<IRiskExceptionConditionalApprovalReader> Reader,
        InMemoryConditionalRiskAcceptanceLifecycleStore LifecycleStore);
}