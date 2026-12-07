using ArchLucid.Api.Security;
using ArchLucid.Core.Scoping;

using FluentAssertions;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Tests.Security;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class RouteTenantScopeAuthorizationTests
{
    [Fact]
    public void ForbidWhenRouteTenantDiffersFromScope_matching_non_empty_returns_null()
    {
        Guid tenantId = Guid.NewGuid();
        ScopeContext scope = new() { TenantId = tenantId };

        RouteTenantScopeAuthorization.ForbidWhenRouteTenantDiffersFromScope(tenantId, scope)
            .Should()
            .BeNull();
    }

    [Fact]
    public void ForbidWhenRouteTenantDiffersFromScope_mismatched_non_empty_forbids()
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid() };

        IActionResult? result =
            RouteTenantScopeAuthorization.ForbidWhenRouteTenantDiffersFromScope(Guid.NewGuid(), scope);

        result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public void ForbidWhenRouteTenantDiffersFromScope_empty_route_and_empty_scope_returns_forbidden()
    {
        ScopeContext scope = new() { TenantId = Guid.Empty };

        IActionResult? result =
            RouteTenantScopeAuthorization.ForbidWhenRouteTenantDiffersFromScope(Guid.Empty, scope);

        result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public void ForbidWhenRouteTenantDiffersFromScope_empty_route_with_real_scope_forbids()
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid() };

        IActionResult? result =
            RouteTenantScopeAuthorization.ForbidWhenRouteTenantDiffersFromScope(Guid.Empty, scope);

        result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }
}
