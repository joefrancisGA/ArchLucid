using System.Text.Json;

using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Governance;
using ArchLucid.Persistence.Interfaces;

using FluentAssertions;

using Microsoft.Extensions.Logging;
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

        ConditionalRiskAcceptanceRevalidationPostSelectionEvaluator sut = BuildSut(
            store,
            reader.Object,
            new ConditionalRiskAcceptanceObservedEvidenceProducer(),
            new ConditionalRiskAcceptanceRevalidationInventoryContext());

        await sut.EvaluateAndLogPreviewAsync(
            scope,
            [riskExceptionId],
            NullLogger.Instance);

        reader.VerifyAll();
    }

    [Fact]
    public async Task Payload_riskScore_above_material_threshold_opens_review_in_preview_handoff_log()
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
            OriginalExposure: "edge-a",
            AssetCriticality: "high",
            AcceptedEvidenceReference: "evidence://1",
            AcceptedEvidenceSha256: "sha",
            CompensatingControlId: string.Empty,
            ResourceId: Guid.NewGuid());

        InMemoryConditionalRiskAcceptanceRevalidationIndexStore store = new();
        await store.ReplaceProjectScopeAsync(
            scope,
            [new(riskExceptionId, "finding-a", string.Empty, basis.ResourceId, ["edge-a"], basis.ExpiresUtc, "p1")]);

        Mock<IRiskExceptionConditionalApprovalReader> reader = new(MockBehavior.Strict);
        reader.Setup(r => r.ReadLatestAsync(scope, riskExceptionId, "finding-a", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConditionalApprovalHistoryRead(ConditionalApprovalHistoryStatus.Recorded, basis));

        JsonElement payload = JsonDocument.Parse("""{"riskScore":16}""").RootElement;
        Mock<IFindingInspectReadRepository> inspect = new(MockBehavior.Strict);
        inspect.Setup(r => r.GetInspectAsync(
                It.Is<ScopeContext>(s => s.ProjectId == scope.ProjectId),
                "finding-a",
                It.IsAny<CancellationToken>(),
                FindingInspectReadOptions.MetadataOnly))
            .ReturnsAsync(new FindingInspectResponse
            {
                Severity = FindingSeverity.Info,
                SeverityStored = true,
                TypedPayload = payload,
            });

        ConditionalRiskAcceptanceObservedEvidenceProducer producer = new(
            findingInspectReadRepository: inspect.Object);
        ConditionalRiskAcceptanceRevalidationPostSelectionEvaluator sut = BuildSut(
            store,
            reader.Object,
            producer,
            new ConditionalRiskAcceptanceRevalidationInventoryContext());

        List<string> logLines = [];
        CapturingLogger logger = new(logLines);

        await sut.EvaluateAndLogPreviewAsync(scope, [riskExceptionId], logger);

        logLines.Should().ContainSingle(line => line.Contains("openReviews=1", StringComparison.Ordinal));
        logLines.Should().ContainSingle(line => line.Contains("noticeIntents=1", StringComparison.Ordinal));
        reader.VerifyAll();
        inspect.VerifyAll();
    }

    private static ConditionalRiskAcceptanceRevalidationPostSelectionEvaluator BuildSut(
        IConditionalRiskAcceptanceRevalidationIndexStore indexStore,
        IRiskExceptionConditionalApprovalReader approvalReader,
        IConditionalRiskAcceptanceObservedEvidenceProducer observedEvidenceProducer,
        ConditionalRiskAcceptanceRevalidationInventoryContext inventoryContext) =>
        new(new ConditionalRiskAcceptancePostSelectionLifecycleService(
            indexStore,
            approvalReader,
            observedEvidenceProducer,
            inventoryContext,
            new InMemoryConditionalRiskAcceptanceLifecycleStore(),
            TimeProvider.System));

    private sealed class CapturingLogger(List<string> lines) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull =>
            null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            lines.Add(formatter(state, exception));
        }
    }
}