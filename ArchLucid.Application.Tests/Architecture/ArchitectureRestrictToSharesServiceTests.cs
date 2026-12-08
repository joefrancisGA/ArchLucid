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

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class ArchitectureRestrictToSharesServiceTests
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
    public async Task SetAsync_enable_without_confirm_returns_confirmation_required()
    {
        Mock<IArchitectureIdentityRepository> identities = CreateIdentityMock();
        Mock<IArchitectureShareRepository> shares = new();

        ArchitectureRestrictToSharesService sut = CreateSut(identities.Object, shares.Object);

        ArchitectureRestrictToSharesSetResult result = await sut.SetAsync(
            Scope,
            ArchitectureId,
            restrictToShares: true,
            confirmOptIn: false,
            ActorUserId,
            "jwt:actor",
            CancellationToken.None);

        result.Status.Should().Be(ArchitectureRestrictToSharesSetStatus.ConfirmationRequired);
        shares.Verify(
            repository => repository.UpsertAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<ArchitectureShareRecord>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<IDbConnection?>(),
                It.IsAny<IDbTransaction?>()),
            Times.Never);
    }

    [Fact]
    public async Task SetAsync_enable_with_empty_share_list_bootstraps_actor_admin()
    {
        Mock<IArchitectureIdentityRepository> identities = CreateIdentityMock();
        Mock<IArchitectureShareRepository> shares = new();

        shares
            .Setup(repository => repository.CountByArchitectureIdAsync(Scope, ArchitectureId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        shares
            .Setup(repository => repository.UpsertAsync(
                Scope,
                It.IsAny<ArchitectureShareRecord>(),
                It.IsAny<CancellationToken>(),
                null,
                null))
            .Returns(Task.CompletedTask);

        identities
            .Setup(repository => repository.TrySetRestrictToSharesAsync(
                Scope,
                ArchitectureId,
                true,
                It.IsAny<CancellationToken>(),
                null,
                null))
            .ReturnsAsync(true);

        ArchitectureRestrictToSharesService sut = CreateSut(identities.Object, shares.Object);

        ArchitectureRestrictToSharesSetResult result = await sut.SetAsync(
            Scope,
            ArchitectureId,
            restrictToShares: true,
            confirmOptIn: true,
            ActorUserId,
            "jwt:actor",
            CancellationToken.None);

        result.Status.Should().Be(ArchitectureRestrictToSharesSetStatus.Success);
        result.Response!.RestrictToShares.Should().BeTrue();
        result.Response.ActorAdminShareInserted.Should().BeTrue();

        shares.Verify(
            repository => repository.UpsertAsync(
                Scope,
                It.Is<ArchitectureShareRecord>(share =>
                    share.Role == ArchitectureShareRoles.Admin
                    && share.ActorOid == ArchitectureSharePlatformUserActorOid.FromUserId(ActorUserId)),
                It.IsAny<CancellationToken>(),
                null,
                null),
            Times.Once);
    }

    [Fact]
    public async Task SetAsync_enable_with_existing_shares_does_not_promise_new_admin_access()
    {
        Mock<IArchitectureIdentityRepository> identities = CreateIdentityMock();
        Mock<IArchitectureShareRepository> shares = new();
        shares
            .Setup(repository => repository.CountByArchitectureIdAsync(Scope, ArchitectureId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        identities
            .Setup(repository => repository.TrySetRestrictToSharesAsync(
                Scope, ArchitectureId, true, It.IsAny<CancellationToken>(), null, null))
            .ReturnsAsync(true);

        ArchitectureRestrictToSharesService sut = CreateSut(identities.Object, shares.Object);

        ArchitectureRestrictToSharesSetResult result = await sut.SetAsync(
            Scope, ArchitectureId, restrictToShares: true, confirmOptIn: true, ActorUserId, "jwt:actor");

        result.Status.Should().Be(ArchitectureRestrictToSharesSetStatus.Success);
        result.Response!.ActorAdminShareInserted.Should().BeFalse();
        result.Response.ConfirmationCopy.Should().Contain("If the share list is empty");
        result.Response.ConfirmationCopy.Should().Contain("check your existing share role");
        shares.Verify(
            repository => repository.UpsertAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<ArchitectureShareRecord>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<IDbConnection?>(),
                It.IsAny<IDbTransaction?>()),
            Times.Never);
    }

    [Fact]
    public async Task SetAsync_disable_returns_workspace_visible_without_share_bootstrap()
    {
        Mock<IArchitectureIdentityRepository> identities = CreateIdentityMock();
        Mock<IArchitectureShareRepository> shares = new();

        identities
            .Setup(repository => repository.TrySetRestrictToSharesAsync(
                Scope,
                ArchitectureId,
                false,
                It.IsAny<CancellationToken>(),
                null,
                null))
            .ReturnsAsync(true);

        ArchitectureRestrictToSharesService sut = CreateSut(identities.Object, shares.Object);

        ArchitectureRestrictToSharesSetResult result = await sut.SetAsync(
            Scope,
            ArchitectureId,
            restrictToShares: false,
            confirmOptIn: false,
            Guid.Empty,
            "jwt:actor",
            CancellationToken.None);

        result.Status.Should().Be(ArchitectureRestrictToSharesSetStatus.Success);
        result.Response!.RestrictToShares.Should().BeFalse();
        result.Response.ActorAdminShareInserted.Should().BeFalse();
    }

    private static ArchitectureRestrictToSharesService CreateSut(
        IArchitectureIdentityRepository identities,
        IArchitectureShareRepository shares)
    {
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
            .Returns(Task.CompletedTask);

        ArchitectureShareAuditSupport auditSupport = new(
            audit.Object,
            NullLogger<ArchitectureShareAuditSupport>.Instance);

        return new ArchitectureRestrictToSharesService(
            identities,
            shares,
            factory.Object,
            auditSupport,
            NullLogger<ArchitectureRestrictToSharesService>.Instance);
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
