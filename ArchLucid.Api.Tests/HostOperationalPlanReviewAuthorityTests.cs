using System.Security.Claims;

using ArchLucid.Api.Security;
using ArchLucid.Application.Common;
using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

using Moq;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class HostOperationalPlanReviewAuthorityTests
{
    [Theory]
    [InlineData("no-provider")]
    [InlineData("anonymous")]
    [InlineData("actor-mismatch")]
    [InlineData("wrong-project")]
    [InlineData("wrong-tenant")]
    [InlineData("denied-policy")]
    [InlineData("emergency-without-incident")]
    public async Task Operational_plan_review_rejects_untrusted_context_before_loading_plan(string defect)
    {
        var f = new Fixture(defect == "anonymous", defect == "denied-policy");
        if (defect == "wrong-project")
            f.Scope.ProjectId = Guid.NewGuid();
        if (defect == "wrong-tenant")
            f.Scope.TenantId = Guid.NewGuid();
        var sut = f.Make(defect == "no-provider" ? null : f.Source.Object);
        var result = await sut.ResolveAsync(f.Project, f.PlanId,
            defect == "actor-mismatch" ? "forged-reviewer" : "reviewer",
            defect == "emergency-without-incident" ? OperationalPlanReviewIntent.EmergencyApprove : OperationalPlanReviewIntent.Approve,
            null, CancellationToken.None);
        Assert.Null(result);
        f.Source.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Operational_plan_review_requires_host_policy_and_independent_incident_authority()
    {
        var f = new Fixture();
        var emergency = new EmergencyOperationalReview("incident-99", new string('A', 64));
        using CancellationTokenSource cancel = new();
        f.Source.Setup(x => x.ReadForActorAsync(f.Project, f.PlanId, "reviewer",
            OperationalPlanReviewIntent.EmergencyApprove, emergency, cancel.Token)).ReturnsAsync((AuthorizedOperationalPlan?)null);
        var auth = f.Make(f.Source.Object);

        Assert.Null(await auth.ResolveAsync(f.Project, f.PlanId, "reviewer", OperationalPlanReviewIntent.EmergencyApprove,
            emergency, cancel.Token));
        f.Policy.Verify(x => x.AuthorizeAsync(f.Http.HttpContext!.User,
            new EvidenceReadResource(f.Project.TenantId, f.Project.WorkspaceId, f.Project.ProjectId, f.PlanId),
            ArchLucidPolicies.ExecuteAuthority), Times.Once);
        f.Source.Verify(x => x.ReadForActorAsync(f.Project, f.PlanId, "reviewer", OperationalPlanReviewIntent.EmergencyApprove,
            emergency, cancel.Token), Times.Once);
    }

    private sealed class Fixture
    {
        internal ProjectScopeKey Project { get; } = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        internal Guid PlanId { get; } = Guid.NewGuid();
        internal HttpContextAccessor Http { get; } = new();
        internal ScopeContext Scope { get; }
        internal Mock<IAuthorizationService> Policy { get; } = new(MockBehavior.Strict);
        internal Mock<IReviewedOperationalPlanSource> Source { get; } = new(MockBehavior.Strict);
        private readonly Mock<IScopeContextProvider> scopes = new(MockBehavior.Strict);
        private readonly Mock<IActorContext> actors = new(MockBehavior.Strict);

        internal Fixture(bool anonymous = false, bool deny = false)
        {
            Scope = new() { TenantId = Project.TenantId, WorkspaceId = Project.WorkspaceId, ProjectId = Project.ProjectId };
            Http.HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "reviewer")], anonymous ? null : "tests")),
            };
            scopes.Setup(x => x.GetCurrentScope()).Returns(Scope);
            actors.Setup(x => x.GetActorId()).Returns("reviewer");
            Policy.Setup(x => x.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), ArchLucidPolicies.ExecuteAuthority))
                .ReturnsAsync(deny ? AuthorizationResult.Failed() : AuthorizationResult.Success());
        }

        internal HostOperationalPlanReviewAuthority Make(IReviewedOperationalPlanSource? source) =>
            new(Http, scopes.Object, actors.Object, Policy.Object, source);
    }
}
