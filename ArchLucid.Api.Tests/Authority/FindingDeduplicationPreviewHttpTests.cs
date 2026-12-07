using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using ArchLucid.Api.Configuration;
using ArchLucid.Api.Controllers.Authority;
using ArchLucid.Application.Architecture;
using ArchLucid.Application.Findings;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;

using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Moq;

namespace ArchLucid.Api.Tests.Authority;

[Collection("ArchLucidEnvMutation")]
[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
public sealed class FindingDeduplicationPreviewHttpTests(JwtLocalSigningWebAppFactory factory)
    : IClassFixture<JwtLocalSigningWebAppFactory>
{
    [Theory]
    [InlineData("default", 0)]
    [InlineData("wrong workspace", 0)]
    [InlineData("denied second run", 2)]
    public async Task Disabled_out_of_scope_and_share_denied_previews_never_hydrate_evidence(string scenario, int grants)
    {
        ScopeContext scope = new()
        {
            TenantId = ScopeIds.DefaultTenant, WorkspaceId = ScopeIds.DefaultWorkspace, ProjectId = ScopeIds.DefaultProject,
        };
        Guid leftRun = Guid.NewGuid(), rightRun = Guid.NewGuid(), leftArchitecture = Guid.NewGuid(), rightArchitecture = Guid.NewGuid();
        Mock<ITenantRepository> tenants = new();
        tenants.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => new TenantRecord { Id = id, Tier = TenantTier.Standard });
        Mock<IRunRepository> runs = new(MockBehavior.Strict);
        Mock<IArchitectureShareAccessService> shares = new(MockBehavior.Strict);
        Mock<IAuthorityQueryService> authority = new(MockBehavior.Strict);
        if (grants > 0)
        {
            AddRun(leftRun, leftArchitecture, true);
            AddRun(rightRun, rightArchitecture, false);
        }

        using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(tenants.Object);
            services.AddSingleton(runs.Object);
            services.AddSingleton(shares.Object);
            services.AddSingleton(authority.Object);
            if (scenario != "default")
            {
                services.PostConfigure<FindingDeduplicationPreviewOptions>(options =>
                {
                    options.Enabled = true;
                    options.AllowedScopes =
                    [
                        new ScopeContext
                        {
                            TenantId = scope.TenantId, ProjectId = scope.ProjectId,
                            WorkspaceId = scenario == "wrong workspace" ? Guid.NewGuid() : scope.WorkspaceId,
                        },
                    ];
                });
            }
        }));
        using HttpClient client = host.CreateClient();
        string token = JwtLocalSigningIntegrationTestTokens.MintBearerJwt(factory.PrivatePemForTests,
            JwtLocalSigningWebAppFactory.JwtLocalTestIssuer, JwtLocalSigningWebAppFactory.JwtLocalTestAudience,
            "Finding deduplication preview reader", [ArchLucidRoles.Reader], scope.TenantId, scope.WorkspaceId, scope.ProjectId);
        AuthorityCompareController.FindingDeduplicationPreviewRequest payload = new(
            new EvidenceBoundFindingPairReviewService.Selection(leftRun, Guid.NewGuid(), "left", Guid.NewGuid()),
            new EvidenceBoundFindingPairReviewService.Selection(rightRun, Guid.NewGuid(), "right", Guid.NewGuid()));
        using HttpRequestMessage request = new(HttpMethod.Post, "/v1/authority/compare/finding-deduplication-preview");
        request.Content = JsonContent.Create(payload);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("x-tenant-id", scope.TenantId.ToString("D"));
        request.Headers.Add("x-workspace-id", scope.WorkspaceId.ToString("D"));
        request.Headers.Add("x-project-id", scope.ProjectId.ToString("D"));

        using HttpResponseMessage response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal(grants, shares.Invocations.Count);
        authority.VerifyNoOtherCalls();

        void AddRun(Guid runId, Guid architectureId, bool allowed)
        {
            runs.Setup(r => r.GetByIdAsync(It.Is<ScopeContext>(s => SameScope(s, scope)), runId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new RunRecord
                {
                    RunId = runId, ArchitectureId = architectureId, TenantId = scope.TenantId,
                    WorkspaceId = scope.WorkspaceId, ScopeProjectId = scope.ProjectId,
                });
            shares.Setup(s => s.EvaluateAsync(It.Is<ScopeContext>(actual => SameScope(actual, scope)), architectureId,
                    It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ArchitectureShareAccessEvaluation { ArchitectureFound = true, CanRead = allowed });
        }
    }

    private static bool SameScope(ScopeContext actual, ScopeContext expected) =>
        actual.TenantId == expected.TenantId && actual.WorkspaceId == expected.WorkspaceId &&
        actual.ProjectId == expected.ProjectId;
}
