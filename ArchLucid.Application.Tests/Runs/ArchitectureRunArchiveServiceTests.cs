using ArchLucid.Application.Authorization;
using ArchLucid.Application.Common;
using ArchLucid.Application.Runs;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Repositories;

using FluentAssertions;

using Moq;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace ArchLucid.Application.Tests.Runs;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ArchitectureRunArchiveServiceTests
{
    [Fact]
    public async Task TryArchiveAsync_returns_already_archived_when_another_request_archives_first()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        InMemoryRunRepository runs = new();
        await runs.SaveAsync(
            new RunRecord
            {
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ScopeProjectId = scope.ProjectId,
                RunId = runId,
            },
            CancellationToken.None);

        Mock<IWorkOwnershipDeleteAuthorizationService> authorization = new();
        authorization
            .Setup(a => a.EnsureCanDeleteOwnedWorkAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Returns(async (string? _, CancellationToken ct) =>
            {
                RunArchiveByIdsResult otherArchive = await runs.ArchiveRunsByIdsAsync([runId], ct);
                otherArchive.SucceededRunIds.Should().Equal(runId);
            });
        Mock<IAuditService> audit = new();
        ArchitectureRunArchiveService service = CreateService(runs, scope, audit.Object, authorization.Object);

        ArchitectureRunArchiveOutcome outcome = await service.TryArchiveAsync(runId, CancellationToken.None);

        outcome.Should().Be(ArchitectureRunArchiveOutcome.AlreadyArchived);
        audit.Verify(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task TryArchiveAsync_blocks_sealed_reviews()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        InMemoryRunRepository runs = new();

        await runs.SaveAsync(
            new RunRecord
            {
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ScopeProjectId = scope.ProjectId,
                RunId = runId,
                ProjectId = "retail-api",
                CreatedUtc = DateTime.UtcNow,
                GoldenManifestId = Guid.NewGuid(),
            },
            CancellationToken.None);

        ArchitectureRunArchiveService service = CreateService(runs, scope);

        ArchitectureRunArchiveOutcome outcome =
            await service.TryArchiveAsync(runId, CancellationToken.None);

        outcome.Should().Be(ArchitectureRunArchiveOutcome.SealedReviewBlocked);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TryArchiveAsync_archives_in_flight_review_and_emits_audit(bool cancelWhenAuditStarts)
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        InMemoryRunRepository runs = new();

        await runs.SaveAsync(
            new RunRecord
            {
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ScopeProjectId = scope.ProjectId,
                RunId = runId,
                ProjectId = "retail-api",
                CreatedUtc = DateTime.UtcNow,
            },
            CancellationToken.None);

        using CancellationTokenSource request = new();
        Mock<IAuditService> audit = new();
        AuditEvent? captured = null;
        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Callback<AuditEvent, CancellationToken>((evt, ct) =>
            {
                if (cancelWhenAuditStarts)
                    request.Cancel();

                ct.ThrowIfCancellationRequested();
                captured = evt;
            })
            .Returns(Task.CompletedTask);

        ArchitectureRunArchiveService service = CreateService(runs, scope, audit.Object);

        ArchitectureRunArchiveOutcome outcome =
            await service.TryArchiveAsync(runId, request.Token);

        outcome.Should().Be(ArchitectureRunArchiveOutcome.Archived);

        ArchitectureRunArchiveOutcome secondOutcome =
            await service.TryArchiveAsync(runId, CancellationToken.None);

        secondOutcome.Should().Be(ArchitectureRunArchiveOutcome.AlreadyArchived);
        captured.Should().NotBeNull();
        captured!.EventType.Should().Be(AuditEventTypes.ArchitectureReviewArchived);
        audit.Verify(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    private static ArchitectureRunArchiveService CreateService(
        InMemoryRunRepository runs,
        ScopeContext scope,
        IAuditService? auditService = null,
        IWorkOwnershipDeleteAuthorizationService? authorization = null)
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(p => p.GetCurrentScope()).Returns(scope);

        Mock<IActorContext> actor = new();
        actor.Setup(a => a.GetActor()).Returns("operator@test");
        actor.Setup(a => a.GetActorId()).Returns("operator@test");

        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> unitOfWorkFactory = new();
        unitOfWorkFactory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        return new ArchitectureRunArchiveService(
            runs,
            scopeProvider.Object,
            auditService ?? new Mock<IAuditService>().Object,
            actor.Object,
            authorization ?? Mock.Of<IWorkOwnershipDeleteAuthorizationService>(),
            unitOfWorkFactory.Object,
            NullLogger<ArchitectureRunArchiveService>.Instance);
    }
}
