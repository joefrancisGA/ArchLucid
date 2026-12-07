using System.Data;
using System.Text.Json;

using ArchLucid.Application.Scim;
using ArchLucid.Application.Scim.RoleMapping;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scim;
using ArchLucid.Core.Scim.Models;
using ArchLucid.Core.Tenancy;
using ArchLucid.Core.Transactions;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Scim;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ScimUserRoleOverrideSameTxAuditTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid UserId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public async Task PatchAsync_WhenSqlUnitOfWorkAvailable_CoCommitsRoleOverrideAndUserRow()
    {
        ScimUserRecord existing = User(active: true, role: ArchLucidRoles.Admin, ScimResolvedRoleOrigin.Manual);
        Mock<IScimUserRepository> users = UsersReturning(existing);
        Mock<IArchLucidUnitOfWork> unitOfWork = SqlUnitOfWork();
        Mock<IAuditService> audit = new();
        List<string> order = [];

        users
            .Setup(u => u.PatchAsync(
                TenantId,
                UserId,
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                true,
                ArchLucidRoles.Reader,
                ScimResolvedRoleOrigin.ScimGroups,
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Callback(() => order.Add("patch"))
            .Returns(Task.CompletedTask);

        audit
            .Setup(a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.RoleOverriddenByScim),
                unitOfWork.Object,
                It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("audit"))
            .Returns(Task.CompletedTask);

        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        unitOfWork
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("commit"))
            .Returns(Task.CompletedTask);

        ScimUserService sut = CreateSut(users.Object, audit.Object, Factory(unitOfWork));

        await sut.PatchAsync(TenantId, UserId, DisplayNamePatch(), CancellationToken.None);

        order.Should().Equal("patch", "audit", "commit");
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PatchAsync_WhenSqlRoleOverrideAuditFails_RollsBackAndCompensatesSeat()
    {
        ScimUserRecord existing = User(active: false, role: ArchLucidRoles.Admin, ScimResolvedRoleOrigin.Manual);
        Mock<IScimUserRepository> users = UsersReturning(existing);
        Mock<ITenantRepository> tenants = new();
        Mock<IArchLucidUnitOfWork> unitOfWork = SqlUnitOfWork();
        Mock<IAuditService> audit = new();

        tenants
            .Setup(t => t.TryIncrementEnterpriseScimSeatAsync(TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        tenants
            .Setup(t => t.DecrementEnterpriseScimSeatAsync(TenantId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        users
            .Setup(u => u.PatchAsync(
                TenantId,
                UserId,
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                true,
                ArchLucidRoles.Reader,
                ScimResolvedRoleOrigin.ScimGroups,
                It.IsAny<CancellationToken>(),
                unitOfWork.Object.Connection,
                unitOfWork.Object.Transaction))
            .Returns(Task.CompletedTask);

        audit
            .Setup(a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.RoleOverriddenByScim),
                unitOfWork.Object,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit write failed"));

        ScimUserService sut = CreateSut(users.Object, audit.Object, Factory(unitOfWork), tenants.Object);

        Func<Task> act = () => sut.PatchAsync(TenantId, UserId, ActivatePatch(), CancellationToken.None);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        tenants.Verify(t => t.DecrementEnterpriseScimSeatAsync(TenantId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PatchAsync_WhenInMemoryCommitFailsAfterUserWrite_DoesNotCompensateSeat()
    {
        ScimUserRecord existing = User(active: false, role: ArchLucidRoles.Admin, ScimResolvedRoleOrigin.Manual);
        Mock<IScimUserRepository> users = UsersReturning(existing);
        Mock<ITenantRepository> tenants = new();
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        Mock<IAuditService> audit = new();

        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("commit failed"));
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);

        tenants
            .Setup(t => t.TryIncrementEnterpriseScimSeatAsync(TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        users
            .Setup(u => u.PatchAsync(
                TenantId,
                UserId,
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                true,
                ArchLucidRoles.Reader,
                ScimResolvedRoleOrigin.ScimGroups,
                It.IsAny<CancellationToken>(),
                null,
                null))
            .Returns(Task.CompletedTask);

        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        ScimUserService sut = CreateSut(users.Object, audit.Object, Factory(unitOfWork), tenants.Object);

        await sut.PatchAsync(TenantId, UserId, ActivatePatch(), CancellationToken.None);

        tenants.Verify(t => t.DecrementEnterpriseScimSeatAsync(TenantId, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PatchAsync_WhenInMemoryAuditFailsAfterCommit_DoesNotCompensateSeat()
    {
        ScimUserRecord existing = User(active: false, role: ArchLucidRoles.Admin, ScimResolvedRoleOrigin.Manual);
        Mock<IScimUserRepository> users = UsersReturning(existing);
        Mock<ITenantRepository> tenants = new();
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        Mock<IAuditService> audit = new();

        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);

        tenants
            .Setup(t => t.TryIncrementEnterpriseScimSeatAsync(TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        users
            .Setup(u => u.PatchAsync(
                TenantId,
                UserId,
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                true,
                ArchLucidRoles.Reader,
                ScimResolvedRoleOrigin.ScimGroups,
                It.IsAny<CancellationToken>(),
                null,
                null))
            .Returns(Task.CompletedTask);

        audit
            .Setup(a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.RoleOverriddenByScim),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit write failed"));

        ScimUserService sut = CreateSut(users.Object, audit.Object, Factory(unitOfWork), tenants.Object);

        Func<Task> act = () => sut.PatchAsync(TenantId, UserId, ActivatePatch(), CancellationToken.None);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
        tenants.Verify(t => t.TryIncrementEnterpriseScimSeatAsync(TenantId, It.IsAny<CancellationToken>()), Times.Once);
        tenants.Verify(t => t.DecrementEnterpriseScimSeatAsync(TenantId, It.IsAny<CancellationToken>()), Times.Never);
        tenants.Verify(t => t.DecrementEnterpriseScimSeatAsync(TenantId, It.IsAny<CancellationToken>()), Times.Never);
    }

    private static ScimUserRecord User(bool active, string role, ScimResolvedRoleOrigin origin)
    {
        return new ScimUserRecord
        {
            Id = UserId,
            TenantId = TenantId,
            ExternalId = "ext-1",
            UserName = "ada@example.com",
            DisplayName = "Ada",
            Active = active,
            ResolvedRole = role,
            ResolvedRoleOrigin = origin,
            CreatedUtc = DateTimeOffset.UnixEpoch,
            UpdatedUtc = DateTimeOffset.UnixEpoch
        };
    }

    private static Mock<IScimUserRepository> UsersReturning(ScimUserRecord existing)
    {
        Mock<IScimUserRepository> users = new();
        users.Setup(u => u.GetByIdAsync(TenantId, UserId, It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        users.Setup(u => u.GetByExternalIdAsync(TenantId, existing.ExternalId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ScimUserRecord?)null);
        users.Setup(u => u.GetByUserNameAsync(TenantId, existing.UserName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        users.Setup(u => u.ListGroupKeysForUserAsync(TenantId, UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<(string DisplayName, string ExternalId)> { ("Readers", "archlucid:readers") });

        return users;
    }

    private static Mock<IArchLucidUnitOfWork> SqlUnitOfWork()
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

    private static IArchLucidUnitOfWorkFactory Factory(Mock<IArchLucidUnitOfWork> unitOfWork)
    {
        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        return factory.Object;
    }

    private static ScimUserService CreateSut(
        IScimUserRepository users,
        IAuditService audit,
        IArchLucidUnitOfWorkFactory factory,
        ITenantRepository? tenants = null)
    {
        return new ScimUserService(
            users,
            tenants ?? Mock.Of<ITenantRepository>(),
            new GroupToRoleMapper(Options.Create(new ScimOptions())),
            audit,
            NullLogger<ScimUserService>.Instance,
            factory);
    }

    private static readonly JsonDocument DisplayNamePatchDocument = JsonDocument.Parse(
        """
        {
          "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
          "Operations": [{ "op": "replace", "path": "displayName", "value": "Ada Lovelace" }]
        }
        """);

    private static readonly JsonDocument ActivatePatchDocument = JsonDocument.Parse(
        """
        {
          "schemas": ["urn:ietf:params:scim:api:messages:2.0:PatchOp"],
          "Operations": [{ "op": "replace", "path": "active", "value": true }]
        }
        """);

    private static JsonElement DisplayNamePatch() => DisplayNamePatchDocument.RootElement;

    private static JsonElement ActivatePatch() => ActivatePatchDocument.RootElement;
}
