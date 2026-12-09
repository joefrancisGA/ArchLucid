using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Host.Composition.Caching;
using ArchLucid.Host.Composition.Startup;
using ArchLucid.Host.Core.Hosting;
using ArchLucid.KnowledgeGraph.Caching;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Host.Composition.Tests.Startup;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class PlatformGraphProjectionCacheRegistrationTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Platform_supplies_the_configured_cache_once_with_or_without_authority(bool enabled, bool includeAuthority)
    {
        IConfiguration configuration = CreateConfiguration(enabled, "Memory");
        ServiceCollection services = [];
        services.AddSingleton(configuration);
        services.AddPlatformCapability(configuration, ArchLucidHostingRole.Api);

        if (includeAuthority)
            services.AddAuthorityCapability(configuration, ArchLucidHostingRole.Api);

        using ServiceProvider provider = services.BuildServiceProvider();
        IGraphSnapshotProjectionCache cache = Assert.Single(provider.GetServices<IGraphSnapshotProjectionCache>());

        if (enabled)
            Assert.IsType<GraphSnapshotProjectionMemoryCache>(cache);
        else
            Assert.Same(NonCachingGraphSnapshotProjectionCache.Instance, cache);
    }

    [Fact]
    public void Redis_projection_invalidation_is_not_shadowed_by_the_platform_fallback()
    {
        IConfiguration configuration = CreateConfiguration(true, "Distributed");
        ServiceCollection services = [];
        services.AddPlatformCapability(configuration, ArchLucidHostingRole.Api);

        ServiceDescriptor broadcaster = Assert.Single(
            services, descriptor => descriptor.ServiceType == typeof(IGraphProjectionCacheInvalidationBroadcaster));
        Assert.Equal(typeof(RedisGraphProjectionCacheInvalidationBroadcaster), broadcaster.ImplementationType);
    }

    private static IConfiguration CreateConfiguration(bool enabled, string backend) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ArchLucid:StorageProvider"] = "InMemory",
            ["AgentExecution:Mode"] = "Simulator",
            ["ArchLucid:KnowledgeGraph:ProjectionCache:Enabled"] = enabled.ToString(),
            ["ArchLucid:KnowledgeGraph:ProjectionCache:Backend"] = backend,
            ["ArchLucid:KnowledgeGraph:ProjectionCache:RedisConnectionString"] = "localhost:6379"
        }).Build();
}
