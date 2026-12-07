using System.Security.Claims;

using ArchLucid.Api.Security;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;

using FluentAssertions;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;

using Moq;

namespace ArchLucid.Api.Tests.Security;

/// <summary>TB-276 unit coverage for <see cref="RouteTenantScopeBindingFilter" />.</summary>
[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class RouteTenantScopeBindingFilterTests
{
    private static readonly Guid TenantA = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
    private static readonly Guid TenantB = Guid.Parse("bbbbbbbb-cccc-dddd-eeee-ffffffffffff");

    [SkippableFact]
    public async Task OnActionExecutionAsync_mismatched_route_tenant_returns_forbidden()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantB, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContext(
            TenantA,
            "/v1/admin/tenants/" + TenantA + "/catalog-migration/default-scope");
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeFalse();
        executing.Result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_matching_route_tenant_invokes_next()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantA, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContext(TenantA, "/v1/value-report/" + TenantA + "/generate");
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeTrue();
        executing.Result.Should().BeNull();
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_internal_path_without_opt_in_enforces_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantB, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContext(
            TenantA,
            "/v1/internal/architecture/replay/" + TenantA);
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeFalse();
        executing.Result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_internal_path_with_allow_cross_tenant_skips_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantB, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContext(
            TenantA,
            "/v1/internal/analytics/cross-tenant/daily/refresh",
            new AllowCrossTenantRouteAttribute());
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeTrue();
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_uppercase_internal_path_without_opt_in_enforces_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantB, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContext(
            TenantA,
            "/v1/INTERNAL/platform/tenants/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeFalse();
        executing.Result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_traversal_shaped_internal_path_does_not_skip_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantB, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContext(
            TenantA,
            "/v1/internal/foo/../analytics/cross-tenant/daily/refresh");
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeFalse();
        executing.Result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_mixed_case_internal_parent_escape_does_not_skip_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantB, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContext(
            TenantA,
            "/Internal/../v1/tenants/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa/runs");
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeFalse();
        executing.Result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_platform_deletion_policy_case_mismatch_does_not_skip_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantB, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContext(
            TenantA,
            "/v1/admin/tenants/" + TenantA + "/delete",
            new AuthorizeAttribute { Policy = "platformtenantdeletionauthority" });
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeFalse();
        executing.Result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_allow_unscoped_route_metadata_skips_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantB, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContext(
            TenantA,
            "/v1/admin/tenants/" + TenantA + "/catalog-migration/default-scope",
            new AllowUnscopedRouteAttribute());
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeTrue();
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_combined_policy_string_does_not_skip_binding_when_literal_name_differs()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantB, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        string combinedPolicy = ArchLucidPolicies.PlatformTenantDeletionAuthority + ",SomeOtherPolicy";
        ActionExecutingContext executing = BuildExecutingContext(
            TenantA,
            "/v1/admin/tenants/" + TenantA + "/delete",
            new AuthorizeAttribute { Policy = combinedPolicy });
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeFalse();
        executing.Result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_authorize_filter_platform_deletion_policy_skips_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantB, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContext(
            TenantA,
            "/v1/admin/tenants/" + TenantA + "/delete",
            new AuthorizeFilter(ArchLucidPolicies.PlatformTenantDeletionAuthority));
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeTrue();
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_custom_authorize_data_platform_deletion_policy_skips_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantB, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContext(
            TenantA,
            "/v1/admin/tenants/" + TenantA + "/delete",
            new AuthorizeDataStub(ArchLucidPolicies.PlatformTenantDeletionAuthority));
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeTrue();
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_platform_lifecycle_policy_skips_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantB, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContext(
            TenantA,
            "/v1/admin/tenants/" + TenantA + "/delete",
            new AuthorizeAttribute { Policy = ArchLucidPolicies.PlatformTenantDeletionAuthority });
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeTrue();
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_non_guid_route_tenant_skips_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantB, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContextWithRawTenantId(
            "not-a-guid",
            "/v1/value-report/not-a-guid/generate");
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeTrue();
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_guid_object_route_tenant_enforces_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantB, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContextWithRawTenantId(
            TenantA,
            "/v1/admin/tenants/" + TenantA + "/catalog-migration/default-scope");
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeFalse();
        executing.Result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_n_format_guid_object_route_tenant_enforces_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantA, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        Guid routeTenant = Guid.Parse(TenantB.ToString("N").ToUpperInvariant());
        ActionExecutingContext executing = BuildExecutingContextWithRawTenantId(
            routeTenant,
            "/v1/admin/tenants/" + routeTenant + "/catalog-migration/default-scope");
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeFalse();
        executing.Result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_n_format_route_tenant_string_enforces_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantA, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContextWithRawTenantId(
            TenantA.ToString("N"),
            "/v1/value-report/" + TenantA.ToString("N") + "/generate");
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeTrue();
        executing.Result.Should().BeNull();
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_whitespace_padded_route_tenant_string_enforces_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantB, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContextWithRawTenantId(
            $"  {TenantA:D}  ",
            "/v1/value-report/" + TenantA + "/generate");
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeFalse();
        executing.Result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_braced_route_tenant_string_enforces_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantA, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContextWithRawTenantId(
            TenantB.ToString("B"),
            "/v1/value-report/" + TenantB + "/generate");
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeFalse();
        executing.Result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_uppercase_x_format_route_tenant_string_enforces_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantA, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContextWithRawTenantId(
            TenantB.ToString("X"),
            "/v1/value-report/" + TenantB.ToString("X") + "/generate");
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeFalse();
        executing.Result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_x_format_route_tenant_string_enforces_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantA, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContextWithRawTenantId(
            TenantB.ToString("x"),
            "/v1/value-report/" + TenantB.ToString("x") + "/generate");
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeFalse();
        executing.Result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_p_format_route_tenant_string_enforces_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantA, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContextWithRawTenantId(
            TenantB.ToString("P"),
            "/v1/value-report/" + Uri.EscapeDataString(TenantB.ToString("P")) + "/generate");
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeFalse();
        executing.Result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_allow_anonymous_metadata_skips_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantB, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContext(
            TenantA,
            "/v1/value-report/" + TenantA + "/preview",
            new AllowAnonymousAttribute());
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeTrue();
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_allow_cross_tenant_route_metadata_skips_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantB, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        ActionExecutingContext executing = BuildExecutingContext(
            TenantA,
            "/v1/admin/tenants/" + TenantA + "/catalog-migration/default-scope",
            new AllowCrossTenantRouteAttribute());
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeTrue();
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_nullable_guid_route_tenant_enforces_binding()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantA, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        Guid? routeTenant = TenantB;
        ActionExecutingContext executing = BuildExecutingContextWithRawTenantId(
            routeTenant,
            "/v1/admin/tenants/" + routeTenant + "/catalog-migration/default-scope");
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeFalse();
        executing.Result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [SkippableFact]
    public async Task OnActionExecutionAsync_mismatched_tenant_guid_route_key_does_not_forbid()
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope())
            .Returns(new ScopeContext { TenantId = TenantB, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        RouteTenantScopeBindingFilter sut = new(scopeProvider.Object);
        DefaultHttpContext httpContext = new() { Request = { Path = "/v1/example/" + TenantA } };
        RouteData routeData = new();
        routeData.Values["tenantGuid"] = TenantA;

        ActionDescriptor descriptor = new();
        ActionContext actionContext = new(
            httpContext,
            routeData,
            descriptor,
            new ModelStateDictionary());
        ActionExecutingContext executing = new(
            actionContext,
            [],
            new Dictionary<string, object?>(),
            new object());
        bool next = false;

        await sut.OnActionExecutionAsync(
            executing,
            () =>
            {
                next = true;

                return Task.FromResult(BuildExecutedContext(executing));
            });

        next.Should().BeTrue(
            "the filter binds only the tenantId route key; tenantGuid is not a production route contract in this API");
        executing.Result.Should().BeNull();
    }

    private static ActionExecutingContext BuildExecutingContextWithRawTenantId(
        object routeTenantId,
        string path,
        params object[] endpointMetadata)
    {
        DefaultHttpContext httpContext = new() { Request = { Path = path } };
        httpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity([new Claim(ClaimTypes.Name, "unit-test")], "Bearer"));

        RouteData routeData = new();
        routeData.Values["tenantId"] = routeTenantId;

        ActionDescriptor descriptor = new() { EndpointMetadata = endpointMetadata.ToList() };

        ActionContext actionContext = new(
            httpContext,
            routeData,
            descriptor,
            new ModelStateDictionary());

        return new ActionExecutingContext(
            actionContext,
            [],
            new Dictionary<string, object?>(),
            new object());
    }

    private static ActionExecutingContext BuildExecutingContext(
        Guid routeTenantId,
        string path,
        params object[] endpointMetadata)
    {
        DefaultHttpContext httpContext = new() { Request = { Path = path } };
        httpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity([new Claim(ClaimTypes.Name, "unit-test")], "Bearer"));

        RouteData routeData = new();
        routeData.Values["tenantId"] = routeTenantId;

        ActionDescriptor descriptor = new() { EndpointMetadata = endpointMetadata.ToList() };

        ActionContext actionContext = new(
            httpContext,
            routeData,
            descriptor,
            new ModelStateDictionary());

        return new ActionExecutingContext(
            actionContext,
            [],
            new Dictionary<string, object?>(),
            new object());
    }

    private static ActionExecutedContext BuildExecutedContext(ActionExecutingContext executing)
    {
        return new ActionExecutedContext(executing, [], new object());
    }

    private sealed class AuthorizeDataStub(string? policy) : IAuthorizeData
    {
        public string? Policy { get; set; } = policy;

        public string? Roles { get; set; }

        public string? AuthenticationSchemes { get; set; }
    }
}
