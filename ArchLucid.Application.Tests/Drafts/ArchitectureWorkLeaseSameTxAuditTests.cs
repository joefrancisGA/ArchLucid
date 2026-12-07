using System.Data;

using ArchLucid.Application.Architecture;
using ArchLucid.Application.Drafts;
using ArchLucid.Contracts.Drafts;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Drafts;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ArchitectureWorkLeaseSameTxAuditTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    private static readonly Guid DraftId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid ArchitectureId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    private static readonly Guid HolderA = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public async Task AcquireAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        Mock<IDraftRequestRepository> drafts = CreateDrafts();
        Mock<IArchitectureWorkLeaseRepository> leases = new();
        Mock<IAuditService> audit = new();
        Mock<IArchLucidUnitOfWork> unitOfWork = CreateSqlUnitOfWork();
        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        leases
            .Setup(l => l.UpsertAsync(
                Scope,
                It.IsAny<ArchitectureWorkLeaseRecord>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit write failed"));

        ArchitectureWorkLeaseService sut = BuildSut(drafts, leases.Object, audit.Object, factory.Object);

        Func<Task> act = () => sut.AcquireAsync(
            Scope,
            DraftId,
            ArchitectureSharePlatformUserActorOid.FromUserId(HolderA),
            true,
            CancellationToken.None);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();

        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task StealAsync_WhenSqlPathSucceeds_EnlistsAuditBeforeCommit()
    {
        Mock<IDraftRequestRepository> drafts = CreateDrafts();
        Mock<IArchitectureWorkLeaseRepository> leases = new();
        Mock<IAuditService> audit = new();
        Mock<IArchLucidUnitOfWork> unitOfWork = CreateSqlUnitOfWork();
        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        List<string> order = [];

        leases
            .Setup(l => l.UpsertAsync(
                Scope,
                It.IsAny<ArchitectureWorkLeaseRecord>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("upsert"))
            .Returns(Task.CompletedTask);

        audit
            .Setup(a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.ArchitectureWorkLeaseStolen),
                unitOfWork.Object,
                It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("audit"))
            .Returns(Task.CompletedTask);

        unitOfWork
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("commit"))
            .Returns(Task.CompletedTask);

        ArchitectureWorkLeaseService sut = BuildSut(drafts, leases.Object, audit.Object, factory.Object);

        ArchitectureWorkLeaseStealResult result = await sut.StealAsync(
            Scope,
            DraftId,
            ArchitectureSharePlatformUserActorOid.FromUserId(HolderA),
            true,
            CancellationToken.None);

        result.Status.Should().Be(ArchitectureWorkLeaseStealStatus.Stolen);
        order.Should().Equal("upsert", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private static Mock<IDraftRequestRepository> CreateDrafts()
    {
        Mock<IDraftRequestRepository> drafts = new();
        drafts
            .Setup(d => d.GetAsync(Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId, DraftId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DraftRequestResponse
            {
                DraftId = DraftId,
                TenantId = Scope.TenantId,
                WorkspaceId = Scope.WorkspaceId,
                ProjectId = Scope.ProjectId,
                ArchitectureId = ArchitectureId,
                Status = DraftRequestStatus.Drafting,
            });
        return drafts;
    }

    private static Mock<IArchLucidUnitOfWork> CreateSqlUnitOfWork()
    {
        IDbConnection connection = Mock.Of<IDbConnection>();
        Mock<IDbTransaction> transaction = new();
        transaction.SetupGet(t => t.Connection).Returns(connection);

        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(true);
        unitOfWork.SetupGet(u => u.Connection).Returns(connection);
        unitOfWork.SetupGet(u => u.Transaction).Returns(transaction.Object);
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);
        return unitOfWork;
    }

    private static ArchitectureWorkLeaseService BuildSut(
        Mock<IDraftRequestRepository> drafts,
        IArchitectureWorkLeaseRepository leases,
        IAuditService audit,
        IArchLucidUnitOfWorkFactory factory)
    {
        Mock<IArchitectureWorkLeaseHolderResolver> holders = new();
        holders
            .Setup(h => h.TryResolveHolderUserIdAsync(Scope, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(HolderA);

        Mock<IArchitectureShareAccessService> shares = new();
        shares
            .Setup(s => s.EvaluateAsync(
                Scope,
                ArchitectureId,
                It.IsAny<string>(),
                true,
                true,
                false,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureShareAccessEvaluation
            {
                ArchitectureFound = true,
                RestrictToShares = false,
                CanDecide = true,
            });

        return new(
            drafts.Object,
            leases,
            holders.Object,
            shares.Object,
            audit,
            factory,
            NullLogger<ArchitectureWorkLeaseService>.Instance);
    }
}
