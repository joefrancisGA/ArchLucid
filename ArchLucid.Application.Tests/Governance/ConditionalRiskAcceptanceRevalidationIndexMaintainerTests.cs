using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceRevalidationIndexMaintainerTests
{
    [Fact]
    public async Task Refresh_applies_recorded_basis_to_index()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid riskExceptionId = Guid.NewGuid();
        RiskExceptionConditionalApprovalBasis basis = new(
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
            PolicyLimitReference: "limit",
            BusinessJustification: "justification",
            OriginalSeverity: FindingSeverity.Warning,
            OriginalExposure: "edge-a",
            AssetCriticality: "high",
            AcceptedEvidenceReference: "evidence://1",
            AcceptedEvidenceSha256: "sha",
            CompensatingControlId: "control-a",
            ResourceId: Guid.NewGuid());

        Mock<IRiskExceptionConditionalApprovalReader> reader = new(MockBehavior.Strict);
        reader.Setup(r => r.ReadLatestAsync(scope, riskExceptionId, "finding-a", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConditionalApprovalHistoryRead(ConditionalApprovalHistoryStatus.Recorded, basis));

        InMemoryConditionalRiskAcceptanceRevalidationIndexStore store = new();
        ConditionalRiskAcceptanceRevalidationIndexMaintainer sut = new(reader.Object, store);

        await sut.RefreshRecordedBasisAsync(scope, riskExceptionId, "finding-a");

        IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow> rows = await store.ListBindingsAsync(scope);
        rows.Should().ContainSingle().Which.RiskExceptionId.Should().Be(riskExceptionId);
    }

    [Fact]
    public async Task Remove_drops_binding_row()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid riskExceptionId = Guid.NewGuid();
        InMemoryConditionalRiskAcceptanceRevalidationIndexStore store = new();

        await store.ReplaceProjectScopeAsync(
            scope,
            [new(riskExceptionId, "finding-a", "control-a", Guid.NewGuid(), [], DateTimeOffset.UtcNow.AddDays(1), "p1")]);

        ConditionalRiskAcceptanceRevalidationIndexMaintainer sut = new(
            Mock.Of<IRiskExceptionConditionalApprovalReader>(),
            store);

        await sut.RemoveRiskExceptionAsync(scope, riskExceptionId);

        (await store.ListBindingsAsync(scope)).Should().BeEmpty();
    }
}