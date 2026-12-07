using System.Data;

using ArchLucid.Application.Authorization;
using ArchLucid.Application.Common;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Authorization;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class CustomRoleServiceSameTxAuditTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid RoleId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid UserId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    [Fact]
    public async Task AssignAsync_WhenSqlUnitOfWorkAvailable_CoCommitsAssignmentAndRequiredAudit()
    {
        (CustomRoleService sut, Mock<ICustomRoleRepository> repository, Mock<IArchLucidUnitOfWork> unitOfWork, List<string> order) =
            CreateSqlSut();

        repository
            .Setup(r => r.AssignAsync(
                It.IsAny<UserCustomRoleAssignmentRecord>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("assign"))
            .Returns(Task.CompletedTask);

        await sut.AssignAsync(RoleId, UserId, CancellationToken.None);

        order.Should().Equal("assign", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AssignAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        (CustomRoleService sut, Mock<ICustomRoleRepository> repository, Mock<IArchLucidUnitOfWork> unitOfWork, _) =
            CreateSqlSut(failAudit: true);

        repository
            .Setup(r => r.AssignAsync(
                It.IsAny<UserCustomRoleAssignmentRecord>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        Func<Task> act = () => sut.AssignAsync(RoleId, UserId, CancellationToken.None);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task AssignAsync_WhenInMemoryRequiredAuditFails_AfterCommit_ThrowsAndLeavesAssignment()
    {
        Mock<ICustomRoleRepository> repository = new();
        repository
            .Setup(r => r.TryGetAsync(TenantId, RoleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CustomRoleRecord
            {
                Id = RoleId,
                TenantId = TenantId,
                Name = "Reviewer",
                Permissions = [],
            });
        repository
            .Setup(r => r.AssignAsync(
                It.IsAny<UserCustomRoleAssignmentRecord>(),
                It.IsAny<CancellationToken>(),
                null,
                null))
            .Returns(Task.CompletedTask);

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

        CustomRoleService sut = BuildSut(repository.Object, audit.Object, factory.Object);

        Func<Task> act = () => sut.AssignAsync(RoleId, UserId, CancellationToken.None);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
        repository.Verify(
            r => r.AssignAsync(
                It.IsAny<UserCustomRoleAssignmentRecord>(),
                It.IsAny<CancellationToken>(),
                null,
                null),
            Times.Once);
    }

    private static (
        CustomRoleService Sut,
        Mock<ICustomRoleRepository> Repository,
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

        Mock<ICustomRoleRepository> repository = new();
        repository
            .Setup(r => r.TryGetAsync(TenantId, RoleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CustomRoleRecord
            {
                Id = RoleId,
                TenantId = TenantId,
                Name = "Reviewer",
                Permissions = [],
            });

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
                    It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.IdentityCustomRoleAssigned),
                    unitOfWork.Object,
                    It.IsAny<CancellationToken>()))
                .Callback(() => order.Add("audit"))
                .Returns(Task.CompletedTask);
        }

        return (BuildSut(repository.Object, audit.Object, factory.Object), repository, unitOfWork, order);
    }

    private static CustomRoleService BuildSut(
        ICustomRoleRepository repository,
        IAuditService audit,
        IArchLucidUnitOfWorkFactory factory)
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(new ScopeContext
        {
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
        });

        Mock<IActorContext> actor = new();
        actor.Setup(a => a.GetActorId()).Returns("admin-1");
        actor.Setup(a => a.GetActor()).Returns("Admin One");

        return new CustomRoleService(
            repository,
            scopeProvider.Object,
            actor.Object,
            audit,
            factory,
            NullLogger<CustomRoleService>.Instance);
    }
}
