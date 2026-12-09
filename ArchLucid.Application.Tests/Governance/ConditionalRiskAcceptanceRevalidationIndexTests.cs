using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceRevalidationIndexTests
{
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public void Binding_mapper_parses_surface_tokens_from_original_exposure()
    {
        RiskExceptionConditionalApprovalBasis basis = CreateBasis(["edge-a", "edge-b"]);

        ConditionalRiskAcceptanceRevalidationSelector.Binding? binding =
            ConditionalRiskAcceptanceRevalidationBindingMapper.FromRecordedBasis(
                Scope,
                new ConditionalApprovalHistoryRead(
                    ConditionalApprovalHistoryStatus.Recorded,
                    basis with { OriginalExposure = "edge-a; edge-b,edge-c" }));

        binding.Should().NotBeNull();
        binding!.SurfaceTokens.Should().Equal("edge-a", "edge-b", "edge-c");
    }

    [Fact]
    public async Task Index_store_narrows_candidates_by_touched_resource_and_equivalent_empty_diff_skips_touch_selection()
    {
        Guid primaryId = Guid.NewGuid();
        Guid resourceA = Guid.NewGuid();
        Guid resourceB = Guid.NewGuid();
        InMemoryConditionalRiskAcceptanceRevalidationIndexStore indexStore = new();

        await indexStore.ReplaceProjectScopeAsync(
            Scope,
            [
                ConditionalRiskAcceptanceRevalidationBindingRows.FromSelectorBinding(
                    new ConditionalRiskAcceptanceRevalidationSelector.Binding(
                        primaryId.ToString("D"), "finding-a", "control-a", resourceA.ToString("D"), ["edge-a"], 10, "p1")),
                ConditionalRiskAcceptanceRevalidationBindingRows.FromSelectorBinding(
                    new ConditionalRiskAcceptanceRevalidationSelector.Binding(
                        Guid.NewGuid().ToString("D"), "finding-b", "control-b", resourceB.ToString("D"), ["edge-b"], 10, "p1")),
            ]);

        ConditionalRiskAcceptanceRevalidationCoordinator coordinator =
            new(indexStore, new PassThroughConditionalRiskAcceptanceRevalidationChangeExpander());

        IReadOnlyList<Guid> touched = await coordinator.SelectRiskExceptionIdsAsync(
            Scope,
            new ConditionalRiskAcceptanceRevalidationSelector.ChangeSet(
                [], [], [resourceA.ToString("D")], [], "p1", AtTick: 0, IncompleteLineage: false));

        touched.Should().ContainSingle().Which.Should().Be(primaryId);

        IReadOnlyList<Guid> equivalent = await coordinator.SelectRiskExceptionIdsAsync(
            Scope,
            new ConditionalRiskAcceptanceRevalidationSelector.ChangeSet(
                [], [], [], [], CurrentPolicyRevision: null, AtTick: 0, IncompleteLineage: false));

        equivalent.Should().BeEmpty();
    }

    [Fact]
    public async Task Projector_upserts_and_removes_recorded_basis()
    {
        InMemoryConditionalRiskAcceptanceRevalidationIndexStore indexStore = new();
        RiskExceptionConditionalApprovalBasis basis = CreateBasis(["edge-z"]);
        Guid id = basis.RiskExceptionId;

        await ConditionalRiskAcceptanceRevalidationIndexProjector.ApplyRecordedBasisAsync(
            indexStore,
            Scope,
            new ConditionalApprovalHistoryRead(ConditionalApprovalHistoryStatus.Recorded, basis));

        ConditionalRiskAcceptanceRevalidationCoordinator coordinator =
            new(indexStore, new PassThroughConditionalRiskAcceptanceRevalidationChangeExpander());

        (await coordinator.SelectRiskExceptionIdsAsync(
                Scope,
                new ConditionalRiskAcceptanceRevalidationSelector.ChangeSet(
                    [], [], [basis.ResourceId.ToString("D")], [], "policy-1", 0, false)))
            .Should()
            .ContainSingle()
            .Which.Should()
            .Be(id);

        await ConditionalRiskAcceptanceRevalidationIndexProjector.ApplyRecordedBasisAsync(
            indexStore,
            Scope,
            new ConditionalApprovalHistoryRead(ConditionalApprovalHistoryStatus.LegacyWithoutConditionalBasis, basis));

        (await coordinator.SelectRiskExceptionIdsAsync(
                Scope,
                new ConditionalRiskAcceptanceRevalidationSelector.ChangeSet(
                    [], [], [basis.ResourceId.ToString("D")], [], "policy-1", 0, false)))
            .Should()
            .BeEmpty();
    }

    private static RiskExceptionConditionalApprovalBasis CreateBasis(string[] surfaces)
    {
        Guid riskExceptionId = Guid.NewGuid();

        return new RiskExceptionConditionalApprovalBasis(
            SchemaVersion: 1,
            Revision: 1,
            PreviousRevision: null,
            RiskExceptionId: riskExceptionId,
            TenantId: Scope.TenantId,
            WorkspaceId: Scope.WorkspaceId,
            ProjectId: Scope.ProjectId,
            FindingId: "finding-a",
            OwnerUserId: "owner",
            ApproverUserId: "approver",
            ApprovalReceiptId: Guid.NewGuid(),
            ApprovedUtc: DateTimeOffset.UtcNow.AddDays(-1),
            ExpiresUtc: DateTimeOffset.UtcNow.AddDays(30),
            PolicyRevision: "policy-1",
            PolicyLimitReference: "limit",
            BusinessJustification: "justification",
            OriginalSeverity: FindingSeverity.Critical,
            OriginalExposure: string.Join(';', surfaces),
            AssetCriticality: "tier-1",
            AcceptedEvidenceReference: "evidence://a",
            AcceptedEvidenceSha256: "sha",
            CompensatingControlId: "control-a",
            ResourceId: Guid.NewGuid());
    }
}