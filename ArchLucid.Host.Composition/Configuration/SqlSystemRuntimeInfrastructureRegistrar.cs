using Polly;

using ArchLucid.Core.Configuration;
using ArchLucid.Core.Resilience;
using ArchLucid.Persistence.Resilience;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Tenancy;

using Microsoft.Extensions.Caching.Memory;

namespace ArchLucid.Host.Composition.Configuration;

/// <summary>
///     Control-plane SQL: system catalog factory, tenant database bindings, resolver, and catalog provisioning.
/// </summary>
internal static class SqlSystemRuntimeInfrastructureRegistrar
{
    public static void Register(
        IServiceCollection services,
        string connectionString,
        string effectiveSystemConnectionString,
        bool enforceServerCertificateTrust)
    {
        services.AddSingleton<ISystemSqlConnectionFactory>(sp =>
        {
            SqlOpenResilienceOptions sqlOpenOpts = sp.GetRequiredService<IOptions<SqlOpenResilienceOptions>>().Value;
            ResiliencePipeline pipeline = SqlOpenResilienceDefaults.BuildSqlOpenRetryPipeline(
                sp.GetRequiredService<ILogger<DedicatedSystemSqlConnectionFactory>>(),
                sqlOpenOpts.MaxRetryAttempts,
                TimeSpan.FromMilliseconds(sqlOpenOpts.BaseDelayMilliseconds));

            return new DedicatedSystemSqlConnectionFactory(
                effectiveSystemConnectionString,
                pipeline,
                enforceServerCertificateTrust);
        });

        services.AddSingleton<IProviderQualityStateStore, SqlProviderQualityStateStore>();
        services.AddScoped<ITenantDatabaseBindingRepository, DapperTenantDatabaseBindingRepository>();
        services.AddScoped<ITenantCatalogMigrationRepository, DapperTenantCatalogMigrationRepository>();
        services.AddScoped<IWarmTenantCatalogStandbyRepository, DapperWarmTenantCatalogStandbyRepository>();
        services.AddScoped<IWarmTenantCatalogReplenishService, WarmTenantCatalogReplenishService>();
        services.AddScoped<ITenantDatabaseResolver>(sp =>
        {
            var topology = sp.GetRequiredService<IOptionsMonitor<SqlTopologyOptions>>();
            var resolver = new TenantDatabaseResolver(
                sp.GetRequiredService<ITenantDatabaseBindingRepository>(),
                sp.GetRequiredService<IMemoryCache>(),
                topology,
                sp.GetRequiredService<IOptionsMonitor<ArchLucidPersistenceOptions>>(),
                connectionString,
                enforceServerCertificateTrust);
            return new CatalogGuardedTenantDatabaseResolver(
                resolver, sp.GetRequiredService<ISystemSqlConnectionFactory>(), topology);
        });

        services.AddScoped<ITenantSecureNowCatalogDatabaseResolver>(sp =>
            new TenantSecureNowCatalogDatabaseResolver(
                sp.GetRequiredService<ITenantDatabaseBindingRepository>(),
                sp.GetRequiredService<IMemoryCache>(),
                sp.GetRequiredService<IOptionsMonitor<SqlTopologyOptions>>(),
                enforceServerCertificateTrust));

        services.AddScoped<ITenantSqlCatalogProvisioner, SqlTenantSqlCatalogProvisioner>();
        services.AddSingleton<ISecureNowTenantCatalogConnectionResolver, SecureNowTenantCatalogConnectionResolver>();
        services.AddScoped<ISqlSecureNowCatalogProvisioner, SqlSecureNowCatalogProvisioner>();
    }
}
