using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceRevalidationPostSelectionEvaluatorTests
{
    [Fact]
    public async Task Recorded_basis_with_rule_policy_limit_runs_validity_with_evidence_insufficient_when_controls_required()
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
            PolicyLimitReference: "rule:waiver-maximum",
            BusinessJustification: "justification",
            OriginalSeverity: FindingSeverity.Warning,
            OriginalExposure: "edge-a, edge-b",
            AssetCriticality: "high",
            AcceptedEvidenceReference: "evidence://1",
            AcceptedEvidenceSha256: "sha",
            CompensatingControlId: "control-a",
            ResourceId: Guid.NewGuid());

        InMemoryConditionalRiskAcceptanceRevalidationIndexStore store = new();
        await store.ReplaceProjectScopeAsync(
            scope,
            [new(riskExceptionId, "finding-a", "control-a", basis.ResourceId, ["edge-a"], basis.ExpiresUtc, "p1")]);

        Mock<IRiskExceptionConditionalApprovalReader> reader = new(MockBehavior.Strict);
        reader.Setup(r => r.ReadLatestAsync(scope, riskExceptionId, "finding-a", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConditionalApprovalHistoryRead(ConditionalApprovalHistoryStatus.Recorded, basis));

        ConditionalRiskAcceptanceRevalidationPostSelectionEvaluator sut = new(
            store,
            reader.Object,
            new ConditionalRiskAcceptanceObservedEvidenceProducer(),
            new ConditionalRiskAcceptanceRevalidationInventoryContext(),
            TimeProvider.System);

        await sut.EvaluateAndLogPreviewAsync(
            scope,
            [riskExceptionId],
            NullLogger.Instance);

        reader.VerifyAll();
    }
}