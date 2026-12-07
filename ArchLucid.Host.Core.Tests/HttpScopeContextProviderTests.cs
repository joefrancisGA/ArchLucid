using System.Security.Claims;

using ArchLucid.Core.Scoping;
using ArchLucid.Host.Core.Auth.Services;

using FluentAssertions;

using Microsoft.AspNetCore.Http;

namespace ArchLucid.Host.Core.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class HttpScopeContextProviderTests
{
    [Fact]
    public void GetCurrentScope_returns_ambient_override_when_set()
    {
        Guid tenant = Guid.NewGuid();
        Guid workspace = Guid.NewGuid();
        Guid project = Guid.NewGuid();
        ScopeContext pushed = new() { TenantId = tenant, WorkspaceId = workspace, ProjectId = project };

        HttpContextAccessor accessor = new();
        HttpScopeContextProvider sut = new(accessor);

        using (AmbientScopeContext.Push(pushed))
        {
            ScopeContext resolved = sut.GetCurrentScope();

            resolved.TenantId.Should().Be(tenant);
            resolved.WorkspaceId.Should().Be(workspace);
            resolved.ProjectId.Should().Be(project);
        }
    }

    [Fact]
    public void GetCurrentScope_prefers_jwt_claim_over_header()
    {
        Guid fromClaim = Guid.NewGuid();
        Guid fromHeader = Guid.NewGuid();

        ClaimsIdentity identity = new("tst");
        identity.AddClaim(new Claim("tenant_id", fromClaim.ToString()));
        ClaimsPrincipal user = new(identity);

        DefaultHttpContext http = new() { User = user };
        http.Request.Headers["x-tenant-id"] = fromHeader.ToString();

        HttpContextAccessor accessor = new() { HttpContext = http };
        HttpScopeContextProvider sut = new(accessor);

        ScopeContext scope = sut.GetCurrentScope();

        scope.TenantId.Should().Be(fromClaim);
    }

    [Fact]
    public void GetCurrentScope_reads_scope_header_when_claim_absent()
    {
        Guid fromHeader = Guid.NewGuid();

        DefaultHttpContext http = new();
        http.Request.Headers["x-tenant-id"] = fromHeader.ToString();
        http.Request.Headers["x-workspace-id"] = ScopeIds.DefaultWorkspace.ToString();
        http.Request.Headers["x-project-id"] = ScopeIds.DefaultProject.ToString();

        HttpContextAccessor accessor = new() { HttpContext = http };
        HttpScopeContextProvider sut = new(accessor);

        ScopeContext scope = sut.GetCurrentScope();

        scope.TenantId.Should().Be(fromHeader);
        scope.WorkspaceId.Should().Be(ScopeIds.DefaultWorkspace);
        scope.ProjectId.Should().Be(ScopeIds.DefaultProject);
    }

    [Fact]
    public void GetCurrentScope_falls_back_to_defaults_when_unparseable()
    {
        DefaultHttpContext http = new();
        http.Request.Headers["x-tenant-id"] = "not-a-guid";

        HttpContextAccessor accessor = new() { HttpContext = http };
        HttpScopeContextProvider sut = new(accessor);

        ScopeContext scope = sut.GetCurrentScope();

        scope.TenantId.Should().Be(ScopeIds.DefaultTenant);
    }

    [Fact]
    public void ResolveCurrentScope_reports_default_source_when_unresolved()
    {
        DefaultHttpContext http = new();
        HttpContextAccessor accessor = new() { HttpContext = http };
        HttpScopeContextProvider sut = new(accessor);

        ScopeResolution resolution = sut.ResolveCurrentScope();

        resolution.Tenant.Source.Should().Be(ScopeSource.Default);
        resolution.Workspace.Source.Should().Be(ScopeSource.Default);
        resolution.Project.Source.Should().Be(ScopeSource.Default);
    }

    [Fact]
    public void GetCurrentScope_uses_first_parseable_tenant_header_when_multiple_values_present()
    {
        Guid first = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Guid second = Guid.Parse("22222222-2222-2222-2222-222222222222");

        DefaultHttpContext http = new();
        http.Request.Headers["x-tenant-id"] = new Microsoft.Extensions.Primitives.StringValues(
            [first.ToString("D"), second.ToString("D")]);
        http.Request.Headers["x-workspace-id"] = ScopeIds.DefaultWorkspace.ToString("D");
        http.Request.Headers["x-project-id"] = ScopeIds.DefaultProject.ToString("D");

        HttpContextAccessor accessor = new() { HttpContext = http };
        HttpScopeContextProvider sut = new(accessor);

        ScopeContext scope = sut.GetCurrentScope();

        scope.TenantId.Should().Be(first);
    }

    [Fact]
    public void ResolveCurrentScope_reports_header_source_when_header_used()
    {
        Guid tenant = Guid.Parse("33333333-3333-3333-3333-333333333333");

        DefaultHttpContext http = new();
        http.Request.Headers["x-tenant-id"] = tenant.ToString("D");

        HttpContextAccessor accessor = new() { HttpContext = http };
        HttpScopeContextProvider sut = new(accessor);

        ScopeResolution resolution = sut.ResolveCurrentScope();

        resolution.Tenant.Value.Should().Be(tenant);
        resolution.Tenant.Source.Should().Be(ScopeSource.Header);
        resolution.Workspace.Source.Should().Be(ScopeSource.Default);
        resolution.Project.Source.Should().Be(ScopeSource.Default);
    }

    [Fact]
    public void GetCurrentScope_uses_first_parseable_tenant_id_when_earlier_claim_is_non_guid()
    {
        Guid tenantFromLaterClaim = Guid.Parse("a1c2e3f4-a5b6-7890-abcd-ef1234567890");

        ClaimsIdentity identity = new("Bearer");
        identity.AddClaim(new Claim("tenant_id", "division-east"));
        identity.AddClaim(new Claim("tenant_id", tenantFromLaterClaim.ToString("D")));

        DefaultHttpContext http = new() { User = new ClaimsPrincipal(identity) };

        HttpContextAccessor accessor = new() { HttpContext = http };
        HttpScopeContextProvider sut = new(accessor);

        ScopeContext scope = sut.GetCurrentScope();
        ScopeResolution resolution = sut.ResolveCurrentScope();

        scope.TenantId.Should().Be(tenantFromLaterClaim);
        resolution.Tenant.Source.Should().Be(ScopeSource.Claim);
    }

    [Fact]
    public void ResolveCurrentScope_reports_claim_source_when_present()
    {
        Guid tenant = Guid.NewGuid();
        DefaultHttpContext http = new()
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim("tenant_id", tenant.ToString("D"))],
                "Bearer")),
        };
        HttpContextAccessor accessor = new() { HttpContext = http };
        HttpScopeContextProvider sut = new(accessor);

        ScopeResolution resolution = sut.ResolveCurrentScope();

        resolution.Tenant.Source.Should().Be(ScopeSource.Claim);
        resolution.Tenant.Value.Should().Be(tenant);
    }
}
