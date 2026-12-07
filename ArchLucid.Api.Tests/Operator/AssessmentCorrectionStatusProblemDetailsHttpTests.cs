using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using FluentAssertions;

using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Moq;

using MvcProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace ArchLucid.Api.Tests.Operator;

[Collection("ArchLucidEnvMutation")]
[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
public sealed class AssessmentCorrectionStatusProblemDetailsHttpTests(JwtLocalSigningWebAppFactory factory)
    : IClassFixture<JwtLocalSigningWebAppFactory>
{
    [Fact]
    public async Task GetStatus_empty_assessment_id_returns_problem_details_bad_request()
    {
        ScopeContext scope = new()
        {
            TenantId = ScopeIds.DefaultTenant,
            WorkspaceId = ScopeIds.DefaultWorkspace,
            ProjectId = ScopeIds.DefaultProject,
        };
        Mock<ITenantRepository> tenants = new();
        tenants.Setup(repository => repository.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => new TenantRecord { Id = id, Tier = TenantTier.Standard });

        using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.AddSingleton(tenants.Object)));
        using HttpClient client = host.CreateClient();
        string token = JwtLocalSigningIntegrationTestTokens.MintBearerJwt(
            factory.PrivatePemForTests,
            JwtLocalSigningWebAppFactory.JwtLocalTestIssuer,
            JwtLocalSigningWebAppFactory.JwtLocalTestAudience,
            "assessment correction reader",
            [ArchLucidRoles.Reader],
            scope.TenantId,
            scope.WorkspaceId,
            scope.ProjectId);

        using HttpRequestMessage request = new(
            HttpMethod.Get,
            "/v1/operator/assessment-corrections/00000000-0000-0000-0000-000000000000?originalDescriptorSha256=sha256:deadbeef");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("x-tenant-id", scope.TenantId.ToString("D"));
        request.Headers.Add("x-workspace-id", scope.WorkspaceId.ToString("D"));
        request.Headers.Add("x-project-id", scope.ProjectId.ToString("D"));

        using HttpResponseMessage response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        MvcProblemDetails? problem = await response.Content.ReadFromJsonAsync<MvcProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Status.Should().Be((int)HttpStatusCode.BadRequest);
        problem.Type.Should().Be(ArchLucid.Host.Core.ProblemDetails.ProblemTypes.ValidationFailed);
        problem.Detail.Should().Be("Original assessment id is required.");
    }
}