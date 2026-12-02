using System.Net;
using System.Text.Json;

using ArchLucid.Core.Scoping;
using ArchLucid.Host.Core.ProblemDetails;
using ArchLucid.Host.Core.Startup;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ArchLucid.Host.Core.Tests.Startup;

[Trait("Category", "Integration")]
public sealed class WorkerHostPipelineResponseTests
{
    [Fact]
    public async Task Unhandled_worker_exception_returns_problem_json()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(
            new WebApplicationOptions { EnvironmentName = Environments.Development, Args = [] });
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
        builder.Services.AddHealthChecks();
        builder.Services.AddSingleton<IScopeContextProvider, TestScopeContextProvider>();

        await using WebApplication app = builder.Build();
        app.UseArchLucidWorkerPipeline();
        app.MapGet("/synthetic-failure", (Func<IResult>)(static () => throw new InvalidOperationException("fixture only")));
        using CancellationTokenSource deadline = new(TimeSpan.FromSeconds(20));
        await app.StartAsync(deadline.Token);

        using HttpClient client = new(new HttpClientHandler { UseProxy = false })
        {
            BaseAddress = new Uri(app.Urls.Single(), UriKind.Absolute),
        };
        using HttpResponseMessage response = await client.GetAsync("/synthetic-failure", deadline.Token);
        using JsonDocument problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync(deadline.Token));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(ProblemTypes.InternalError, problem.RootElement.GetProperty("type").GetString());
        Assert.Equal(500, problem.RootElement.GetProperty("status").GetInt32());
        Assert.True(problem.RootElement.TryGetProperty("traceId", out _));
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private sealed class TestScopeContextProvider : IScopeContextProvider
    {
        public ScopeContext GetCurrentScope() => new();
    }
}
