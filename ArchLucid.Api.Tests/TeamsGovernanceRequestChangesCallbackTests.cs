using System.Text.Json;

using ArchLucid.Api.Controllers.Integrations;
using ArchLucid.Application.Common;
using ArchLucid.Application.Governance;
using ArchLucid.Application.Governance.Workflow;
using ArchLucid.Application.Governance.Workflow.Stages;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Integration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Notifications;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.IntegrationOutbox;
using ArchLucid.Persistence.Queries;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Api.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class TeamsGovernanceRequestChangesCallbackTests
{
    [Fact]
    public async Task Signed_request_changes_persists_distinct_status_without_integration_events()
    {
        const string signingSecret = "synthetic-teams-signing-secret";
        const string requestId = "apr-synthetic-teams-changes";
        const string actor = "teams-interactive";
        var ct = CancellationToken.None;

        InMemoryGovernanceApprovalRequestRepository approvals = new();
        await approvals.CreateAsync(new GovernanceApprovalRequest
        {
            ApprovalRequestId = requestId,
            Status = GovernanceApprovalStatus.Submitted,
            RequestedBy = "synthetic-author",
            RequestedByActorKey = "synthetic-author-key",
        }, ct);

        var audit = new Mock<IAuditService>();
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), ct)).Returns(Task.CompletedTask);
        var scope = new Mock<IScopeContextProvider>();
        scope.Setup(s => s.GetCurrentScope()).Returns(new ScopeContext
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        });

        // Capture invocations even if the controller catches an outbound-path exception.
        var publisher = new Mock<IIntegrationEventPublisher>(MockBehavior.Strict);
        var outbox = new Mock<IIntegrationEventOutboxRepository>(MockBehavior.Strict);
        var integrationOptions = new Mock<IOptionsMonitor<IntegrationEventsOptions>>();
        integrationOptions.SetupGet(o => o.CurrentValue).Returns(new IntegrationEventsOptions
        {
            TransactionalOutboxEnabled = false,
        });
        var unit = new Mock<IArchLucidUnitOfWork>();
        var units = new Mock<IArchLucidUnitOfWorkFactory>();
        units.Setup(f => f.CreateAsync(ct)).ReturnsAsync(unit.Object);

        GovernanceWorkflowReviewStage review = new(approvals,
            Mock.Of<IBaselineMutationAuditService>(),
            new GovernanceWorkflowAuditSupport(audit.Object, scope.Object,
                NullLogger<GovernanceWorkflowAuditSupport>.Instance),
            new GovernanceWorkflowIntegrationEventSupport(scope.Object, outbox.Object, publisher.Object,
                integrationOptions.Object, Mock.Of<IAuthorityQueryService>(), Mock.Of<IManifestHashService>(),
                NullLogger<GovernanceWorkflowIntegrationEventSupport>.Instance),
            units.Object, NullLogger<GovernanceWorkflowReviewStage>.Instance);
        GovernanceWorkflowService workflow = new(new GovernanceWorkflowFacade(
            Mock.Of<IGovernanceWorkflowSubmitStage>(), review, Mock.Of<IGovernanceWorkflowPromoteStage>(),
            Mock.Of<IGovernanceWorkflowActivateStage>()));

        var chatOptions = new Mock<IOptionsMonitor<ChatOpsIncomingWebhooksOptions>>();
        chatOptions.SetupGet(o => o.CurrentValue).Returns(new ChatOpsIncomingWebhooksOptions
        {
            TeamsActionSigningSecret = signingSecret,
        });
        var clock = new FixedTimeProvider();
        Assert.True(ChatOpsTeamsGovernanceActionToken.TryCreate(signingSecret,
            ChatOpsTeamsGovernanceActionKinds.RequestChanges, requestId, clock, out string token));
        using var body = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new { token }));
        DefaultHttpContext http = new();
        http.Request.Body = body;
        http.Request.ContentLength = body.Length;
        TeamsInteractivityController controller = new(workflow, audit.Object, chatOptions.Object, clock,
            NullLogger<TeamsInteractivityController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = http },
        };

        Assert.IsType<OkResult>(await controller.HandleInteractivity(ct));
        var stored = Assert.IsType<GovernanceApprovalRequest>(await approvals.GetByIdAsync(requestId, ct));
        Assert.Equal(GovernanceApprovalStatus.ChangesRequested, stored.Status);
        Assert.Equal(actor, stored.ReviewedByActorKey);
        Assert.Equal("Changes requested via Microsoft Teams interactive action.", stored.ReviewComment);
        audit.Verify(a => a.LogAsync(It.Is<AuditEvent>(e =>
            e.EventType == AuditEventTypes.GovernanceApprovalChangesRequested), ct), Times.Exactly(2));
        audit.Verify(a => a.LogAsync(It.Is<AuditEvent>(e =>
            e.EventType == AuditEventTypes.GovernanceApprovalRejected), ct), Times.Never);
        audit.Verify(a => a.LogAsync(It.Is<AuditEvent>(e =>
            e.EventType == AuditEventTypes.GovernanceTeamsInteractivityDispatched), ct), Times.Once);
        publisher.VerifyNoOtherCalls();
        outbox.VerifyNoOtherCalls();
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 3, 19, 0, 0, TimeSpan.Zero);
    }
}
