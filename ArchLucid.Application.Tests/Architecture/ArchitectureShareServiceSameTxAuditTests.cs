using System.Data;

using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Repositories;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class ArchitectureShareServiceSameTxAuditTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
    };

    private const string ActorOid = "jwt:11111111-1111-1111-1111-111111111111:admin";
    private const string TargetOid = "jwt:11111111-1111-1111-1111-111111111111:viewer";

    [Fact]
    public async Task PutShareAsync_WhenSqlUnitOfWorkAvailable_CoCommitsShareAndRequiredAudit()
    {
        (ArchitectureShareService sut, Mock<IArchitectureShareRepository> shares, Mock<IArchLucidUnitOfWork> unitOfWork, List<string> sequence) =
            await CreateSqlSutAsync();

        shares
            .Setup(repository => repository.UpsertAsync(
                Scope,
                It.IsAny<ArchitectureShareRecord>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => sequence.Add("upsert"))
            .Returns(Task.CompletedTask);

        ArchitectureShareMutationResult result = await sut.PutShareAsync(
            Scope,
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            new PutArchitectureShareRequest
            {
                ActorOid = TargetOid,
                Role = ArchitectureShareRoles.View,
            },
            "Admin User",
            ActorOid);

        result.Status.Should().Be(ArchitectureShareMutationStatus.Success);
        sequence.Should().Equal("upsert", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PutShareAsync_WhenSqlRequiredAuditFails_RollsBackWithoutCommit()
    {
        (ArchitectureShareService sut, Mock<IArchitectureShareRepository> shares, Mock<IArchLucidUnitOfWork> unitOfWork, _) =
            await CreateSqlSutAsync(failAudit: true);

        shares
            .Setup(repository => repository.UpsertAsync(
                Scope,
                It.IsAny<ArchitectureShareRecord>(),
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        Func<Task> act = () => sut.PutShareAsync(
            Scope,
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            new PutArchitectureShareRequest
            {
                ActorOid = TargetOid,
                Role = ArchitectureShareRoles.View,
            },
            "Admin User",
            ActorOid);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PutShareAsync_WhenInMemoryRequiredAuditFails_AfterCommit_ThrowsAndLeavesShareCommitted()
    {
        Guid architectureId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        Mock<IArchitectureIdentityRepository> identities = new();
        identities
            .Setup(repository => repository.GetByIdAsync(Scope, architectureId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureIdentityRecord
            {
                ArchitectureId = architectureId,
                RestrictToShares = true,
            });

        Mock<IArchitectureShareRepository> shares = new();
        shares
            .Setup(repository => repository.TryGetAsync(Scope, architectureId, ActorOid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureShareRecord
            {
                ArchitectureId = architectureId,
                ActorOid = ActorOid,
                Role = ArchitectureShareRoles.Admin,
            });
        shares
            .Setup(repository => repository.UpsertAsync(
                Scope,
                It.IsAny<ArchitectureShareRecord>(),
                It.IsAny<CancellationToken>(),
                null,
                null))
            .Returns(Task.CompletedTask);
        shares
            .Setup(repository => repository.ListByArchitectureIdAsync(Scope, architectureId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ArchitectureShareRecord>());

        Mock<IAuditService> audit = new();
        audit
            .Setup(service => service.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit store unavailable"));

        ArchitectureShareService sut = new(
            identities.Object,
            shares.Object,
            factory.Object,
            new ArchitectureShareAuditSupport(audit.Object, NullLogger<ArchitectureShareAuditSupport>.Instance),
            NullLogger<ArchitectureShareService>.Instance);

        Func<Task> act = () => sut.PutShareAsync(
            Scope,
            architectureId,
            new PutArchitectureShareRequest
            {
                ActorOid = TargetOid,
                Role = ArchitectureShareRoles.View,
            },
            "Admin User",
            ActorOid);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
        shares.Verify(
            repository => repository.UpsertAsync(
                Scope,
                It.IsAny<ArchitectureShareRecord>(),
                It.IsAny<CancellationToken>(),
                null,
                null),
            Times.Once);
    }

    [Fact]
    public async Task RevokeShareAsync_WhenSqlUnitOfWorkAvailable_CoCommitsDeleteAndRequiredAudit()
    {
        (ArchitectureShareService sut, Mock<IArchitectureShareRepository> shares, Mock<IArchLucidUnitOfWork> unitOfWork, List<string> sequence) =
            await CreateSqlSutAsync();

        shares
            .Setup(repository => repository.TryDeleteAsync(
                Scope,
                It.IsAny<Guid>(),
                TargetOid,
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => sequence.Add("delete"))
            .ReturnsAsync(true);

        ArchitectureShareMutationResult result = await sut.RevokeShareAsync(
            Scope,
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            TargetOid,
            "Admin User",
            ActorOid);

        result.Status.Should().Be(ArchitectureShareMutationStatus.Success);
        sequence.Should().Equal("delete", "audit", "commit");
    }

    [Fact]
    public async Task PatchRestrictToSharesAsync_WhenSqlUnitOfWorkAvailable_CoCommitsRestrictAndRequiredAudit()
    {
        Guid architectureId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        Mock<IDbConnection> connection = new();
        Mock<IDbTransaction> transaction = new();
        transaction.SetupGet(t => t.Connection).Returns(connection.Object);

        List<string> sequence = [];
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(true);
        unitOfWork.SetupGet(u => u.Connection).Returns(connection.Object);
        unitOfWork.SetupGet(u => u.Transaction).Returns(transaction.Object);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);
        unitOfWork
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("commit"))
            .Returns(Task.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        Mock<IArchitectureIdentityRepository> identities = new();
        identities
            .Setup(repository => repository.GetByIdAsync(Scope, architectureId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureIdentityRecord
            {
                ArchitectureId = architectureId,
                RestrictToShares = false,
            });
        identities
            .Setup(repository => repository.TrySetRestrictToSharesAsync(
                Scope,
                architectureId,
                true,
                It.IsAny<CancellationToken>(),
                connection.Object,
                transaction.Object))
            .Callback(() => sequence.Add("restrict"))
            .ReturnsAsync(true);

        Mock<IArchitectureShareRepository> shares = new();
        shares
            .Setup(repository => repository.TryGetAsync(Scope, architectureId, ActorOid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureShareRecord
            {
                ArchitectureId = architectureId,
                ActorOid = ActorOid,
                Role = ArchitectureShareRoles.Admin,
            });
        shares
            .Setup(repository => repository.CountByArchitectureIdAsync(Scope, architectureId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        shares
            .Setup(repository => repository.ListByArchitectureIdAsync(Scope, architectureId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ArchitectureShareRecord>());

        Mock<IAuditService> audit = new();
        audit
            .Setup(service => service.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("audit"))
            .Returns(Task.CompletedTask);

        ArchitectureShareService sut = new(
            identities.Object,
            shares.Object,
            factory.Object,
            new ArchitectureShareAuditSupport(audit.Object, NullLogger<ArchitectureShareAuditSupport>.Instance),
            NullLogger<ArchitectureShareService>.Instance);

        ArchitectureShareMutationResult result = await sut.PatchRestrictToSharesAsync(
            Scope,
            architectureId,
            new PatchArchitectureRestrictToSharesRequest
            {
                RestrictToShares = true,
                ConfirmRestrict = true,
            },
            "Admin User",
            ActorOid);

        result.Status.Should().Be(ArchitectureShareMutationStatus.Success);
        sequence.Should().Equal("restrict", "audit", "commit");
    }

    private static async Task<(
        ArchitectureShareService Sut,
        Mock<IArchitectureShareRepository> Shares,
        Mock<IArchLucidUnitOfWork> UnitOfWork,
        List<string> Sequence)> CreateSqlSutAsync(bool failAudit = false)
    {
        Guid architectureId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        Mock<IDbConnection> connection = new();
        Mock<IDbTransaction> transaction = new();
        transaction.SetupGet(t => t.Connection).Returns(connection.Object);

        List<string> sequence = [];
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(true);
        unitOfWork.SetupGet(u => u.Connection).Returns(connection.Object);
        unitOfWork.SetupGet(u => u.Transaction).Returns(transaction.Object);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);
        unitOfWork
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("commit"))
            .Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        Mock<IArchitectureIdentityRepository> identities = new();
        identities
            .Setup(repository => repository.GetByIdAsync(Scope, architectureId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureIdentityRecord
            {
                ArchitectureId = architectureId,
                RestrictToShares = true,
            });

        Mock<IArchitectureShareRepository> shares = new();
        shares
            .Setup(repository => repository.TryGetAsync(Scope, architectureId, ActorOid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureShareRecord
            {
                ArchitectureId = architectureId,
                ActorOid = ActorOid,
                Role = ArchitectureShareRoles.Admin,
            });
        shares
            .Setup(repository => repository.ListByArchitectureIdAsync(Scope, architectureId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ArchitectureShareRecord>());

        Mock<IAuditService> audit = new();

        if (failAudit)
        {
            audit
                .Setup(service => service.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("audit store unavailable"));
        }
        else
        {
            audit
                .Setup(service => service.LogAsync(It.IsAny<AuditEvent>(), unitOfWork.Object, It.IsAny<CancellationToken>()))
                .Callback(() => sequence.Add("audit"))
                .Returns(Task.CompletedTask);
        }

        ArchitectureShareService sut = new(
            identities.Object,
            shares.Object,
            factory.Object,
            new ArchitectureShareAuditSupport(audit.Object, NullLogger<ArchitectureShareAuditSupport>.Instance),
            NullLogger<ArchitectureShareService>.Instance);

        await Task.CompletedTask;

        return (sut, shares, unitOfWork, sequence);
    }
}
