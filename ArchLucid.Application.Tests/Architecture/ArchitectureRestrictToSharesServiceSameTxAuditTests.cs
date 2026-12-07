using System.Data;

using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Architecture;

/// <summary>
///     TB-956: co-commit <see cref="AuditEventTypes.ArchitectureRestrictToSharesEnabled" /> /
///     <see cref="AuditEventTypes.ArchitectureRestrictToSharesDisabled" /> with identity mutate on SetAsync.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ArchitectureRestrictToSharesServiceSameTxAuditTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
    };

    private static readonly Guid ArchitectureId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid ActorUserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    [Fact]
    public async Task SetAsync_WhenSqlUnitOfWorkAvailable_CoCommitsRestrictFlagAndRequiredAudit()
    {
        (ArchitectureRestrictToSharesService sut,
            Mock<IArchitectureIdentityRepository> identities,
            _,
            Mock<IArchLucidUnitOfWork> unitOfWork,
            List<string> order) = CreateSqlSut();

        identities
            .Setup(repository => repository.TrySetRestrictToSharesAsync(
                Scope,
                ArchitectureId,
                false,
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("mutate"))
            .ReturnsAsync(true);

        ArchitectureRestrictToSharesSetResult result = await sut.SetAsync(
            Scope,
            ArchitectureId,
            restrictToShares: false,
            confirmOptIn: false,
            Guid.Empty,
            "jwt:actor");

        result.Status.Should().Be(ArchitectureRestrictToSharesSetStatus.Success);
        order.Should().Equal("mutate", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SetAsync_WhenSqlEnableBootstrapsAdminShare_CoCommitsShareUpsertWithRequiredAudit()
    {
        (ArchitectureRestrictToSharesService sut,
            Mock<IArchitectureIdentityRepository> identities,
            Mock<IArchitectureShareRepository> shares,
            Mock<IArchLucidUnitOfWork> unitOfWork,
            List<string> order) = CreateSqlSut(expectEnabledAudit: true);

        shares
            .Setup(repository => repository.CountByArchitectureIdAsync(
                Scope,
                ArchitectureId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        identities
            .Setup(repository => repository.TrySetRestrictToSharesAsync(
                Scope,
                ArchitectureId,
                true,
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("mutate"))
            .ReturnsAsync(true);

        shares
            .Setup(repository => repository.UpsertAsync(
                Scope,
                It.IsAny<ArchitectureShareRecord>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("share"))
            .Returns(Task.CompletedTask);

        ArchitectureRestrictToSharesSetResult result = await sut.SetAsync(
            Scope,
            ArchitectureId,
            restrictToShares: true,
            confirmOptIn: true,
            ActorUserId,
            "jwt:actor");

        result.Status.Should().Be(ArchitectureRestrictToSharesSetStatus.Success);
        result.Response!.ActorAdminShareInserted.Should().BeTrue();
        order.Should().Equal("mutate", "share", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
        shares.Verify(
            repository => repository.UpsertAsync(
                Scope,
                It.Is<ArchitectureShareRecord>(share =>
                    share.ArchitectureId == ArchitectureId
                    && share.Role == ArchitectureShareRoles.Admin
                    && share.GrantedBy == "jwt:actor"),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction),
            Times.Once);
    }

    [Fact]
    public async Task SetAsync_WhenSqlIdentityMutateMisses_DoesNotUpsertBootstrapShare()
    {
        (ArchitectureRestrictToSharesService sut,
            Mock<IArchitectureIdentityRepository> identities,
            Mock<IArchitectureShareRepository> shares,
            Mock<IArchLucidUnitOfWork> unitOfWork,
            _) = CreateSqlSut(expectEnabledAudit: true);

        shares
            .Setup(repository => repository.CountByArchitectureIdAsync(
                Scope,
                ArchitectureId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        identities
            .Setup(repository => repository.TrySetRestrictToSharesAsync(
                Scope,
                ArchitectureId,
                true,
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .ReturnsAsync(false);

        ArchitectureRestrictToSharesSetResult result = await sut.SetAsync(
            Scope,
            ArchitectureId,
            restrictToShares: true,
            confirmOptIn: true,
            ActorUserId,
            "jwt:actor");

        result.Status.Should().Be(ArchitectureRestrictToSharesSetStatus.ArchitectureNotFound);
        shares.Verify(
            repository => repository.UpsertAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<ArchitectureShareRecord>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<IDbConnection?>(),
                It.IsAny<IDbTransaction?>()),
            Times.Never);
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task SetAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        (ArchitectureRestrictToSharesService sut,
            Mock<IArchitectureIdentityRepository> identities,
            _,
            Mock<IArchLucidUnitOfWork> unitOfWork,
            _) = CreateSqlSut(failAudit: true);

        identities
            .Setup(repository => repository.TrySetRestrictToSharesAsync(
                Scope,
                ArchitectureId,
                false,
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .ReturnsAsync(true);

        Func<Task> act = () => sut.SetAsync(
            Scope,
            ArchitectureId,
            restrictToShares: false,
            confirmOptIn: false,
            Guid.Empty,
            "jwt:actor");

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task SetAsync_WhenInMemoryEnableBootstrapsAdminShare_UpsertsShareBeforeIdentityMutate()
    {
        List<string> order = [];
        Mock<IArchitectureIdentityRepository> identities = CreateIdentityMock();
        Mock<IArchitectureShareRepository> shares = new();
        shares
            .Setup(repository => repository.CountByArchitectureIdAsync(
                Scope,
                ArchitectureId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        shares
            .Setup(repository => repository.UpsertAsync(
                Scope,
                It.IsAny<ArchitectureShareRecord>(),
                It.IsAny<CancellationToken>(),
                null,
                null))
            .Callback(() => order.Add("share"))
            .Returns(Task.CompletedTask);
        identities
            .Setup(repository => repository.TrySetRestrictToSharesAsync(
                Scope,
                ArchitectureId,
                true,
                It.IsAny<CancellationToken>(),
                null,
                null))
            .Callback(() => order.Add("mutate"))
            .ReturnsAsync(true);

        ArchitectureRestrictToSharesService sut = CreateInMemorySut(identities, shares, out _);

        ArchitectureRestrictToSharesSetResult result = await sut.SetAsync(
            Scope,
            ArchitectureId,
            restrictToShares: true,
            confirmOptIn: true,
            ActorUserId,
            "jwt:actor");

        result.Status.Should().Be(ArchitectureRestrictToSharesSetStatus.Success);
        order.Should().Equal("share", "mutate");
    }

    [Fact]
    public async Task SetAsync_WhenInMemoryBootstrapUpsertFails_DoesNotEnableRestrict()
    {
        Mock<IArchitectureIdentityRepository> identities = CreateIdentityMock();
        Mock<IArchitectureShareRepository> shares = new();
        shares
            .Setup(repository => repository.CountByArchitectureIdAsync(
                Scope,
                ArchitectureId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        shares
            .Setup(repository => repository.UpsertAsync(
                Scope,
                It.IsAny<ArchitectureShareRecord>(),
                It.IsAny<CancellationToken>(),
                null,
                null))
            .ThrowsAsync(new InvalidOperationException("share upsert failed"));

        ArchitectureRestrictToSharesService sut = CreateInMemorySut(identities, shares, out Mock<IArchLucidUnitOfWork> unitOfWork);

        Func<Task> act = () => sut.SetAsync(
            Scope,
            ArchitectureId,
            restrictToShares: true,
            confirmOptIn: true,
            ActorUserId,
            "jwt:actor");

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("share upsert failed");
        identities.Verify(
            repository => repository.TrySetRestrictToSharesAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<IDbConnection?>(),
                It.IsAny<IDbTransaction?>()),
            Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SetAsync_WhenInMemoryBootstrapUpsertSucceedsBeforeIdentityMiss_UpsertCalledFirst()
    {
        List<string> order = [];
        Mock<IArchitectureIdentityRepository> identities = CreateIdentityMock();
        Mock<IArchitectureShareRepository> shares = new();
        shares
            .Setup(repository => repository.CountByArchitectureIdAsync(
                Scope,
                ArchitectureId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        shares
            .Setup(repository => repository.UpsertAsync(
                Scope,
                It.IsAny<ArchitectureShareRecord>(),
                It.IsAny<CancellationToken>(),
                null,
                null))
            .Callback(() => order.Add("share"))
            .Returns(Task.CompletedTask);
        identities
            .Setup(repository => repository.TrySetRestrictToSharesAsync(
                Scope,
                ArchitectureId,
                true,
                It.IsAny<CancellationToken>(),
                null,
                null))
            .Callback(() => order.Add("mutate"))
            .ReturnsAsync(false);

        ArchitectureRestrictToSharesService sut = CreateInMemorySut(identities, shares, out Mock<IArchLucidUnitOfWork> unitOfWork);

        ArchitectureRestrictToSharesSetResult result = await sut.SetAsync(
            Scope,
            ArchitectureId,
            restrictToShares: true,
            confirmOptIn: true,
            ActorUserId,
            "jwt:actor");

        result.Status.Should().Be(ArchitectureRestrictToSharesSetStatus.ArchitectureNotFound);
        order.Should().Equal("share", "mutate");
        shares.Verify(
            repository => repository.UpsertAsync(
                Scope,
                It.IsAny<ArchitectureShareRecord>(),
                It.IsAny<CancellationToken>(),
                null,
                null),
            Times.Once);
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task SetAsync_WhenInMemoryRequiredAuditFails_AfterCommit_ThrowsAndLeavesRestrictCommitted()
    {
        Mock<IArchitectureIdentityRepository> identities = CreateIdentityMock();
        identities
            .Setup(repository => repository.TrySetRestrictToSharesAsync(
                Scope,
                ArchitectureId,
                false,
                It.IsAny<CancellationToken>(),
                null,
                null))
            .ReturnsAsync(true);

        Mock<IArchitectureShareRepository> shares = new();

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

        ArchitectureRestrictToSharesService sut = new(
            identities.Object,
            shares.Object,
            factory.Object,
            new ArchitectureShareAuditSupport(audit.Object, NullLogger<ArchitectureShareAuditSupport>.Instance),
            NullLogger<ArchitectureRestrictToSharesService>.Instance);

        Func<Task> act = () => sut.SetAsync(
            Scope,
            ArchitectureId,
            restrictToShares: false,
            confirmOptIn: false,
            Guid.Empty,
            "jwt:actor");

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
        identities.Verify(
            repository => repository.TrySetRestrictToSharesAsync(
                Scope,
                ArchitectureId,
                false,
                It.IsAny<CancellationToken>(),
                null,
                null),
            Times.Once);
    }

    private static ArchitectureRestrictToSharesService CreateInMemorySut(
        Mock<IArchitectureIdentityRepository> identities,
        Mock<IArchitectureShareRepository> shares,
        out Mock<IArchLucidUnitOfWork> unitOfWork)
    {
        unitOfWork = new Mock<IArchLucidUnitOfWork>();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        Mock<IAuditService> audit = new();
        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return new ArchitectureRestrictToSharesService(
            identities.Object,
            shares.Object,
            factory.Object,
            new ArchitectureShareAuditSupport(audit.Object, NullLogger<ArchitectureShareAuditSupport>.Instance),
            NullLogger<ArchitectureRestrictToSharesService>.Instance);
    }

    private static (
        ArchitectureRestrictToSharesService Sut,
        Mock<IArchitectureIdentityRepository> Identities,
        Mock<IArchitectureShareRepository> Shares,
        Mock<IArchLucidUnitOfWork> UnitOfWork,
        List<string> Order) CreateSqlSut(bool failAudit = false, bool expectEnabledAudit = false)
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

        Mock<IArchitectureIdentityRepository> identities = CreateIdentityMock();
        Mock<IArchitectureShareRepository> shares = new();

        Mock<IAuditService> audit = new();

        if (failAudit)
        {
            audit
                .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("audit write failed"));
        }
        else
        {
            string expectedEventType = expectEnabledAudit
                ? AuditEventTypes.ArchitectureRestrictToSharesEnabled
                : AuditEventTypes.ArchitectureRestrictToSharesDisabled;

            audit
                .Setup(a => a.LogAsync(
                    It.Is<AuditEvent>(e => e.EventType == expectedEventType),
                    unitOfWork.Object,
                    It.IsAny<CancellationToken>()))
                .Callback(() => order.Add("audit"))
                .Returns(Task.CompletedTask);
        }

        ArchitectureRestrictToSharesService sut = new(
            identities.Object,
            shares.Object,
            factory.Object,
            new ArchitectureShareAuditSupport(audit.Object, NullLogger<ArchitectureShareAuditSupport>.Instance),
            NullLogger<ArchitectureRestrictToSharesService>.Instance);

        return (sut, identities, shares, unitOfWork, order);
    }

    private static Mock<IArchitectureIdentityRepository> CreateIdentityMock()
    {
        Mock<IArchitectureIdentityRepository> identities = new();
        identities
            .Setup(repository => repository.GetByIdAsync(Scope, ArchitectureId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureIdentityRecord
            {
                ArchitectureId = ArchitectureId,
                TenantId = Scope.TenantId,
                WorkspaceId = Scope.WorkspaceId,
                ScopeProjectId = Scope.ProjectId,
            });
        return identities;
    }
}
