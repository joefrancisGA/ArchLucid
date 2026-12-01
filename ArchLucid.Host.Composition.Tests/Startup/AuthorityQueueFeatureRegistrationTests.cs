using ArchLucid.Core.Configuration;
using ArchLucid.Host.Composition.Startup;
using ArchLucid.Host.Core.Authority;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Host.Composition.Tests.Startup;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AuthorityQueueFeatureRegistrationTests
{
    [Theory]
    [InlineData("Sql", "true", true)]
    [InlineData("Sql", "false", false)]
    [InlineData("Sql", null, true)]
    [InlineData("InMemory", "true", false)]
    public async Task Authority_queue_honors_the_documented_override(
        string storageProvider,
        string? configuredFlag,
        bool expectedQueue)
    {
        Dictionary<string, string?> settings = new()
        {
            ["ArchLucid:StorageProvider"] = storageProvider,
            ["FeatureManagement:UnrelatedFeature"] = "true",
        };
        if (configuredFlag is not null)
            settings["FeatureManagement:FeatureFlags:AsyncAuthorityPipeline"] = configuredFlag;
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        ServiceCollection services = new();
        services.AddLogging();
        services.AddArchLucidFeatureManagement(configuration);
        using ServiceProvider provider = services.BuildServiceProvider();

        IFeatureFlags flags = provider.GetRequiredService<IFeatureFlags>();
        FeatureManagementAuthorityPipelineModeResolver resolver = new(flags, configuration);
        Assert.Equal(expectedQueue, await resolver.ShouldQueueContextAndGraphStagesAsync());
        Assert.True(await flags.IsEnabledAsync("UnrelatedFeature"));
    }
}
