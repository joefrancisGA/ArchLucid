using ArchLucid.Application.Admin;
using ArchLucid.Application.Notifications.Email;
using ArchLucid.Contracts.Admin;
using ArchLucid.Core.Admin;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scim;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;

using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using Moq;

namespace ArchLucid.Application.Tests.Admin;

[Trait("Category", "Unit")]
public sealed class UserInvitationExpiryDisplayTests
{
    [Theory]
    [InlineData(1L, UserInvitationStatus.Pending, "Pending")]
    [InlineData(0L, UserInvitationStatus.Pending, "Expired")]
    [InlineData(-1L, UserInvitationStatus.Pending, "Expired")]
    [InlineData(0L, UserInvitationStatus.Accepted, "Accepted")]
    public async Task ListAsync_agrees_with_the_invitation_expiration_boundary(
        long ticksUntilExpiry,
        UserInvitationStatus status,
        string expectedStatus)
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 11, 29, 0, 0, 0, TimeSpan.Zero));
        DateTimeOffset expiresUtc = clock.GetUtcNow().AddTicks(ticksUntilExpiry);
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid() };
        Mock<IUserInvitationRepository> invitations = new(MockBehavior.Strict);
        invitations.Setup(repo => repo.ListByTenantAsync(scope.TenantId, CancellationToken.None))
            .ReturnsAsync(
            [
                new UserInvitationRecord
                {
                    TenantId = scope.TenantId,
                    WorkspaceId = scope.WorkspaceId,
                    Status = status,
                    ExpiresUtc = expiresUtc
                }
            ]);
        Mock<ITenantRepository> tenants = new(MockBehavior.Strict);
        tenants.Setup(repo => repo.GetByIdAsync(scope.TenantId, CancellationToken.None))
            .ReturnsAsync((TenantRecord?)null);
        UserInvitationAdminService service = new(
            invitations.Object,
            Mock.Of<IScimUserRepository>(),
            tenants.Object,
            Mock.Of<IUserInvitationEmailNotifier>(),
            Mock.Of<IOptionsMonitor<EmailNotificationOptions>>(),
            clock);

        UserInvitationResponse row = Assert.Single(await service.ListAsync(scope, CancellationToken.None));

        Assert.Equal(expectedStatus, row.Status);
        Assert.Equal(expiresUtc, row.ExpiresUtc);
        Assert.Null(row.InvitationToken);
    }
}
