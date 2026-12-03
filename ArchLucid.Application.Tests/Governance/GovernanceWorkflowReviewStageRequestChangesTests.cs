using ArchLucid.Application.Common;
using ArchLucid.Application.Governance.Workflow.Stages;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Integration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.IntegrationOutbox;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Queries;

using FluentAssertions;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class GovernanceWorkflowReviewStageRequestChangesTests
{
    [Fact]
    public async Task RequestChanges_does_not_publish_rejected_integration_event()
    {
        Mock<IGovernanceApprovalRequestRepository> approvalRepo = new();
        Mock<IBaselineMutationAuditService> baselineAudit = new();
        Mock<IAuditService> durableAudit = new();
        Mock<IScopeContextProvider> scopeContext = new();
        Mock<IIntegrationEventPublisher> integrationPublisher = new();
        Mock<IIntegrationEventOutboxRepository> integrationOutbox = new();
        Mock<IArchLucidUnitOfWorkFactory> unitOfWorkFactory = new();
        Mock<IArchLucidUnitOfWork> unitOfWork = new();

        scopeContext
            .Setup(s => s.GetCurrentScope())
            .Returns(
                new ScopeContext
                {
                    TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                    ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                });

        durableAudit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IOptionsMonitor<IntegrationEventsOptions>> integrationOptions = new();
        integrationOptions.Setup(o => o.CurrentValue).Returns(new IntegrationEventsOptions { TransactionalOutboxEnabled = false });

        GovernanceApprovalRequest existing = new()
        {
            ApprovalRequestId = "apr-changes",
            Status = GovernanceApprovalStatus.Submitted,
            RequestedBy = "alice",
            RequestedByActorKey = "alice-key",
        };

        approvalRepo.Setup(r => r.GetByIdAsync("apr-changes", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        approvalRepo
            .Setup(r => r.TryTransitionFromReviewableAsync(
                "apr-changes",
                GovernanceApprovalStatus.ChangesRequested,
                "reviewer",
                "reviewer-key",
                "Please fix",
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        unitOfWorkFactory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        (GovernanceWorkflowAuditSupport auditSupport, GovernanceWorkflowIntegrationEventSupport integrationEvents) =
            CreateSupport(durableAudit.Object, scopeContext.Object, integrationOutbox.Object, integrationPublisher.Object, integrationOptions.Object);

        GovernanceWorkflowReviewStage sut = new(
            approvalRepo.Object,
            baselineAudit.Object,
            auditSupport,
            integrationEvents,
            unitOfWorkFactory.Object,
            NullLogger<GovernanceWorkflowReviewStage>.Instance);

        GovernanceApprovalRequest result = await sut.RequestChangesAsync(
            "apr-changes",
            "reviewer",
            "reviewer-key",
            "Please fix");

        result.Status.Should().Be(GovernanceApprovalStatus.ChangesRequested);

        integrationPublisher.Verify(
            p => p.PublishAsync(
                IntegrationEventTypes.GovernanceApprovalRejectedV1,
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<string?>(),
                It.IsAny<IReadOnlyDictionary<string, object>?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        integrationPublisher.Verify(
            p => p.PublishAsync(
                IntegrationEventTypes.GovernanceApprovalApprovedV1,
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<string?>(),
                It.IsAny<IReadOnlyDictionary<string, object>?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        durableAudit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.GovernanceApprovalChangesRequested),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RequestChanges_identical_retry_is_idempotent_without_duplicate_baseline()
    {
        Mock<IGovernanceApprovalRequestRepository> approvalRepo = new();
        Mock<IBaselineMutationAuditService> baselineAudit = new();
        Mock<IAuditService> durableAudit = new();
        Mock<IScopeContextProvider> scopeContext = new();
        Mock<IIntegrationEventPublisher> integrationPublisher = new();
        Mock<IIntegrationEventOutboxRepository> integrationOutbox = new();
        Mock<IArchLucidUnitOfWorkFactory> unitOfWorkFactory = new();
        Mock<IArchLucidUnitOfWork> unitOfWork = new();

        scopeContext
            .Setup(s => s.GetCurrentScope())
            .Returns(
                new ScopeContext
                {
                    TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                    ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                });

        GovernanceApprovalRequest alreadyReviewed = new()
        {
            ApprovalRequestId = "apr-idempotent",
            Status = GovernanceApprovalStatus.ChangesRequested,
            RequestedBy = "alice",
            RequestedByActorKey = "alice-key",
            ReviewedBy = "reviewer",
            ReviewedByActorKey = "reviewer-key",
            ReviewComment = "same note",
        };

        approvalRepo.Setup(r => r.GetByIdAsync("apr-idempotent", It.IsAny<CancellationToken>()))
            .ReturnsAsync(alreadyReviewed);

        Mock<IOptionsMonitor<IntegrationEventsOptions>> integrationOptions = new();
        integrationOptions.Setup(o => o.CurrentValue).Returns(new IntegrationEventsOptions { TransactionalOutboxEnabled = false });

        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        unitOfWorkFactory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        (GovernanceWorkflowAuditSupport auditSupport, GovernanceWorkflowIntegrationEventSupport integrationEvents) =
            CreateSupport(durableAudit.Object, scopeContext.Object, integrationOutbox.Object, integrationPublisher.Object, integrationOptions.Object);

        GovernanceWorkflowReviewStage sut = new(
            approvalRepo.Object,
            baselineAudit.Object,
            auditSupport,
            integrationEvents,
            unitOfWorkFactory.Object,
            NullLogger<GovernanceWorkflowReviewStage>.Instance);

        GovernanceApprovalRequest result = await sut.RequestChangesAsync(
            "apr-idempotent",
            "reviewer",
            "reviewer-key",
            "same note");

        result.ApprovalRequestId.Should().Be("apr-idempotent");

        baselineAudit.Verify(
            a => a.RecordAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);

        durableAudit.Verify(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static (GovernanceWorkflowAuditSupport AuditSupport, GovernanceWorkflowIntegrationEventSupport IntegrationEvents) CreateSupport(
        IAuditService durableAudit,
        IScopeContextProvider scopeContextProvider,
        IIntegrationEventOutboxRepository integrationEventOutbox,
        IIntegrationEventPublisher integrationEventPublisher,
        IOptionsMonitor<IntegrationEventsOptions> integrationEventsOptions)
    {
        GovernanceWorkflowAuditSupport auditSupport = new(
            durableAudit,
            scopeContextProvider,
            NullLogger<GovernanceWorkflowAuditSupport>.Instance);

        GovernanceWorkflowIntegrationEventSupport integrationEvents = new(
            scopeContextProvider,
            integrationEventOutbox,
            integrationEventPublisher,
            integrationEventsOptions,
            Mock.Of<IAuthorityQueryService>(),
            Mock.Of<IManifestHashService>(),
            NullLogger<GovernanceWorkflowIntegrationEventSupport>.Instance);

        return (auditSupport, integrationEvents);
    }
}