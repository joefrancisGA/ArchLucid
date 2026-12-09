using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Governance.ConditionalRiskAcceptance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Governance;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceLifecyclePersistenceTests
{
    [Fact]
    public async Task Post_selection_persists_lifecycle_snapshot_and_notice_episode()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid riskExceptionId = Guid.NewGuid();
        RiskExceptionConditionalApprovalBasis basis = CreateBasis(scope, riskExceptionId);

        InMemoryConditionalRiskAcceptanceRevalidationIndexStore indexStore = new();
        await indexStore.ReplaceProjectScopeAsync(
            scope,
            [new(riskExceptionId, "finding-a", "control-a", basis.ResourceId, ["edge-a"], basis.ExpiresUtc, "p1")]);

        Mock<IRiskExceptionConditionalApprovalReader> reader = new(MockBehavior.Strict);
        reader.Setup(r => r.ReadLatestAsync(scope, riskExceptionId, "finding-a", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConditionalApprovalHistoryRead(ConditionalApprovalHistoryStatus.Recorded, basis));

        InMemoryConditionalRiskAcceptanceLifecycleStore lifecycleStore = new();
        ConditionalRiskAcceptancePostSelectionLifecycleService lifecycle = new(
            indexStore,
            reader.Object,
            new ConditionalRiskAcceptanceObservedEvidenceProducer(),
            new ConditionalRiskAcceptanceRevalidationInventoryContext(),
            lifecycleStore,
            TimeProvider.System);

        await lifecycle.EvaluatePersistAndPreviewAsync(scope, [riskExceptionId], NullLogger.Instance, default);

        ConditionalRiskAcceptanceLifecycleSnapshot? snapshot =
            await lifecycleStore.ReadSnapshotAsync(scope, riskExceptionId);

        snapshot.Should().NotBeNull();
        snapshot!.Outcome.Should().Be(ConditionalRiskAcceptanceLifecycleWireOutcome.EvidenceInsufficient);

        IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode> episodes =
            await lifecycleStore.ListOpenEpisodesAsync(scope);

        episodes.Should().ContainSingle();
        episodes[0].NoticeObligation.Should().Be(ConditionalRiskAcceptanceNoticeObligationState.IntentRecorded);
    }

    private static RiskExceptionConditionalApprovalBasis CreateBasis(ProjectScopeKey scope, Guid riskExceptionId) =>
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
            AcceptedEvidenceSha256: "sha",
            CompensatingControlId: "control-a",
            ResourceId: Guid.NewGuid());
}