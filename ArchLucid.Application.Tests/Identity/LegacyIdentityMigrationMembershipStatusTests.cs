using ArchLucid.Application.Identity;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Identity;

using Moq;

namespace ArchLucid.Application.Tests.Identity;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class LegacyIdentityMigrationMembershipStatusTests
{
    [Theory]
    [InlineData(false, WorkspaceMembershipStatus.Suspended)]
    [InlineData(true, WorkspaceMembershipStatus.Active)]
    public async Task Project_memberships_preserve_the_source_user_status(
        bool active, WorkspaceMembershipStatus expectedStatus)
    {
        Guid tenantId = Guid.NewGuid();
        Guid scimUserId = Guid.NewGuid();
        Guid userId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Mock<ILegacyPlatformIdentityMigrationSource> source = new();
        source.Setup(s => s.ListScimUsersAsync(CancellationToken.None)).ReturnsAsync(
            new[] { new LegacyScimUserMigrationRow
                {
                    ScimUserId = scimUserId, TenantId = tenantId, PlatformUserId = userId, Active = active,
                } });
        source.Setup(s => s.ListTrialIdentityUsersAsync(CancellationToken.None))
            .ReturnsAsync(Array.Empty<LegacyTrialIdentityMigrationRow>());
        source.Setup(s => s.ListProjectRoleAssignmentsAsync(CancellationToken.None)).ReturnsAsync(
            new[] { new LegacyProjectRoleAssignmentMigrationRow
                {
                    ScimUserId = scimUserId, TenantId = tenantId, WorkspaceId = workspaceId, Role = "Operator",
                } });
        Mock<IWorkspaceMembershipRepository> memberships = new();
        memberships.Setup(m => m.ListByUserAndTenantAsync(userId, tenantId, CancellationToken.None))
            .ReturnsAsync(Array.Empty<WorkspaceMembershipRecord>());
        Mock<IIdentityMigrationReviewRepository> reviews = new();
        reviews.Setup(r => r.ListUnresolvedAsync(CancellationToken.None))
            .ReturnsAsync(Array.Empty<IdentityMigrationReviewItemRecord>());
        LegacyPlatformIdentityMigrationService sut = new(
            source.Object, Mock.Of<IPlatformIdentityService>(), memberships.Object, reviews.Object, TimeProvider.System);

        IdentityMigrationReport result = await sut.MigrateAsync(CancellationToken.None);

        Assert.Equal(1, result.WorkspaceMembershipsCreated);
        memberships.Verify(m => m.UpsertAsync(
            It.Is<WorkspaceMembershipInsert>(insert => insert.UserId == userId
                && insert.TenantId == tenantId && insert.WorkspaceId == workspaceId
                && insert.Role == ArchLucidRoles.Operator && insert.Status == expectedStatus),
            It.IsAny<DateTimeOffset>(), CancellationToken.None), Times.Once());
    }
}
