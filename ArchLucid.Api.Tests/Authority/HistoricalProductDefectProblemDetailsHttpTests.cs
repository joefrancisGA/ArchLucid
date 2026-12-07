using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;

using FluentAssertions;

using MvcProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace ArchLucid.Api.Tests.Authority;

[Collection("ArchLucidEnvMutation")]
[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
public sealed class HistoricalProductDefectProblemDetailsHttpTests(JwtLocalSigningWebAppFactory factory)
    : IClassFixture<JwtLocalSigningWebAppFactory>
{
    [Fact]
    public async Task Read_unknown_defect_returns_problem_details_not_found()
    {
        ScopeContext scope = new()
        {
            TenantId = ScopeIds.DefaultTenant,
            WorkspaceId = ScopeIds.DefaultWorkspace,
            ProjectId = ScopeIds.DefaultProject,
        };
        using HttpClient client = factory.CreateClient();
        string token = factory.MintLocalBearerJwt("historical defect operator", [ArchLucidRoles.Operator]);

        using HttpRequestMessage request = new(
            HttpMethod.Get,
            $"/v1/internal/historical-product-defects/{Guid.NewGuid():D}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("x-tenant-id", scope.TenantId.ToString("D"));
        request.Headers.Add("x-workspace-id", scope.WorkspaceId.ToString("D"));
        request.Headers.Add("x-project-id", scope.ProjectId.ToString("D"));

        using HttpResponseMessage response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        MvcProblemDetails? problem = await response.Content.ReadFromJsonAsync<MvcProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Status.Should().Be((int)HttpStatusCode.NotFound);
        problem.Type.Should().Be(ArchLucid.Host.Core.ProblemDetails.ProblemTypes.ResourceNotFound);
        problem.Detail.Should().Be("Historical product defect was not found.");
    }
}