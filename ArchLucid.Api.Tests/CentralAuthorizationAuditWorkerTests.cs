using System.Security.Claims;
using ArchLucid.Api.Security;
using ArchLucid.Core.Scoping;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Moq;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class CentralAuthorizationAuditWorkerTests
{
    [Fact]
    public async Task Audit_failure_must_not_allow_access()
    {
        Guid tenant = Guid.NewGuid(), workspace = Guid.NewGuid(),
            project = Guid.NewGuid(), resource = Guid.NewGuid();
        Mock<IScopeContextProvider> scopes = new();
        scopes.Setup(x => x.GetCurrentScope()).Returns(new ScopeContext
            { TenantId = tenant, WorkspaceId = workspace, ProjectId = project });
        Mock<IEvidenceEntitlementAuthority> entitlements = new();
        entitlements.Setup(x => x.HasCurrentReadEntitlementAsync(
            It.IsAny<ClaimsPrincipal>(), It.IsAny<EvidenceReadResource>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);
        Mock<IAuthorizationService> policies = new();
        policies.Setup(x => x.AuthorizeAsync(
            It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<string>()))
            .ReturnsAsync(AuthorizationResult.Success());
        Mock<ICentralAuthorizationAudit> audit = new();
        audit.Setup(x => x.WriteAsync(
            It.IsAny<CentralAuthorizationAuditRecord>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit unavailable"));

        CentralAuthorizationDecisions service = new(
            scopes.Object, entitlements.Object, policies.Object, audit.Object, TimeProvider.System, new DenyUnconfiguredRemediationApproval());
        ClaimsPrincipal principal = new(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "operator")], "test"));
        CentralAuthorizationDecision decision = await service.DecideAsync(principal,
            new CentralAuthorizationRequest("evidence.read", tenant, workspace, project, resource));
        decision.Allowed.Should().BeFalse();
        decision.Reason.Should().Be("audit_unavailable");
    }

    [Fact]
    public async Task Entitlement_outage_records_scoped_denial_before_returning()
    {
        Guid tenant = Guid.NewGuid(), workspace = Guid.NewGuid(),
            project = Guid.NewGuid(), resource = Guid.NewGuid();
        Mock<IScopeContextProvider> scopes = new();
        scopes.Setup(x => x.GetCurrentScope()).Returns(new ScopeContext
            { TenantId = tenant, WorkspaceId = workspace, ProjectId = project });
        Mock<IEvidenceEntitlementAuthority> entitlements = new();
        entitlements.Setup(x => x.HasCurrentReadEntitlementAsync(
            It.IsAny<ClaimsPrincipal>(), It.IsAny<EvidenceReadResource>(),
            It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("SQL unavailable"));
        Mock<IAuthorizationService> policies = new(MockBehavior.Strict);
        Mock<ICentralAuthorizationAudit> audit = new(MockBehavior.Strict);
        audit.Setup(x => x.WriteAsync(It.Is<CentralAuthorizationAuditRecord>(record =>
            record.DecisionId != Guid.Empty && record.Action == "evidence.read" &&
            record.TenantId == tenant && record.WorkspaceId == workspace &&
            record.ProjectId == project && record.ResourceId == resource &&
            !record.Allowed && record.Reason == "authorization_unavailable"),
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        CentralAuthorizationDecisions service = new(scopes.Object, entitlements.Object,
            policies.Object, audit.Object, TimeProvider.System, new DenyUnconfiguredRemediationApproval());
        ClaimsPrincipal principal = new(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "operator")], "test"));
        CentralAuthorizationDecision result = await service.DecideAsync(principal,
            new CentralAuthorizationRequest("evidence.read", tenant, workspace, project, resource));
        result.Allowed.Should().BeFalse();
        audit.VerifyAll();
        policies.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Worker_without_trusted_identity_is_denied_before_policy()
    {
        Guid tenant = Guid.NewGuid(), workspace = Guid.NewGuid(),
            project = Guid.NewGuid(), resource = Guid.NewGuid();
        CentralAuthorizationRequest request = new("evidence.read", tenant, workspace, project, resource);
        Mock<ICentralAuthorizationDecisions> decisions = new(MockBehavior.Strict);
        Mock<ICentralAuthorizationAudit> audit = new(MockBehavior.Strict);
        audit.Setup(x => x.WriteAsync(It.Is<CentralAuthorizationAuditRecord>(record =>
            record.Action == request.Action &&
            record.TenantId == tenant && record.WorkspaceId == workspace &&
            record.ProjectId == project && record.ResourceId == resource &&
            !record.Allowed && record.Reason == "worker_identity_unavailable" &&
            record.CallerKind == WorkerAuthorizationAdapter.WorkerCallerKind),
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        WorkerAuthorizationAdapter adapter = new(
            new DenyUnconfiguredWorkerIdentity(), decisions.Object, audit.Object, TimeProvider.System);
        CentralAuthorizationDecision decision = await adapter.DecideAsync(request);
        decision.Allowed.Should().BeFalse();
        decision.Reason.Should().Be("worker_identity_unavailable");
        decisions.VerifyNoOtherCalls();
        audit.VerifyAll();
    }

    [Fact]
    public async Task Worker_with_unauthenticated_principal_is_denied_before_policy()
    {
        Guid tenant = Guid.NewGuid(), workspace = Guid.NewGuid(),
            project = Guid.NewGuid(), resource = Guid.NewGuid();
        CentralAuthorizationRequest request = new("evidence.read", tenant, workspace, project, resource);
        ClaimsPrincipal principal = new(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "worker")]));
        Mock<ITrustedWorkerIdentity> identity = new();
        identity.Setup(x => x.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(principal);
        Mock<ICentralAuthorizationDecisions> decisions = new(MockBehavior.Strict);
        Mock<ICentralAuthorizationAudit> audit = new(MockBehavior.Strict);
        audit.Setup(x => x.WriteAsync(It.Is<CentralAuthorizationAuditRecord>(record =>
            !record.Allowed && record.Reason == "worker_identity_unavailable" &&
            record.CallerKind == WorkerAuthorizationAdapter.WorkerCallerKind &&
            record.TenantId == tenant && record.ResourceId == resource),
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        CentralAuthorizationDecision result = await new WorkerAuthorizationAdapter(
            identity.Object, decisions.Object, audit.Object, TimeProvider.System).DecideAsync(request);

        result.Allowed.Should().BeFalse();
        result.Reason.Should().Be("worker_identity_unavailable");
        decisions.VerifyNoOtherCalls();
        audit.VerifyAll();
    }

    [Fact]
    public async Task Worker_identity_resolution_failure_journals_denial()
    {
        Guid tenant = Guid.NewGuid(), workspace = Guid.NewGuid(),
            project = Guid.NewGuid(), resource = Guid.NewGuid();
        CentralAuthorizationRequest request = new("evidence.read", tenant, workspace, project, resource);
        Mock<ITrustedWorkerIdentity> identity = new();
        identity.Setup(x => x.ResolveAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("identity provider unavailable"));
        Mock<ICentralAuthorizationDecisions> decisions = new(MockBehavior.Strict);
        Mock<ICentralAuthorizationAudit> audit = new(MockBehavior.Strict);
        audit.Setup(x => x.WriteAsync(It.Is<CentralAuthorizationAuditRecord>(record =>
            !record.Allowed && record.Reason == "worker_authorization_unavailable" &&
            record.CallerKind == WorkerAuthorizationAdapter.WorkerCallerKind &&
            record.TenantId == tenant && record.WorkspaceId == workspace &&
            record.ProjectId == project && record.ResourceId == resource),
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        CentralAuthorizationDecision result = await new WorkerAuthorizationAdapter(
            identity.Object, decisions.Object, audit.Object, TimeProvider.System).DecideAsync(request);

        result.Allowed.Should().BeFalse();
        result.Reason.Should().Be("worker_authorization_unavailable");
        decisions.VerifyNoOtherCalls();
        audit.VerifyAll();
    }

    [Fact]
    public async Task Worker_early_deny_audit_failure_is_audit_unavailable()
    {
        Mock<ITrustedWorkerIdentity> identity = new();
        identity.Setup(x => x.ResolveAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((ClaimsPrincipal?)null);
        Mock<ICentralAuthorizationDecisions> decisions = new(MockBehavior.Strict);
        Mock<ICentralAuthorizationAudit> audit = new();
        audit.Setup(x => x.WriteAsync(
                It.IsAny<CentralAuthorizationAuditRecord>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("journal down"));

        CentralAuthorizationDecision result = await new WorkerAuthorizationAdapter(
            identity.Object, decisions.Object, audit.Object, TimeProvider.System).DecideAsync(
            new CentralAuthorizationRequest("evidence.read", Guid.NewGuid(),
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()));

        result.Allowed.Should().BeFalse();
        result.Reason.Should().Be("audit_unavailable");
        decisions.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Worker_caller_cancellation_does_not_become_authorization_denial()
    {
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();
        Mock<ITrustedWorkerIdentity> identity = new();
        identity.Setup(x => x.ResolveAsync(cancellation.Token))
            .ThrowsAsync(new OperationCanceledException(cancellation.Token));
        Mock<ICentralAuthorizationDecisions> decisions = new(MockBehavior.Strict);
        Mock<ICentralAuthorizationAudit> audit = new(MockBehavior.Strict);

        Func<Task> action = () => new WorkerAuthorizationAdapter(
            identity.Object, decisions.Object, audit.Object, TimeProvider.System).DecideAsync(
            new CentralAuthorizationRequest("evidence.read", Guid.NewGuid(),
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), cancellation.Token);

        await action.Should().ThrowAsync<OperationCanceledException>();
        decisions.VerifyNoOtherCalls();
        audit.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Worker_central_authorization_unavailable_journals_denial()
    {
        Guid tenant = Guid.NewGuid(), workspace = Guid.NewGuid(),
            project = Guid.NewGuid(), resource = Guid.NewGuid();
        CentralAuthorizationRequest request = new("evidence.read", tenant, workspace, project, resource);
        ClaimsPrincipal principal = new(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "worker")], "trusted-worker"));
        Mock<ITrustedWorkerIdentity> identity = new();
        identity.Setup(x => x.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(principal);
        Mock<ICentralAuthorizationDecisions> decisions = new();
        decisions.Setup(x => x.DecideAsync(principal, request, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("central service unavailable"));
        Mock<ICentralAuthorizationAudit> audit = new(MockBehavior.Strict);
        audit.Setup(x => x.WriteAsync(It.Is<CentralAuthorizationAuditRecord>(record =>
            !record.Allowed && record.Reason == "worker_authorization_unavailable" &&
            record.ResourceId == resource),
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        CentralAuthorizationDecision result = await new WorkerAuthorizationAdapter(
            identity.Object, decisions.Object, audit.Object, TimeProvider.System).DecideAsync(request);

        result.Allowed.Should().BeFalse();
        result.Reason.Should().Be("worker_authorization_unavailable");
        decisions.Verify(x => x.DecideAsync(principal, request, It.IsAny<CancellationToken>()), Times.Once);
        audit.VerifyAll();
    }

    [Theory]
    [InlineData(true, "authorized")]
    [InlineData(false, "no_acl")]
    public async Task Worker_uses_central_service_when_trusted_identity_exists(bool allowed, string reason)
    {
        ClaimsPrincipal principal = new(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "worker")], "trusted-worker"));
        using CancellationTokenSource cancellation = new();
        CentralAuthorizationRequest request = new("evidence.read", Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        CentralAuthorizationDecision expected = new(allowed, reason);
        Mock<ITrustedWorkerIdentity> identity = new();
        identity.Setup(x => x.ResolveAsync(cancellation.Token)).ReturnsAsync(principal);
        Mock<ICentralAuthorizationDecisions> decisions = new();
        decisions.Setup(x => x.DecideAsync(principal, request, cancellation.Token))
            .ReturnsAsync(expected);
        Mock<ICentralAuthorizationAudit> audit = new(MockBehavior.Strict);
        WorkerAuthorizationAdapter adapter = new(
            identity.Object, decisions.Object, audit.Object, TimeProvider.System);
        CentralAuthorizationDecision decision = await adapter.DecideAsync(request, cancellation.Token);
        decision.Should().Be(expected);
        identity.Verify(x => x.ResolveAsync(cancellation.Token), Times.Once);
        decisions.Verify(x => x.DecideAsync(principal, request, cancellation.Token), Times.Once);
        identity.VerifyNoOtherCalls();
        decisions.VerifyNoOtherCalls();
        audit.VerifyNoOtherCalls();
    }
}
