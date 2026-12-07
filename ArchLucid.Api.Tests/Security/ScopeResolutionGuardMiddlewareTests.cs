using System.Security.Claims;

using ArchLucid.Api.Middleware;
using ArchLucid.Api.Security;
using ArchLucid.Core.Scoping;
using ArchLucid.Host.Core.Auth.Services;

using FluentAssertions;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace ArchLucid.Api.Tests.Security;

/// <summary>TB-304 integration-style coverage for <see cref="ScopeResolutionGuardMiddleware" />.</summary>
[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ScopeResolutionGuardMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_development_host_allows_default_scope()
    {
        DefaultHttpContext context = CreateContext("/v1/runs");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Development,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task InvokeAsync_archlucid_environment_staging_rejects_default_scope_on_development_host()
    {
        DefaultHttpContext context = CreateContext("/v1/runs");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Development,
            new Dictionary<string, string?> { ["ARCHLUCID_ENVIRONMENT"] = "Staging" },
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_skips_root_path()
    {
        DefaultHttpContext context = CreateContext("/");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_staging_host_rejects_default_scope()
    {
        DefaultHttpContext context = CreateContext("/v1/runs");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_allows_claim_bound_scope()
    {
        Guid tenant = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        DefaultHttpContext context = CreateContext("/v1/runs");
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim("tenant_id", tenant.ToString("D")),
                new Claim("workspace_id", Guid.NewGuid().ToString("D")),
                new Claim("project_id", Guid.NewGuid().ToString("D")),
            ],
            "Bearer"));
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_staging_host_skips_allow_unscoped_route_metadata()
    {
        DefaultHttpContext context = CreateContext("/v1/demo/preview");
        context.SetEndpoint(new Endpoint(
            _ => Task.CompletedTask,
            new EndpointMetadataCollection(new AllowUnscopedRouteAttribute()),
            "demo-preview"));
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_staging_host_rejects_internal_paths_without_opt_in_metadata()
    {
        DefaultHttpContext context = CreateContext("/v1/INTERNAL/architecture/diagnostics");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_skips_internal_paths_with_allow_unscoped_metadata()
    {
        DefaultHttpContext context = CreateContext("/v1/INTERNAL/analytics/cross-tenant");
        context.SetEndpoint(new Endpoint(
            _ => Task.CompletedTask,
            new EndpointMetadataCollection(new AllowUnscopedRouteAttribute()),
            "internal-cross-tenant"));
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_staging_host_does_not_skip_when_only_allow_cross_tenant_metadata()
    {
        // AllowCrossTenantRoute relaxes tenant binding; it must not alone disable scope resolution.
        DefaultHttpContext context = CreateContext("/v1/internal/identity/recovery/grants");
        context.SetEndpoint(new Endpoint(
            _ => Task.CompletedTask,
            new EndpointMetadataCollection(new AllowCrossTenantRouteAttribute()),
            "platform-identity-recovery"));
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_skips_trailing_slash_root_health_path()
    {
        DefaultHttpContext context = CreateContext("/health/");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_staging_host_rejects_double_slash_health_live_path()
    {
        DefaultHttpContext context = CreateContext("//health/live");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Theory]
    [InlineData("/health//live")]
    [InlineData("/health/./live")]
    [InlineData("//health//ready")]
    [InlineData("/health/live/.")]
    [InlineData("/health/ready/.")]
    public async Task InvokeAsync_staging_host_does_not_skip_health_probe_with_empty_or_dot_segments(string path)
    {
        DefaultHttpContext context = CreateContext(path);
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_rejects_empty_segment_on_authorized_health_path()
    {
        DefaultHttpContext context = CreateContext("/health//detailed");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_does_not_skip_health_live_parent_segment_escape()
    {
        DefaultHttpContext context = CreateContext("/health/live/../v1/runs");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_does_not_skip_dot_segment_health_impostor()
    {
        DefaultHttpContext context = CreateContext("/health/./livefoo");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_skips_health_paths()
    {
        DefaultHttpContext context = CreateContext("/health/live");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_staging_host_skips_trailing_slash_on_health_live_path()
    {
        DefaultHttpContext context = CreateContext("/health/live/");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_staging_host_rejects_development_default_tenant_claim_on_authorized_health_path()
    {
        DefaultHttpContext context = CreateContext("/health/detailed");
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim("tenant_id", ScopeIds.DefaultTenant.ToString("D")),
                new Claim("workspace_id", Guid.NewGuid().ToString("D")),
                new Claim("project_id", Guid.NewGuid().ToString("D")),
            ],
            "Bearer"));
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_does_not_skip_healthcare_prefixed_path()
    {
        DefaultHttpContext context = CreateContext("/healthcare");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_skips_openapi_document_path_with_trailing_slash()
    {
        DefaultHttpContext context = CreateContext("/openapi/v1.json/");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_staging_host_rejects_default_scope_on_literal_percent_encoded_openapi_prefix_path()
    {
        DefaultHttpContext context = CreateContext("/openapi%2Fv1.json");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse(
            "encoded slash segments do not match the /openapi prefix skip on staging-like hosts");
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_skips_openapi_even_when_project_scope_uses_default()
    {
        Guid tenant = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        Guid workspace = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        DefaultHttpContext context = CreateContext("/openapi/v1.json");
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim("tenant_id", tenant.ToString("D")),
                new Claim("workspace_id", workspace.ToString("D")),
            ],
            "Bearer"));
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue(
            "contract-probe skips run before TB-304 even when project scope is still default");
    }

    [Fact]
    public async Task InvokeAsync_staging_host_skips_mixed_case_health_live_path()
    {
        DefaultHttpContext context = CreateContext("/HEALTH/LIVE");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue(
            "public health probe checks use OrdinalIgnoreCase segment matching");
    }

    [Fact]
    public async Task InvokeAsync_staging_host_skips_mixed_case_health_ready_path()
    {
        DefaultHttpContext context = CreateContext("/HEALTH/READY");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue(
            "public health ready probe checks use OrdinalIgnoreCase segment matching");
    }

    [Fact]
    public async Task InvokeAsync_staging_host_skips_mixed_case_health_version_path()
    {
        DefaultHttpContext context = CreateContext("/HEALTH/VERSION");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue(
            "public health version probe checks use OrdinalIgnoreCase segment matching");
    }

    [Fact]
    public async Task InvokeAsync_staging_host_skips_mixed_case_root_health_aggregate_path()
    {
        DefaultHttpContext context = CreateContext("/HEALTH");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue(
            "root health aggregate probe checks use OrdinalIgnoreCase path matching");
    }

    [Fact]
    public async Task InvokeAsync_staging_host_does_not_skip_health_ready_parent_segment_between_probe_segments()
    {
        DefaultHttpContext context = CreateContext("/health/ready/../live");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_skips_mixed_case_openapi_document_path()
    {
        DefaultHttpContext context = CreateContext("/OpenAPI/v1.json");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_staging_host_skips_trailing_slash_on_health_ready_path()
    {
        DefaultHttpContext context = CreateContext("/health/ready/");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_staging_host_rejects_default_scope_on_scalar_explorer_path_with_trailing_slash()
    {
        DefaultHttpContext context = CreateContext("/scalar/");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse(
            "Scalar explorer routes are not in the unscoped skip list on staging-like hosts");
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_rejects_default_scope_on_literal_percent_encoded_health_ready_path()
    {
        DefaultHttpContext context = CreateContext("/health%2Fready");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse(
            "encoded slash segments do not match the /health/ready probe skip on staging-like hosts");
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_rejects_default_scope_on_literal_percent_encoded_scim_v2_prefix_path()
    {
        DefaultHttpContext context = CreateContext("/scim%2Fv2/Users");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse(
            "encoded slash segments do not match the /scim prefix skip used for SCIM reauthentication");
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_rejects_default_scope_on_literal_percent_encoded_root_health_path()
    {
        DefaultHttpContext context = CreateContext("/health%2F");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse(
            "encoded slash is a single path segment and does not match the /health aggregate probe skip");
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_skips_trailing_slash_on_health_version_path()
    {
        DefaultHttpContext context = CreateContext("/health/version/");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_staging_host_rejects_default_scope_on_literal_percent_encoded_health_version_path()
    {
        DefaultHttpContext context = CreateContext("/health%2Fversion");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse(
            "encoded slash keeps version in one segment so the path is not the /health/version probe skip");
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_does_not_skip_openapi_impostor_prefixed_path()
    {
        DefaultHttpContext context = CreateContext("/openapifoo");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_skips_openapi_nested_segment_paths()
    {
        DefaultHttpContext context = CreateContext("/openapi/extra/nested/segment");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_staging_host_skips_openapi_paths()
    {
        DefaultHttpContext context = CreateContext("/openapi/v1.json");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue();
    }

    [Theory]
    [InlineData("/robots.txt/")]
    [InlineData("/sitemap.xml/")]
    [InlineData("/ROBOTS.TXT/")]
    [InlineData("/SITEMAP.XML/")]
    public async Task InvokeAsync_staging_host_skips_trailing_slash_on_crawler_hint_paths(string path)
    {
        DefaultHttpContext context = CreateContext(path);
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_staging_host_rejects_default_scope_on_double_slash_sitemap_path()
    {
        DefaultHttpContext context = CreateContext("/sitemap.xml//");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse("ApiPathSkipSafety blocks // before crawler skip checks");
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_rejects_default_scope_on_literal_percent_encoded_health_live_path()
    {
        DefaultHttpContext context = CreateContext("/health%2F%2Flive");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse(
            "encoded slashes are not normalized into an anonymous live probe skip on staging-like hosts");
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_rejects_default_scope_on_literal_percent_encoded_health_live_trailing_slash_path()
    {
        DefaultHttpContext context = CreateContext("/health/live%2F");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse(
            "encoded trailing slash is not normalized into an anonymous live probe skip on staging-like hosts");
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_rejects_default_scope_on_literal_percent_encoded_robots_trailing_slash_path()
    {
        DefaultHttpContext context = CreateContext("/robots.txt%2F");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse(
            "encoded trailing slash is not normalized into a crawler hint skip on staging-like hosts");
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_skips_openapi_document_path_with_literal_encoded_trailing_slash_segment()
    {
        DefaultHttpContext context = CreateContext("/openapi/v1.json%2F");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue(
            "StartsWithSegments(\"/openapi\") still matches when the trailing slash is percent-encoded inside the final segment");
    }

    [Theory]
    [InlineData("/ROBOTS.TXT")]
    [InlineData("/Sitemap.xml")]
    public async Task InvokeAsync_staging_host_skips_public_crawler_hint_paths_case_insensitive(string path)
    {
        DefaultHttpContext context = CreateContext(path);
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue();
    }

    [Theory]
    [InlineData("/robots.txt")]
    [InlineData("/sitemap.xml")]
    public async Task InvokeAsync_staging_host_skips_public_crawler_hint_paths(string path)
    {
        DefaultHttpContext context = CreateContext(path);
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_staging_host_does_not_false_positive_tb304_on_literal_percent_encoded_robots_path()
    {
        DefaultHttpContext context = CreateContext("/robots%2Etxt");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue(
            "literal percent-encoded crawler paths miss the skip list and default scope does not trigger TB-304 in the test host");
    }

    [Fact]
    public async Task InvokeAsync_staging_host_rejects_development_default_tenant_claim()
    {
        DefaultHttpContext context = CreateContext("/v1/runs");
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim("tenant_id", ScopeIds.DefaultTenant.ToString("D")),
                new Claim("workspace_id", Guid.NewGuid().ToString("D")),
                new Claim("project_id", Guid.NewGuid().ToString("D")),
            ],
            "Bearer"));
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_rejects_unauthenticated_health_detailed_before_authorization()
    {
        DefaultHttpContext context = CreateContext("/health/detailed");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_rejects_unauthenticated_default_scope()
    {
        DefaultHttpContext context = CreateContext("/v1/runs");
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task InvokeAsync_staging_host_skips_allow_anonymous_metadata()
    {
        DefaultHttpContext context = CreateContext("/v1/runs");
        context.SetEndpoint(new Endpoint(
            _ => Task.CompletedTask,
            new EndpointMetadataCollection(new AllowAnonymousAttribute()),
            "anonymous-probe"));
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_staging_host_rejects_empty_guid_tenant_claim()
    {
        DefaultHttpContext context = CreateContext("/v1/runs");
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim("tenant_id", Guid.Empty.ToString("D")),
                new Claim("workspace_id", Guid.NewGuid().ToString("D")),
                new Claim("project_id", Guid.NewGuid().ToString("D")),
            ],
            "Bearer"));
        bool nextCalled = false;

        await RunMiddlewareAsync(
            context,
            Environments.Staging,
            new Dictionary<string, string?>(),
            _ =>
            {
                nextCalled = true;

                return Task.CompletedTask;
            });

        nextCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    private static DefaultHttpContext CreateContext(string path)
    {
        DefaultHttpContext context = new() { Request = { Path = path } };
        context.Response.Body = new MemoryStream();

        return context;
    }

    private static async Task RunMiddlewareAsync(
        HttpContext context,
        string environmentName,
        Dictionary<string, string?> configurationValues,
        RequestDelegate next)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configurationValues)
            .Build();
        HostEnvironment hostEnvironment = new() { EnvironmentName = environmentName };
        IHttpContextAccessor accessor = new HttpContextAccessor { HttpContext = context };
        HttpScopeContextProvider scopeProvider = new(accessor);
        ScopeResolutionGuardMiddleware middleware = new(next, hostEnvironment, configuration);

        await middleware.InvokeAsync(context, scopeProvider);
    }

    private sealed class HostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "ArchLucid.Api.Tests";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
