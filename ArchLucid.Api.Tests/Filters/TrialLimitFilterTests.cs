using System.Text.Json;

using ArchLucid.Api.ProblemDetails;
using ArchLucid.Core.Tenancy;

using FluentAssertions;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Api.Tests.Filters;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class TrialLimitFilterTests
{
    [Theory]
    [InlineData(TrialLimitReason.Expired, 0, "Expired")]
    [InlineData(TrialLimitReason.RunsExceeded, 7, "RunsExceeded")]
    [InlineData(TrialLimitReason.SeatsExceeded, 7, "SeatsExceeded")]
    public async Task Trial_limit_writer_returns_402_as_problem_json(
        TrialLimitReason reason, int daysRemaining, string expectedReason)
    {
        using ServiceProvider services = new ServiceCollection().BuildServiceProvider();
        await using MemoryStream body = new();
        DefaultHttpContext http = new()
        {
            RequestServices = services,
            TraceIdentifier = "test-correlation",
            Response = { Body = body }
        };
        http.Request.Path = "/v1/runs";

        await TrialLimitProblemResponse.WriteResponseAsync(http, new TrialLimitExceededException(reason, daysRemaining));

        http.Response.StatusCode.Should().Be(StatusCodes.Status402PaymentRequired);
        http.Response.ContentType.Should().Be("application/problem+json");
        body.Position = 0;
        using JsonDocument document = await JsonDocument.ParseAsync(body);
        JsonElement root = document.RootElement;
        root.GetProperty("status").GetInt32().Should().Be(StatusCodes.Status402PaymentRequired);
        root.GetProperty("type").GetString().Should().Be(ProblemTypes.TrialExpired);
        root.GetProperty("errorCode").GetString().Should().Be("TRIAL_LIMIT_EXCEEDED");
        root.GetProperty("trialReason").GetString().Should().Be(expectedReason);
        root.GetProperty("daysRemaining").GetInt32().Should().Be(daysRemaining);
        root.GetProperty("correlationId").GetString().Should().Be("test-correlation");
        root.GetProperty("instance").GetString().Should().Be("/v1/runs");
    }

    [SkippableFact]
    public void Trial_limit_problem_json_contains_required_extensions()
    {
        DefaultHttpContext http = new() { TraceIdentifier = "test-correlation" };
        TrialLimitExceededException ex = new(TrialLimitReason.Expired, 0);

        ObjectResult result = TrialLimitProblemResponse.CreateResult(ex, "/v1/runs", http);

        result.StatusCode.Should().Be(402);
        Microsoft.AspNetCore.Mvc.ProblemDetails? problem = result.Value as Microsoft.AspNetCore.Mvc.ProblemDetails;
        problem.Should().NotBeNull();
        problem.Type.Should().Be(ProblemTypes.TrialExpired);

        string json = JsonSerializer.Serialize(problem,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        using JsonDocument doc = JsonDocument.Parse(json);
        JsonElement root = doc.RootElement;

        root.GetProperty("correlationId").GetString().Should().NotBeNullOrEmpty();
        root.GetProperty("traceCompleteness").GetProperty("totalFindings").GetInt32().Should().Be(0);
        root.GetProperty("traceCompleteness").GetProperty("overallCompletenessRatio").GetDouble().Should().Be(0);
        root.GetProperty("trialReason").GetString().Should().Be("Expired");
        root.GetProperty("daysRemaining").GetInt32().Should().Be(0);
    }
}
