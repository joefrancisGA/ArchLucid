using ArchLucid.Core.Configuration;
using ArchLucid.KnowledgeGraph.Caching;
using ArchLucid.KnowledgeGraph.Configuration;
using ArchLucid.Persistence.Coordination.Caching;

using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

using KnowledgeGraphProjectionCacheOptions = ArchLucid.KnowledgeGraph.Configuration.KnowledgeGraphProjectionCacheOptions;

namespace ArchLucid.Host.Composition.Startup.Modules;

/// <summary>Shared graph projection cache used by the evidence, governance, and authority capabilities.</summary>
internal static class GraphProjectionCachingCompositionRegistrar
{
    private const string GraphProjectionMemoryCacheKey = "GraphProjection";

    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<KnowledgeGraphProjectionCacheOptions>(
            configuration.GetSection(KnowledgeGraphProjectionCacheOptions.SectionName));
        services.AddSingleton<IValidateOptions<KnowledgeGraphProjectionCacheOptions>, KnowledgeGraphProjectionCacheOptionsValidator>();
        services.TryAddSingleton<IMemoryCache>(_ => new MemoryCache(new MemoryCacheOptions { SizeLimit = 1000 }));
        // Projection entries are sized in bytes, independently of other uses of the shared cache.
        services.TryAddKeyedSingleton<IMemoryCache>(
            GraphProjectionMemoryCacheKey, static (provider, _) => CreateMemoryCache(provider));
        // The storage registrar has already selected any Redis implementation.
        services.TryAddSingleton<IGraphProjectionCacheInvalidationBroadcaster>(
            NullGraphProjectionCacheInvalidationBroadcaster.Instance);
        services.TryAddSingleton<IGraphSnapshotProjectionCache>(CreateProjectionCache);
    }

    private static MemoryCache CreateMemoryCache(IServiceProvider provider)
    {
        KnowledgeGraphProjectionCacheOptions options =
            provider.GetRequiredService<IOptionsMonitor<KnowledgeGraphProjectionCacheOptions>>().CurrentValue;
        long sizeLimit = Math.Max(
            2 * KnowledgeGraphProjectionCacheOptions.DefaultMaxSingleEntryBytes,
            options.MaxSingleEntryBytes);

        return new MemoryCache(new MemoryCacheOptions { SizeLimit = sizeLimit });
    }

    private static IGraphSnapshotProjectionCache CreateProjectionCache(IServiceProvider provider)
    {
        IConfiguration configuration = provider.GetRequiredService<IConfiguration>();
        IOptionsMonitor<KnowledgeGraphProjectionCacheOptions> monitor =
            provider.GetRequiredService<IOptionsMonitor<KnowledgeGraphProjectionCacheOptions>>();
        KnowledgeGraphProjectionCacheOptions options = monitor.CurrentValue;

        if (!options.Enabled)
            return NonCachingGraphSnapshotProjectionCache.Instance;

        HotPathCacheOptions hotPath = configuration.GetSection(HotPathCacheOptions.SectionName).Get<HotPathCacheOptions>()
            ?? new HotPathCacheOptions();
        bool redisConfigured = !string.IsNullOrWhiteSpace(options.RedisConnectionString)
            || !string.IsNullOrWhiteSpace(configuration["HotPathCache:RedisConnectionString"])
            || !string.IsNullOrWhiteSpace(configuration["LlmCompletionCache:RedisConnectionString"]);
        GraphProjectionCacheBackend effectiveBackend = GraphProjectionCacheProviderResolver.ResolveEffectiveBackend(
            options, hotPath.ExpectedApiReplicaCount, redisConfigured);

        if (options.Backend == GraphProjectionCacheBackend.Distributed || effectiveBackend == GraphProjectionCacheBackend.Distributed)
        {
            return new GraphSnapshotProjectionDistributedCache(
                provider.GetRequiredService<IDistributedCache>(),
                monitor,
                provider.GetRequiredService<IGraphProjectionCacheInvalidationBroadcaster>());
        }

        IMemoryCache memoryCache = provider.GetRequiredKeyedService<IMemoryCache>(GraphProjectionMemoryCacheKey);
        return new GraphSnapshotProjectionMemoryCache(memoryCache, monitor);
    }
}
