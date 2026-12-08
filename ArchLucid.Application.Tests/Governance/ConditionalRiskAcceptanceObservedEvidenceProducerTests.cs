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
    public async Task Uses_live_finding_severity_when_inspect_is_available()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        RiskExceptionConditionalApprovalBasis basis = CreateBasis(Guid.NewGuid().ToString("D"));

        Mock<IFindingInspectReadRepository> inspect = new(MockBehavior.Strict);
        inspect.Setup(r => r.GetInspectAsync(
                It.Is<ScopeContext>(s => s.ProjectId == scope.ProjectId),
                "finding-a",
                It.IsAny<CancellationToken>(),
                FindingInspectReadOptions.MetadataOnly))
            .ReturnsAsync(new FindingInspectResponse { Severity = FindingSeverity.Critical });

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
        Guid snapshotId = Guid.NewGuid();

        RiskExceptionConditionalApprovalBasis basis = CreateBasis(controlId.ToString("D"));

        OperationalDependencyGraph graph = new(
            new OperationalDependencyScope(scope.TenantId, scope.WorkspaceId, scope.ProjectId),
            new OperationalDependencySnapshot(OperationalDependencySource.AzureInventory, snapshotId, "v1", null),
            [],
            []);

        Mock<IAuditControlEvaluationRepository> audits = new(MockBehavior.Strict);
        audits.Setup(r => r.TryGetLatestByControlInScopeAsync(scope, controlId, snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AuditControlEvaluationRecord { Outcome = AuditEvaluationOutcome.TechnicallyNotSupported });

        ConditionalRiskAcceptanceObservedEvidenceProducer sut = new(audits.Object);

        ConditionalRiskAcceptanceObservedEvidenceDto? evidence =
            await sut.TryAssembleAsync(scope, graph, basis);

        evidence.Should().NotBeNull();
        evidence!.ControlObservations.Should().ContainSingle().Which.Should().BeFalse();
    }

    private static RiskExceptionConditionalApprovalBasis CreateBasis(string compensatingControlId) =>
        new(
            SchemaVersion: 1,
            Revision: 1,
            PreviousRevision: null,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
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