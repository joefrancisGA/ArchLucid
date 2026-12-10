using ArchLucid.Core.Configuration;
using ArchLucid.Core.IntegrationSecrets;
using ArchLucid.Core.Secrets;
using ArchLucid.Host.Composition.Secrets;
using ArchLucid.Host.Core.Configuration.IntegrationSecrets;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ArchLucid.Host.Composition.Startup;

public static partial class ServiceCollectionExtensions
{
    private static void RegisterTenancyBillingSecrets(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ArchLucidSecretOptions>(configuration.GetSection(ArchLucidSecretOptions.SectionName));
        services.Configure<IntegrationsAtlassianOAuthOptions>(
            configuration.GetSection(IntegrationsAtlassianOAuthOptions.SectionName));

        services.AddSingleton<InMemoryIntegrationSecretStore>();
        services.AddSingleton<ISecretProviderBackend, KeyVaultSecretProviderBackend>();
        services.AddSingleton<ISecretProviderBackend, EnvironmentVariableSecretProviderBackend>();

        services.AddSingleton<ISecretProvider>(sp =>
        {
            ArchLucidSecretOptions options = sp.GetRequiredService<IOptions<ArchLucidSecretOptions>>().Value;

            return SecretProviderBackendResolver.CreateSecretProvider(
                sp,
                options,
                sp.GetServices<ISecretProviderBackend>());
        });

        services.AddSingleton<IIntegrationSecretWriter>(sp =>
        {
            ArchLucidSecretOptions options = sp.GetRequiredService<IOptions<ArchLucidSecretOptions>>().Value;

            return SecretProviderBackendResolver.CreateIntegrationSecretWriter(
                sp,
                options,
                sp.GetServices<ISecretProviderBackend>());
        });
    }
}
