using ArchLucid.Application.Governance.RiskExceptions;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Persistence.ApplicationPorts.Data.Repositories;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class RiskExceptionConditionalApprovalRecordingServiceTests
{
    [Fact]
    public async Task RecordAsync_appends_basis_and_publishes_handoff()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid riskExceptionId = Guid.NewGuid();

        RiskExceptionRecord record = new()
        {
            RiskExceptionId = riskExceptionId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            FindingId = "finding-a",
            OwnerUserId = "owner",
            Status = RiskExceptionStatus.Active,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(7),
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
        };

        RecordRiskExceptionConditionalApprovalRequest request = CreateRequest("approver");

        Mock<IRiskExceptionRepository> repository = new(MockBehavior.Strict);
        repository.Setup(r => r.GetByIdAsync(scope.TenantId, riskExceptionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(record);

        Mock<IRiskExceptionConditionalApprovalReader> reader = new(MockBehavior.Strict);
        reader.SetupSequence(r => r.ReadLatestAsync(scope, riskExceptionId, "finding-a", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConditionalApprovalHistoryRead(ConditionalApprovalHistoryStatus.LegacyWithoutConditionalBasis))
            .ReturnsAsync(new ConditionalApprovalHistoryRead(
                ConditionalApprovalHistoryStatus.Recorded,
                CreateBasis(scope, riskExceptionId, request, revision: 1)));

        Mock<IRiskExceptionConditionalApprovalWriter> writer = new(MockBehavior.Strict);
        writer.Setup(w => w.AppendBasisAsync(It.IsAny<RiskExceptionConditionalApprovalBasis>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IRiskExceptionConditionalApprovalRecordedListener> listener = new(MockBehavior.Strict);
        listener.Setup(l => l.NotifyRecordedAsync(scope, riskExceptionId, "finding-a", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        RiskExceptionConditionalApprovalRecordedPublisher publisher = new(listener.Object);

        RiskExceptionConditionalApprovalRecordingService sut = new(
            repository.Object,
            reader.Object,
            writer.Object,
            publisher,
            Mock.Of<ArchLucid.Core.Audit.IAuditService>(),
            NullLogger<RiskExceptionConditionalApprovalRecordingService>.Instance);

        RiskExceptionConditionalApprovalHistoryView view =
            await sut.RecordAsync(scope, riskExceptionId, request, "approver");

        view.Status.Should().Be(RiskExceptionConditionalApprovalHistoryStatus.Recorded);
        writer.VerifyAll();
        listener.VerifyAll();
    }

    [Fact]
    public async Task RecordAsync_retries_transient_audit_failure_before_success()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid riskExceptionId = Guid.NewGuid();

        RiskExceptionRecord record = new()
        {
            RiskExceptionId = riskExceptionId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            FindingId = "finding-a",
            OwnerUserId = "owner",
            Status = RiskExceptionStatus.Active,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(7),
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
        };

        RecordRiskExceptionConditionalApprovalRequest request = CreateRequest("approver");

        Mock<IRiskExceptionRepository> repository = new(MockBehavior.Strict);
        repository.Setup(r => r.GetByIdAsync(scope.TenantId, riskExceptionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(record);

        Mock<IRiskExceptionConditionalApprovalReader> reader = new(MockBehavior.Strict);
        reader.SetupSequence(r => r.ReadLatestAsync(scope, riskExceptionId, "finding-a", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConditionalApprovalHistoryRead(ConditionalApprovalHistoryStatus.LegacyWithoutConditionalBasis))
            .ReturnsAsync(new ConditionalApprovalHistoryRead(
                ConditionalApprovalHistoryStatus.Recorded,
                CreateBasis(scope, riskExceptionId, request, revision: 1)));

        Mock<IRiskExceptionConditionalApprovalWriter> writer = new(MockBehavior.Strict);
        writer.Setup(w => w.AppendBasisAsync(It.IsAny<RiskExceptionConditionalApprovalBasis>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IRiskExceptionConditionalApprovalRecordedListener> listener = new(MockBehavior.Strict);
        listener.Setup(l => l.NotifyRecordedAsync(scope, riskExceptionId, "finding-a", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        RiskExceptionConditionalApprovalRecordedPublisher publisher = new(listener.Object);

        Mock<IAuditService> audit = new(MockBehavior.Strict);
        audit.SetupSequence(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("transient audit store"))
            .Returns(Task.CompletedTask);

        RiskExceptionConditionalApprovalRecordingService sut = new(
            repository.Object,
            reader.Object,
            writer.Object,
            publisher,
            audit.Object,
            NullLogger<RiskExceptionConditionalApprovalRecordingService>.Instance);

        await sut.RecordAsync(scope, riskExceptionId, request, "approver");

        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.RiskExceptionConditionalApprovalRecorded),
                It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    private static RecordRiskExceptionConditionalApprovalRequest CreateRequest(string approver) =>
        new()
        {
            OwnerUserId = "owner",
            ApproverUserId = approver,
            ApprovalReceiptId = Guid.NewGuid(),
            ApprovedUtc = DateTimeOffset.UtcNow.AddDays(-1),
            ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30),
            PolicyRevision = "p1",
            PolicyLimitReference = "rule:waiver-maximum",
            BusinessJustification = "justification",
            OriginalSeverity = FindingSeverity.Warning,
            OriginalExposure = "edge-a",
            AssetCriticality = "high",
            AcceptedEvidenceReference = "evidence://1",
            AcceptedEvidenceSha256 = new string('a', 64),
            CompensatingControlId = "control-a",
            ResourceId = Guid.NewGuid(),
        };

    private static RiskExceptionConditionalApprovalBasis CreateBasis(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        RecordRiskExceptionConditionalApprovalRequest request,
        int revision) =>
        new(
            1,
            revision,
            revision == 1 ? null : revision - 1,
            riskExceptionId,
            scope.TenantId,
            scope.WorkspaceId,
            scope.ProjectId,
            "finding-a",
            request.OwnerUserId,
            request.ApproverUserId,
            request.ApprovalReceiptId,
            request.ApprovedUtc,
            request.ExpiresUtc,
            request.PolicyRevision,
            request.PolicyLimitReference,
            request.BusinessJustification,
            request.OriginalSeverity,
            request.OriginalExposure,
            request.AssetCriticality,
            request.AcceptedEvidenceReference,
            request.AcceptedEvidenceSha256,
            request.CompensatingControlId,
            request.ResourceId);
}