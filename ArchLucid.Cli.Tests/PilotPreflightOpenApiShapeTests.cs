using System.Net;

using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class PilotPreflightOpenApiShapeTests
{
    [Theory]
    [InlineData("[]", false)]
    [InlineData("null", false)]
    [InlineData("{\"openapi\":\"3.0.1\",\"info\":42}", false)]
    [InlineData("{\"openapi\":\"3.0.1\"}", true)]
    [InlineData("{\"openapi\":\"3.0.1\",\"info\":{\"version\":\"v1\"}}", true)]
    public async Task RunAsync_records_openapi_shape_and_keeps_other_checks(string body, bool expectedPass)
    {
        using HttpClient http = new(new OpenApiHandler(body)) { BaseAddress = new Uri("http://localhost/") };

        PilotPreflightReport report = await new PilotPreflightRunner(http)
            .RunAsync("http://localhost", [], new PilotPreflightOptions { IncludeItsm = true });

        PilotPreflightStepResult check = Assert.Single(report.Steps, step => step.Name == "openapi/v1.json");
        Assert.Equal(expectedPass ? PilotPreflightDisposition.Pass : PilotPreflightDisposition.Block, check.Disposition);
        Assert.Equal(expectedPass, report.AllBlockingPassed);
        Assert.Contains(report.Steps, step => step.Name == "itsm-health" && step.Passed);
    }

    private sealed class OpenApiHandler(string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(request.RequestUri?.AbsolutePath == "/openapi/v1.json" ? body : "{}"),
            });
    }
}
