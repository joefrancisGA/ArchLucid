using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Governance;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class RiskExceptionConditionalApprovalRecordedPublisherIntegrationTests
{
    [Fact]
    public async Task PublishRecorded_projects_binding_into_index_store()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid riskExceptionId = Guid.NewGuid();
        Guid resourceId = Guid.NewGuid();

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
            PolicyLimitReference: "rule:waiver-maximum",
            BusinessJustification: "justification",
            OriginalSeverity: FindingSeverity.Warning,
            OriginalExposure: "edge-a",
            AssetCriticality: "high",
            AcceptedEvidenceReference: "evidence://1",
            AcceptedEvidenceSha256: new string('a', 64),
            CompensatingControlId: "control-a",
            ResourceId: resourceId);

        Mock<IRiskExceptionConditionalApprovalReader> reader = new(MockBehavior.Strict);
        reader.Setup(r => r.ReadLatestAsync(scope, riskExceptionId, "finding-a", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConditionalApprovalHistoryRead(ConditionalApprovalHistoryStatus.Recorded, basis));

        InMemoryConditionalRiskAcceptanceRevalidationIndexStore store = new();
        ConditionalRiskAcceptanceRevalidationIndexMaintainer maintainer = new(reader.Object, store);
        ConditionalRiskAcceptanceRevalidationApprovalRecordedListener listener = new(maintainer);
        RiskExceptionConditionalApprovalRecordedPublisher publisher = new(listener);

        await publisher.PublishRecordedAsync(scope, riskExceptionId, "finding-a");

        IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow> rows = await store.ListBindingsAsync(scope);
        rows.Should().ContainSingle();
        rows[0].RiskExceptionId.Should().Be(riskExceptionId);
        rows[0].FindingId.Should().Be("finding-a");
        rows[0].ControlId.Should().Be("control-a");
    }
}