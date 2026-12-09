using System.Text.Json;

using ArchLucid.Application.Governance;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Interfaces;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceObservedEvidenceProducerTests
{
    [Fact]
    public async Task Prefers_typed_payload_riskScore_over_live_severity_mapping()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        RiskExceptionConditionalApprovalBasis basis = CreateBasis(scope, compensatingControlId: string.Empty);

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

        ConditionalRiskAcceptanceObservedEvidenceProducer sut = new(
            auditControlEvaluationRepository: null,
            findingInspectReadRepository: inspect.Object);

        ConditionalRiskAcceptanceObservedEvidenceDto? evidence =
            await sut.TryAssembleAsync(scope, inventoryGraph: null, basis);

        evidence.Should().NotBeNull();
        evidence!.Risk.Should().Be(16);
    }

    [Fact]
    public async Task Uses_live_finding_severity_when_inspect_is_available()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        RiskExceptionConditionalApprovalBasis basis = CreateBasis(scope, Guid.NewGuid().ToString("D"));

        Mock<IFindingInspectReadRepository> inspect = new(MockBehavior.Strict);
        inspect.Setup(r => r.GetInspectAsync(
                It.Is<ScopeContext>(s => s.ProjectId == scope.ProjectId),
                "finding-a",
                It.IsAny<CancellationToken>(),
                FindingInspectReadOptions.MetadataOnly))
            .ReturnsAsync(new FindingInspectResponse { Severity = FindingSeverity.Critical, SeverityStored = true });

        ConditionalRiskAcceptanceObservedEvidenceProducer sut = new(
            auditControlEvaluationRepository: null,
            findingInspectReadRepository: inspect.Object);

        ConditionalRiskAcceptanceObservedEvidenceDto? evidence =
            await sut.TryAssembleAsync(scope, inventoryGraph: null, basis);

        evidence.Should().NotBeNull();
        evidence!.Risk.Should().Be(30);
    }

    [Fact]
    public async Task Loads_control_observation_when_control_id_is_guid_and_evaluation_exists()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid controlId = Guid.NewGuid();
        Guid assessmentId = Guid.NewGuid();
        Guid frameworkId = Guid.NewGuid();
        Guid auditEvidenceSnapshotId = Guid.NewGuid();

        RiskExceptionConditionalApprovalBasis basis = CreateBasis(scope, controlId.ToString("D"));

        OperationalDependencyGraph graph = CreateInventoryGraph(scope, Guid.NewGuid());

        Mock<IAuditControlEvaluationRepository> audits = new(MockBehavior.Strict);
        audits.Setup(r => r.TryGetLatestByControlInScopeAsync(
                scope,
                controlId,
                auditEvidenceSnapshotId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AuditControlEvaluationRecord { Outcome = AuditEvaluationOutcome.TechnicallyNotSupported });

        Mock<IAuditAssessmentRepository> assessments = new(MockBehavior.Strict);
        Mock<IAuditEvidenceSnapshotRepository> snapshots = new(MockBehavior.Strict);
        WireActiveAssessment(
            assessments,
            snapshots,
            scope,
            assessmentId,
            frameworkId,
            auditEvidenceSnapshotId);

        ConditionalRiskAcceptanceObservedEvidenceProducer sut = new(
            audits.Object,
            auditAssessmentRepository: assessments.Object,
            auditEvidenceSnapshotRepository: snapshots.Object);

        ConditionalRiskAcceptanceObservedEvidenceDto? evidence =
            await sut.TryAssembleAsync(scope, graph, basis);

        evidence.Should().NotBeNull();
        evidence!.ControlObservations.Should().ContainSingle().Which.Should().BeFalse();
    }

    [Fact]
    public async Task Loads_control_observation_when_compensating_id_is_catalog_control_number()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid controlId = Guid.NewGuid();
        Guid assessmentId = Guid.NewGuid();
        Guid frameworkId = Guid.NewGuid();
        Guid auditEvidenceSnapshotId = Guid.NewGuid();

        RiskExceptionConditionalApprovalBasis basis = CreateBasis(scope, "control-a");

        OperationalDependencyGraph graph = CreateInventoryGraph(scope, Guid.NewGuid());

        Mock<IAuditFrameworkRepository> frameworks = new(MockBehavior.Strict);
        frameworks.Setup(r => r.ListControlsAsync(scope.TenantId, frameworkId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new AuditControlRecord
                {
                    ControlId = controlId,
                    FrameworkId = frameworkId,
                    TenantId = scope.TenantId,
                    ControlNumber = "control-a",
                    Title = "title",
                },
            ]);

        Mock<IAuditControlEvaluationRepository> audits = new(MockBehavior.Strict);
        audits.Setup(r => r.TryGetLatestByControlInScopeAsync(
                scope,
                controlId,
                auditEvidenceSnapshotId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AuditControlEvaluationRecord { Outcome = AuditEvaluationOutcome.TechnicallySupported });

        Mock<IAuditAssessmentRepository> assessments = new(MockBehavior.Strict);
        Mock<IAuditEvidenceSnapshotRepository> snapshots = new(MockBehavior.Strict);
        WireActiveAssessment(
            assessments,
            snapshots,
            scope,
            assessmentId,
            frameworkId,
            auditEvidenceSnapshotId);

        ConditionalRiskAcceptanceObservedEvidenceProducer sut = new(
            audits.Object,
            auditAssessmentRepository: assessments.Object,
            auditEvidenceSnapshotRepository: snapshots.Object,
            auditFrameworkRepository: frameworks.Object);

        ConditionalRiskAcceptanceObservedEvidenceDto? evidence =
            await sut.TryAssembleAsync(scope, graph, basis);

        evidence.Should().NotBeNull();
        evidence!.ControlObservations.Should().ContainSingle().Which.Should().BeTrue();
    }

    private static OperationalDependencyGraph CreateInventoryGraph(ProjectScopeKey scope, Guid snapshotId) =>
        new(
            new OperationalDependencyScope(scope.TenantId, scope.WorkspaceId, scope.ProjectId),
            new OperationalDependencySnapshot(OperationalDependencySource.AzureInventory, snapshotId, "v1", null),
            [],
            []);

    private static void WireActiveAssessment(
        Mock<IAuditAssessmentRepository> assessments,
        Mock<IAuditEvidenceSnapshotRepository> snapshots,
        ProjectScopeKey scope,
        Guid assessmentId,
        Guid frameworkId,
        Guid auditEvidenceSnapshotId)
    {
        assessments.Setup(r => r.ListActiveByScopeAsync(scope, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new AuditAssessmentRecord
                {
                    AssessmentId = assessmentId,
                    TenantId = scope.TenantId,
                    WorkspaceId = scope.WorkspaceId,
                    ProjectId = scope.ProjectId,
                    FrameworkId = frameworkId,
                    CreatedUtc = DateTime.UtcNow,
                    Status = AuditAssessmentStatus.Collecting,
                },
            ]);

        snapshots.Setup(r => r.ListByAssessmentInScopeAsync(scope, assessmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new AuditEvidenceSnapshotHeaderRecord
                {
                    AuditEvidenceSnapshotId = auditEvidenceSnapshotId,
                    AssessmentId = assessmentId,
                    TenantId = scope.TenantId,
                    CreatedUtc = DateTime.UtcNow,
                },
            ]);
    }

    private static RiskExceptionConditionalApprovalBasis CreateBasis(ProjectScopeKey scope, string compensatingControlId) =>
        new(
            SchemaVersion: 1,
            Revision: 1,
            PreviousRevision: null,
            Guid.NewGuid(),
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
            CompensatingControlId: compensatingControlId,
            ResourceId: Guid.NewGuid());
}