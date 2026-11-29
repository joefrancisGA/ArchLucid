using ArchLucid.Application.Identity;
using ArchLucid.Core.Admin;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Identity;
using ArchLucid.Core.Tenancy;

using Moq;

namespace ArchLucid.Application.Tests.Identity;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class PostAuthInvitationProjectScopeTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Invitation_session_stays_with_the_accepted_workspace(
        bool existingMembership, bool legacyInvitation)
    {
        Guid tenantId = Guid.NewGuid();
        Guid userId = Guid.NewGuid();
        Guid firstWorkspaceId = Guid.NewGuid();
        Guid firstProjectId = Guid.NewGuid();
        Guid invitedWorkspaceId = legacyInvitation ? firstWorkspaceId : Guid.NewGuid();
        Guid invitedProjectId = legacyInvitation ? firstProjectId : Guid.NewGuid();
        UserInvitationRecord invitation = new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            WorkspaceId = legacyInvitation ? Guid.Empty : invitedWorkspaceId,
            Email = "member@example.test",
            AppRole = ArchLucidRoles.Reader,
            ExpiresUtc = DateTimeOffset.UtcNow.AddDays(1),
        };

        Mock<IUserInvitationRepository> invitations = new();
        invitations.Setup(r => r.ListPendingByNormalizedEmailAsync(invitation.Email, CancellationToken.None))
            .ReturnsAsync(new[] { invitation });
        invitations.Setup(r => r.MarkAcceptedAsync(invitation.Id, It.IsAny<DateTimeOffset>(), CancellationToken.None))
            .ReturnsAsync(true);
        Mock<IWorkspaceMembershipRepository> memberships = new();
        memberships.Setup(r => r.ListByUserIdAsync(userId, CancellationToken.None)).ReturnsAsync(
            existingMembership
                ? new[] { new WorkspaceMembershipRecord
                    {
                        TenantId = tenantId,
                        WorkspaceId = invitedWorkspaceId,
                        UserId = userId,
                        Status = WorkspaceMembershipStatus.Active,
                        Role = ArchLucidRoles.Operator,
                    } }
                : Array.Empty<WorkspaceMembershipRecord>());
        Mock<ITenantRepository> tenants = new();
        tenants.Setup(r => r.GetFirstWorkspaceAsync(tenantId, CancellationToken.None)).ReturnsAsync(
            new TenantWorkspaceLink { WorkspaceId = firstWorkspaceId, DefaultProjectId = firstProjectId });
        IReadOnlyList<TenantWorkspaceListItem> workspaceRows = legacyInvitation
            ? []
            :
            [
                new() { TenantId = tenantId, WorkspaceId = firstWorkspaceId, DefaultProjectId = firstProjectId },
                new() { TenantId = tenantId, WorkspaceId = invitedWorkspaceId, DefaultProjectId = invitedProjectId },
            ];
        tenants.Setup(r => r.ListWorkspacesAsync(tenantId, CancellationToken.None)).ReturnsAsync(workspaceRows);
        PostAuthInvitationBootstrapService sut = new(
            memberships.Object, invitations.Object, Mock.Of<IUserInvitationFlowService>(), tenants.Object,
            Mock.Of<IAuditService>(), TimeProvider.System);

        PostAuthBootstrapSessionResult? result = await sut.AcceptInvitationAsync(
            userId, invitation.Email, new PostAuthAcceptInvitationRequest { InvitationId = invitation.Id },
            safeReturnPath: null, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(tenantId, result.TenantId);
        Assert.Equal(invitedWorkspaceId, result.WorkspaceId);
        Assert.Equal(invitedProjectId, result.ProjectId);
        Assert.Equal(existingMembership ? ArchLucidRoles.Operator : ArchLucidRoles.Reader, result.Role);
        memberships.Verify(r => r.UpsertAsync(
                It.IsAny<WorkspaceMembershipInsert>(), It.IsAny<DateTimeOffset>(), CancellationToken.None),
            existingMembership ? Times.Never() : Times.Once());
    }
}
