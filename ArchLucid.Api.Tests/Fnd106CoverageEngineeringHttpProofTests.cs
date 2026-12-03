using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;

using ArchLucid.Core.Analysis;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Persistence.ApplicationPorts.AnalysisRecovery;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;

using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

using Moq;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Integration")]
[Trait("Suite", "Api")]
public sealed class Fnd106CoverageEngineeringHttpProofTests(JwtLocalSigningWebAppFactory factory)
    : IClassFixture<JwtLocalSigningWebAppFactory>
{
    private const string Path = "/v1/internal/engineering/coverage-gaps";

    [Fact]
    public async Task Hosted_coverage_routes_enforce_admin_scope_and_delegated_review()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        ProjectScopeKey otherProject = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, Guid.NewGuid());
        Guid caseId = Guid.NewGuid();
        Guid actorOid = Guid.NewGuid();
        string actor = $"jwt:{actorOid:D}";
        string impactsPath = $"{Path}/{caseId:D}/impacts";
        string reviewPath = $"{Path}/{caseId:D}/review";
        var assigned = new CoverageEngineeringReview("untrusted-claimed-owner", "assign", null, null, "Synthetic self-claim.");
        var expectedAssignment = assigned with { OwnerId = actor };

        Mock<ITenantRepository> tenants = new();
        tenants.Setup(repo => repo.GetByIdAsync(scope.TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TenantRecord { Id = scope.TenantId, Tier = TenantTier.Standard });

        Mock<ICoverageEngineeringRepository> cases = new(MockBehavior.Strict);
        cases.Setup(repo => repo.ListCasesAsync(scope, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new CoverageEngineeringCase { CaseId = caseId, Status = "open" }]);
        cases.Setup(repo => repo.GetMetricsAsync(scope, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CoverageEngineeringMetrics(1, 0, 1, 0));
        cases.Setup(repo => repo.ListImpactsAsync(scope, caseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new CoverageEngineeringImpact(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, null)]);
        cases.Setup(repo => repo.ListImpactsAsync(otherProject, caseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        cases.Setup(repo => repo.ReviewAsync(scope, caseId, actor, expectedAssignment,
            It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        cases.Setup(repo => repo.ReviewAsync(otherProject, caseId, actor, expectedAssignment,
            It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ITenantRepository>();
            services.AddSingleton(tenants.Object);
            services.RemoveAll<ICoverageEngineeringRepository>();
            services.AddSingleton(cases.Object);
        }));
        using HttpClient client = host.CreateClient();

        async Task<HttpResponseMessage> SendAsync(HttpMethod verb, string route, string? role, ProjectScopeKey selectedScope,
            bool delegated = false)
        {
            using HttpRequestMessage request = new(verb, new Uri(route, UriKind.Relative));
            if (role is not null)
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Mint(role, selectedScope, actorOid, delegated));
            request.Headers.Add("x-tenant-id", selectedScope.TenantId.ToString("D"));
            request.Headers.Add("x-workspace-id", selectedScope.WorkspaceId.ToString("D"));
            request.Headers.Add("x-project-id", selectedScope.ProjectId.ToString("D"));
            if (verb == HttpMethod.Post)
                request.Content = JsonContent.Create(assigned);
            return await client.SendAsync(request);
        }

        using HttpResponseMessage anonymous = await SendAsync(HttpMethod.Get, Path, null, scope);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        using HttpResponseMessage reader = await SendAsync(HttpMethod.Get, Path, ArchLucidRoles.Reader, scope, delegated: true);
        Assert.Equal(HttpStatusCode.Forbidden, reader.StatusCode);
        using HttpResponseMessage readerReview = await SendAsync(HttpMethod.Post, reviewPath, ArchLucidRoles.Reader, scope, delegated: true);
        Assert.Equal(HttpStatusCode.Forbidden, readerReview.StatusCode);
        using HttpResponseMessage list = await SendAsync(HttpMethod.Get, Path, ArchLucidRoles.Admin, scope);
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Equal(caseId, Assert.Single((await list.Content.ReadFromJsonAsync<CoverageEngineeringCase[]>())!).CaseId);
        using HttpResponseMessage metrics = await SendAsync(HttpMethod.Get, $"{Path}/metrics", ArchLucidRoles.Admin, scope);
        Assert.Equal(HttpStatusCode.OK, metrics.StatusCode);
        Assert.Equal(new CoverageEngineeringMetrics(1, 0, 1, 0), await metrics.Content.ReadFromJsonAsync<CoverageEngineeringMetrics>());
        using HttpResponseMessage impacts = await SendAsync(HttpMethod.Get, impactsPath, ArchLucidRoles.Admin, scope);
        Assert.Equal(HttpStatusCode.OK, impacts.StatusCode);
        Assert.Single((await impacts.Content.ReadFromJsonAsync<CoverageEngineeringImpact[]>())!);
        using HttpResponseMessage outOfScopeRead = await SendAsync(HttpMethod.Get, impactsPath, ArchLucidRoles.Admin, otherProject);
        Assert.Equal(HttpStatusCode.OK, outOfScopeRead.StatusCode);
        Assert.Empty((await outOfScopeRead.Content.ReadFromJsonAsync<CoverageEngineeringImpact[]>())!);

        using HttpResponseMessage appOnlyReview = await SendAsync(HttpMethod.Post, reviewPath, ArchLucidRoles.Admin, scope);
        Assert.Equal(HttpStatusCode.Forbidden, appOnlyReview.StatusCode);
        using HttpResponseMessage outOfScopeReview = await SendAsync(HttpMethod.Post, reviewPath, ArchLucidRoles.Admin, otherProject, delegated: true);
        Assert.Equal(HttpStatusCode.Conflict, outOfScopeReview.StatusCode);
        using HttpResponseMessage accepted = await SendAsync(HttpMethod.Post, reviewPath, ArchLucidRoles.Admin, scope, delegated: true);
        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
        cases.Verify(repo => repo.ReviewAsync(scope, caseId, actor, expectedAssignment,
            It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
        cases.Verify(repo => repo.ReviewAsync(otherProject, caseId, actor, expectedAssignment,
            It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    private string Mint(string role, ProjectScopeKey scope, Guid actor, bool delegated)
    {
        using RSA rsa = RSA.Create();
        rsa.ImportFromPem(factory.PrivatePemForTests);
        List<Claim> claims =
        [
            new("sub", "fnd106-synthetic"),
            new("oid", actor.ToString("D")),
            new("name", "FND-106 isolated HTTP proof"),
            new("tenant_id", scope.TenantId.ToString("D")),
            new("workspace_id", scope.WorkspaceId.ToString("D")),
            new("project_id", scope.ProjectId.ToString("D")),
            new("roles", role)
        ];
        if (delegated)
            claims.Add(new Claim("scp", "user_impersonation"));

        DateTime now = TimeProvider.System.GetUtcNow().UtcDateTime;
        JwtSecurityToken token = new(JwtLocalSigningWebAppFactory.JwtLocalTestIssuer,
            JwtLocalSigningWebAppFactory.JwtLocalTestAudience, claims, now.AddMinutes(-2), now.AddHours(1),
            new SigningCredentials(new RsaSecurityKey(rsa.ExportParameters(true)), SecurityAlgorithms.RsaSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
