using System.Security.Claims;
using ArchLucid.Api.Security;
using ArchLucid.Core.Scoping;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Moq;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class CentralAuthorizationDecisionsTests
{
    private static readonly Guid Tenant = Guid.NewGuid();
    private static readonly Guid Workspace = Guid.NewGuid();
    private static readonly Guid Project = Guid.NewGuid();
    private static readonly Guid Run = Guid.NewGuid();
    private static ClaimsPrincipal Principal() =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "operator")], "test"));

    private static (CentralAuthorizationDecisions Service,
        Mock<IEvidenceEntitlementAuthority> Entitlements,
        Mock<IAuthorizationService> Policy) Build(bool allowed = true)
    {
        Mock<IScopeContextProvider> scope = new();
        scope.Setup(s => s.GetCurrentScope()).Returns(new ScopeContext
            { TenantId = Tenant, WorkspaceId = Workspace, ProjectId = Project });
        Mock<IEvidenceEntitlementAuthority> entitlements = new();
        entitlements.Setup(e => e.HasCurrentReadEntitlementAsync(
            It.IsAny<ClaimsPrincipal>(), It.IsAny<EvidenceReadResource>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(allowed);
        Mock<IAuthorizationService> policy = new();
        policy.Setup(p => p.AuthorizeAsync(
            It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<string>()))
            .ReturnsAsync(AuthorizationResult.Success());
        Mock<ICentralAuthorizationAudit> audit = new();
        audit.Setup(a => a.WriteAsync(
            It.IsAny<CentralAuthorizationAuditRecord>(),
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        return (new CentralAuthorizationDecisions(scope.Object, entitlements.Object, policy.Object, audit.Object, TimeProvider.System, new DenyUnconfiguredRemediationApproval()),
            entitlements, policy);
    }

    private static CentralAuthorizationRequest Request(string action = "evidence.read") =>
        new(action, Tenant, Workspace, Project, Run);

    [Fact]
    public async Task Authorized_resource_is_allowed()
    {
        var (service, entitlements, policy) = Build();
        ClaimsPrincipal principal = Principal();
        using CancellationTokenSource cancellation = new();
        EvidenceReadResource expected = new(Tenant, Workspace, Project, Run);
        (await service.DecideAsync(principal, Request(), cancellation.Token)).Allowed.Should().BeTrue();
        entitlements.Verify(e => e.HasCurrentReadEntitlementAsync(
            principal, expected, cancellation.Token), Times.Once);
        policy.Verify(p => p.AuthorizeAsync(principal, expected,
            ArchLucid.Core.Authorization.ArchLucidPolicies.ReadAuthority), Times.Once);
        entitlements.VerifyNoOtherCalls();
        policy.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Unknown_action_fails_before_entitlement()
    {
        var (service, entitlement, _) = Build();
        (await service.DecideAsync(Principal(), Request("remediation.execute"))).Allowed.Should().BeFalse();
        entitlement.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Foreign_scope_fails_before_entitlement()
    {
        Mock<IScopeContextProvider> scope = new();
        scope.Setup(s => s.GetCurrentScope()).Returns(new ScopeContext
            { TenantId = Tenant, WorkspaceId = Workspace, ProjectId = Project });
        Mock<IEvidenceEntitlementAuthority> entitlement = new(MockBehavior.Strict);
        Mock<IAuthorizationService> policy = new(MockBehavior.Strict);
        Mock<ICentralAuthorizationAudit> audit = new();
        audit.Setup(a => a.WriteAsync(
            It.IsAny<CentralAuthorizationAuditRecord>(),
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        CentralAuthorizationDecisions service = new(
            scope.Object, entitlement.Object, policy.Object, audit.Object, TimeProvider.System,
            new DenyUnconfiguredRemediationApproval());
        Guid foreignTenant = Guid.NewGuid();

        CentralAuthorizationDecision decision = await service.DecideAsync(
            Principal(),
            new CentralAuthorizationRequest("evidence.read", foreignTenant, Workspace, Project, Run));

        decision.Allowed.Should().BeFalse();
        decision.Reason.Should().Be("scope_mismatch");
        audit.Verify(a => a.WriteAsync(
            It.Is<CentralAuthorizationAuditRecord>(r =>
                !r.Allowed
                && r.Reason == "scope_mismatch"
                && r.TenantId == foreignTenant
                && r.ResourceId == Run),
            It.IsAny<CancellationToken>()), Times.Once);
        entitlement.VerifyNoOtherCalls();
        policy.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Revoked_entitlement_denied_before_policy()
    {
        Mock<IScopeContextProvider> scope = new();
        scope.Setup(s => s.GetCurrentScope()).Returns(new ScopeContext
            { TenantId = Tenant, WorkspaceId = Workspace, ProjectId = Project });
        Mock<IEvidenceEntitlementAuthority> entitlements = new();
        entitlements.Setup(e => e.HasCurrentReadEntitlementAsync(
            It.IsAny<ClaimsPrincipal>(), It.IsAny<EvidenceReadResource>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(false);
        Mock<IAuthorizationService> policy = new(MockBehavior.Strict);
        Mock<ICentralAuthorizationAudit> audit = new();
        audit.Setup(a => a.WriteAsync(
            It.IsAny<CentralAuthorizationAuditRecord>(),
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        CentralAuthorizationDecisions service = new(
            scope.Object, entitlements.Object, policy.Object, audit.Object, TimeProvider.System,
            new DenyUnconfiguredRemediationApproval());

        CentralAuthorizationDecision decision = await service.DecideAsync(Principal(), Request());

        decision.Allowed.Should().BeFalse();
        decision.Reason.Should().Be("resource_entitlement_missing");
        audit.Verify(a => a.WriteAsync(
            It.Is<CentralAuthorizationAuditRecord>(r =>
                !r.Allowed && r.Reason == "resource_entitlement_missing"),
            It.IsAny<CancellationToken>()), Times.Once);
        policy.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Previously_allowed_resource_is_denied_after_entitlement_revocation()
    {
        var (service, entitlements, policy) = Build();
        ClaimsPrincipal principal = Principal();
        CentralAuthorizationRequest request = Request();
        (await service.DecideAsync(principal, request)).Allowed.Should().BeTrue();

        entitlements.Setup(e => e.HasCurrentReadEntitlementAsync(
            principal, new EvidenceReadResource(Tenant, Workspace, Project, Run),
            It.IsAny<CancellationToken>())).ReturnsAsync(false);
        CentralAuthorizationDecision denied = await service.DecideAsync(principal, request);

        denied.Allowed.Should().BeFalse();
        denied.Reason.Should().Be("resource_entitlement_missing");
        entitlements.Verify(e => e.HasCurrentReadEntitlementAsync(principal,
            new EvidenceReadResource(Tenant, Workspace, Project, Run),
            It.IsAny<CancellationToken>()), Times.Exactly(2));
        policy.Verify(p => p.AuthorizeAsync(principal, It.IsAny<object>(),
            It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task Entitlement_outage_fails_closed()
    {
        var (service, entitlement, _) = Build();
        entitlement.Setup(e => e.HasCurrentReadEntitlementAsync(
            It.IsAny<ClaimsPrincipal>(), It.IsAny<EvidenceReadResource>(),
            It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        (await service.DecideAsync(Principal(), Request())).Allowed.Should().BeFalse();
    }

    [Fact]
    public async Task Unauthenticated_principal_denied_invalid_identity_action_or_resource()
    {
        Mock<IScopeContextProvider> scope = new();
        scope.Setup(s => s.GetCurrentScope()).Returns(new ScopeContext
            { TenantId = Tenant, WorkspaceId = Workspace, ProjectId = Project });
        Mock<IEvidenceEntitlementAuthority> entitlements = new(MockBehavior.Strict);
        Mock<IAuthorizationService> policy = new(MockBehavior.Strict);
        Mock<ICentralAuthorizationAudit> audit = new();
        audit.Setup(a => a.WriteAsync(
            It.IsAny<CentralAuthorizationAuditRecord>(),
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        CentralAuthorizationDecisions service = new(
            scope.Object, entitlements.Object, policy.Object, audit.Object, TimeProvider.System,
            new DenyUnconfiguredRemediationApproval());
        ClaimsPrincipal anonymous = new(new ClaimsIdentity());

        CentralAuthorizationDecision decision = await service.DecideAsync(anonymous, Request());

        decision.Allowed.Should().BeFalse();
        decision.Reason.Should().Be("invalid_identity_action_or_resource");
        audit.Verify(a => a.WriteAsync(
            It.Is<CentralAuthorizationAuditRecord>(r => !r.Allowed && r.Reason == "invalid_identity_action_or_resource"),
            It.IsAny<CancellationToken>()), Times.Once);
        entitlements.VerifyNoOtherCalls();
        policy.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Empty_resource_id_denied_before_entitlement()
    {
        var (service, entitlements, policy) = Build();
        CentralAuthorizationRequest request = new("evidence.read", Tenant, Workspace, Project, Guid.Empty);

        CentralAuthorizationDecision decision = await service.DecideAsync(Principal(), request);

        decision.Allowed.Should().BeFalse();
        decision.Reason.Should().Be("invalid_identity_action_or_resource");
        entitlements.VerifyNoOtherCalls();
        policy.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Evidence_read_denied_not_authorized_when_read_policy_fails()
    {
        var (service, entitlements, policy) = Build();
        policy.Setup(p => p.AuthorizeAsync(
                It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<string>()))
            .ReturnsAsync(AuthorizationResult.Failed());

        CentralAuthorizationDecision decision = await service.DecideAsync(Principal(), Request());

        decision.Allowed.Should().BeFalse();
        decision.Reason.Should().Be("not_authorized");
        entitlements.Verify(e => e.HasCurrentReadEntitlementAsync(
            It.IsAny<ClaimsPrincipal>(), It.IsAny<EvidenceReadResource>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Remediation_plan_allowed_when_approved_and_execute_policy_succeeds()
    {
        Mock<IScopeContextProvider> scope = new();
        scope.Setup(s => s.GetCurrentScope()).Returns(new ScopeContext
            { TenantId = Tenant, WorkspaceId = Workspace, ProjectId = Project });
        Mock<IEvidenceEntitlementAuthority> entitlements = new(MockBehavior.Strict);
        Mock<IAuthorizationService> policy = new();
        policy.Setup(p => p.AuthorizeAsync(
                It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(),
                ArchLucid.Core.Authorization.ArchLucidPolicies.ExecuteAuthority))
            .ReturnsAsync(AuthorizationResult.Success());
        Mock<ICentralAuthorizationAudit> audit = new();
        audit.Setup(a => a.WriteAsync(
            It.IsAny<CentralAuthorizationAuditRecord>(),
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        Mock<IRemediationApprovalAuthority> approvals = new();
        approvals.Setup(a => a.IsApprovedAsync(
                It.IsAny<ClaimsPrincipal>(), It.IsAny<CentralAuthorizationRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        CentralAuthorizationDecisions service = new(
            scope.Object,
            entitlements.Object,
            policy.Object,
            audit.Object,
            TimeProvider.System,
            approvals.Object);

        CentralAuthorizationDecision decision =
            await service.DecideAsync(Principal(), Request("remediation.plan"));

        decision.Allowed.Should().BeTrue();
        decision.Reason.Should().Be("authorized");
        entitlements.VerifyNoOtherCalls();
        policy.Verify(p => p.AuthorizeAsync(
            It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(),
            ArchLucid.Core.Authorization.ArchLucidPolicies.ExecuteAuthority), Times.Once);
    }
}
