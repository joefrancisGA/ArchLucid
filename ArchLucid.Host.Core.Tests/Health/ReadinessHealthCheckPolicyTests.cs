using ArchLucid.Host.Core.Health;

using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace ArchLucid.Host.Core.Tests.Health;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ReadinessHealthCheckPolicyTests
{
    [Theory]
    [InlineData(null, StatusCodes.Status200OK)]
    [InlineData("false", StatusCodes.Status200OK)]
    [InlineData("true", StatusCodes.Status503ServiceUnavailable)]
    public async Task Vector_store_failure_affects_routing_only_when_required(string? setting, int expectedStatus)
    {
        Dictionary<string, string?> settings = new();
        if (setting is not null)
            settings["Retrieval:VectorStoreHealthCheck:FailReadinessWhenUnavailable"] = setting;
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        ServiceCollection services = new();
        services.AddLogging();
        services.AddHealthChecks()
            .AddCheck("database", static () => HealthCheckResult.Healthy(), tags: [ReadinessTags.Ready])
            .AddCheck(VectorStoreHealthCheck.RegistrationName,
                static () => HealthCheckResult.Degraded("Fixture vector store unavailable."),
                tags: [ReadinessTags.Ready]);
        await using ServiceProvider provider = services.BuildServiceProvider();
        HealthCheckOptions options = new()
        {
            Predicate = check => ArchLucidReadinessHealthCheckOptions.ShouldInclude(check, configuration),
            ResultStatusCodes = ArchLucidReadinessHealthCheckOptions.ReadyEndpointResultStatusCodes,
        };
        HealthCheckMiddleware middleware = new(
            static _ => Task.CompletedTask, Options.Create(options), provider.GetRequiredService<HealthCheckService>());

        DefaultHttpContext context = new() { RequestServices = provider };
        await middleware.InvokeAsync(context);

        Assert.Equal(expectedStatus, context.Response.StatusCode);
    }

    [Fact]
    public void Other_checks_still_follow_the_readiness_tag()
    {
        IConfiguration configuration = new ConfigurationBuilder().Build();

        Assert.True(ArchLucidReadinessHealthCheckOptions.ShouldInclude(CreateRegistration("database", ReadinessTags.Ready), configuration));
        Assert.False(ArchLucidReadinessHealthCheckOptions.ShouldInclude(CreateRegistration("liveness", ReadinessTags.Live), configuration));
    }

    private static HealthCheckRegistration CreateRegistration(string name, string tag) =>
        new(name, _ => throw new InvalidOperationException("The selection policy does not invoke the check."), null, [tag]);
}
