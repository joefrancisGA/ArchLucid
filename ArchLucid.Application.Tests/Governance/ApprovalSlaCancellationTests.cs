using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Audit;
using ArchLucid.Persistence.Data.Repositories;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ApprovalSlaCancellationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Stops_before_webhook_or_next_request_when_canceled_during_audit(bool auditObservesCancellation)
    {
        using CancellationTokenSource caller = new();
        Mock<IGovernanceApprovalRequestRepository> approvals = CreateApprovals(caller.Token);
        Mock<IAuditService> audit = new(MockBehavior.Strict);
        Mock<IHttpClientFactory> http = new(MockBehavior.Strict);
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), caller.Token)).Returns(() =>
        {
            caller.Cancel();
            return auditObservesCancellation ? Task.FromCanceled(caller.Token) : Task.CompletedTask;
        });

        OperationCanceledException error = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateMonitor(approvals, audit, http, useWebhook: true).CheckAndEscalateAsync(caller.Token));

        Assert.Equal(caller.Token, error.CancellationToken);
        audit.Verify(a => a.LogAsync(It.IsAny<AuditEvent>(), caller.Token), Times.Once);
        approvals.Verify(a => a.PatchSlaBreachNotifiedAsync(It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()),
            Times.Never);
        http.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Ordinary_failure_still_allows_next_request_to_be_processed()
    {
        Mock<IGovernanceApprovalRequestRepository> approvals = CreateApprovals(CancellationToken.None);
        Mock<IAuditService> audit = new(MockBehavior.Strict);
        Mock<IHttpClientFactory> http = new(MockBehavior.Strict);
        audit.SetupSequence(a => a.LogAsync(It.IsAny<AuditEvent>(), CancellationToken.None))
            .ThrowsAsync(new InvalidOperationException("Audit unavailable"))
            .Returns(Task.CompletedTask);
        approvals.Setup(a => a.PatchSlaBreachNotifiedAsync("approval-2", It.IsAny<DateTime>(), CancellationToken.None))
            .Returns(Task.CompletedTask);

        await CreateMonitor(approvals, audit, http, useWebhook: false).CheckAndEscalateAsync(CancellationToken.None);

        audit.Verify(a => a.LogAsync(It.IsAny<AuditEvent>(), CancellationToken.None), Times.Exactly(2));
        approvals.Verify(a => a.PatchSlaBreachNotifiedAsync("approval-2", It.IsAny<DateTime>(), CancellationToken.None), Times.Once);
        http.VerifyNoOtherCalls();
    }

    private static Mock<IGovernanceApprovalRequestRepository> CreateApprovals(CancellationToken token)
    {
        Mock<IGovernanceApprovalRequestRepository> result = new(MockBehavior.Strict);
        result.Setup(r => r.GetPendingSlaBreachedAsync(It.IsAny<DateTime>(), token))
            .ReturnsAsync(Enumerable.Range(1, 2).Select(i => new GovernanceApprovalRequest
            {
                ApprovalRequestId = $"approval-{i}",
                RunId = $"run-{i}",
                SlaDeadlineUtc = DateTime.UtcNow.AddHours(-1),
            }).ToArray());
        return result;
    }

    private static ApprovalSlaMonitor CreateMonitor(
        Mock<IGovernanceApprovalRequestRepository> approvals, Mock<IAuditService> audit,
        Mock<IHttpClientFactory> http, bool useWebhook) =>
        new(approvals.Object, audit.Object, Options.Create(new PreCommitGovernanceGateOptions
        {
            ApprovalSlaHours = 24,
            ApprovalSlaEscalationWebhookUrl = useWebhook ? "https://approval.example.test/webhook" : null,
        }), http.Object, NullLogger<ApprovalSlaMonitor>.Instance);
}
