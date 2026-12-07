using System.Data;

using ArchLucid.Application.Authorization;
using ArchLucid.Application.Common;
using ArchLucid.Application.Runs;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Runs;

/// <summary>TB-956: co-commit <see cref="AuditEventTypes.ArchitectureReviewArchived" /> with unsealed run archive when SQL UoW is available.</summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class ArchitectureRunArchiveServiceSameTxAuditTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
    };

    private static readonly Guid RunId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    [Fact]
    public async Task TryArchiveAsync_WhenSqlUnitOfWorkAvailable_CoCommitsArchiveAndRequiredAudit()
    {
        (ArchitectureRunArchiveService sut, Mock<IRunRepository> runs, Mock<IArchLucidUnitOfWork> unitOfWork, List<string> order) =
            CreateSqlSut();

        runs
            .Setup(repository => repository.ArchiveUnsealedRunAsync(
                Scope,
                RunId,
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("archive"))
            .ReturnsAsync(new RunArchiveByIdsResult { SucceededRunIds = [RunId] });

        ArchitectureRunArchiveOutcome outcome = await sut.TryArchiveAsync(RunId, CancellationToken.None);

        outcome.Should().Be(ArchitectureRunArchiveOutcome.Archived);
        order.Should().Equal("archive", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
        runs.Verify(
            repository => repository.EvictCachedRunAsync(Scope, RunId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task TryArchiveAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        (ArchitectureRunArchiveService sut, Mock<IRunRepository> runs, Mock<IArchLucidUnitOfWork> unitOfWork, _) =
            CreateSqlSut(failAudit: true);

        runs
            .Setup(repository => repository.ArchiveUnsealedRunAsync(
                Scope,
                RunId,
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .ReturnsAsync(new RunArchiveByIdsResult { SucceededRunIds = [RunId] });

        Func<Task> act = () => sut.TryArchiveAsync(RunId, CancellationToken.None);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task TryArchiveAsync_WhenInMemoryRequiredAuditFails_AfterCommit_ThrowsAndLeavesArchiveCommitted()
    {
        Mock<IRunRepository> runs = new();
        runs
            .Setup(repository => repository.GetByIdIncludingArchivedAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunRecord
            {
                RunId = RunId,
                TenantId = Scope.TenantId,
                WorkspaceId = Scope.WorkspaceId,
                ScopeProjectId = Scope.ProjectId,
            });
        runs
            .Setup(repository => repository.ArchiveUnsealedRunAsync(
                Scope,
                RunId,
                It.IsAny<CancellationToken>(),
                null,
                null))
            .ReturnsAsync(new RunArchiveByIdsResult { SucceededRunIds = [RunId] });

        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        Mock<IAuditService> audit = new();
        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit write failed"));

        ArchitectureRunArchiveService sut = CreateService(runs.Object, audit.Object, factory.Object);

        Func<Task> act = () => sut.TryArchiveAsync(RunId, CancellationToken.None);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private static (
        ArchitectureRunArchiveService Sut,
        Mock<IRunRepository> Runs,
        Mock<IArchLucidUnitOfWork> UnitOfWork,
        List<string> Order) CreateSqlSut(bool failAudit = false)
    {
        IDbConnection connection = Mock.Of<IDbConnection>();
        Mock<IDbTransaction> transaction = new();
        transaction.SetupGet(t => t.Connection).Returns(connection);

        List<string> order = [];
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(true);
        unitOfWork.SetupGet(u => u.Connection).Returns(connection);
        unitOfWork.SetupGet(u => u.Transaction).Returns(transaction.Object);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);
        unitOfWork
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("commit"))
            .Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        Mock<IRunRepository> runs = new();
        runs
            .Setup(repository => repository.GetByIdIncludingArchivedAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunRecord
            {
                RunId = RunId,
                TenantId = Scope.TenantId,
                WorkspaceId = Scope.WorkspaceId,
                ScopeProjectId = Scope.ProjectId,
            });
        runs
            .Setup(repository => repository.EvictCachedRunAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IAuditService> audit = new();
        if (failAudit)
        {
            audit
                .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("audit write failed"));
        }
        else
        {
            audit
                .Setup(a => a.LogAsync(
                    It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.ArchitectureReviewArchived),
                    unitOfWork.Object,
                    It.IsAny<CancellationToken>()))
                .Callback(() => order.Add("audit"))
                .Returns(Task.CompletedTask);
        }

        ArchitectureRunArchiveService sut = CreateService(runs.Object, audit.Object, factory.Object);
        return (sut, runs, unitOfWork, order);
    }

    private static ArchitectureRunArchiveService CreateService(
        IRunRepository runs,
        IAuditService audit,
        IArchLucidUnitOfWorkFactory unitOfWorkFactory)
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(p => p.GetCurrentScope()).Returns(Scope);

        Mock<IActorContext> actor = new();
        actor.Setup(a => a.GetActor()).Returns("operator@test");
        actor.Setup(a => a.GetActorId()).Returns("operator@test");

        return new ArchitectureRunArchiveService(
            runs,
            scopeProvider.Object,
            audit,
            actor.Object,
            Mock.Of<IWorkOwnershipDeleteAuthorizationService>(),
            unitOfWorkFactory,
            NullLogger<ArchitectureRunArchiveService>.Instance);
    }
}