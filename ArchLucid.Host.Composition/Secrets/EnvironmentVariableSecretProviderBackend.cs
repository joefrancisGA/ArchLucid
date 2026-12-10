using ArchLucid.Core.IntegrationSecrets;
using ArchLucid.Core.Secrets;
using ArchLucid.Host.Core.Configuration.IntegrationSecrets;
using ArchLucid.Host.Core.Configuration.Secrets;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Host.Composition.Secrets;

internal sealed class EnvironmentVariableSecretProviderBackend : ISecretProviderBackend
{
    public SecretProviderKind Kind => SecretProviderKind.EnvironmentVariable;

    public ISecretProvider CreateSecretProvider(IServiceProvider serviceProvider, ArchLucidSecretOptions options)
    {
        ISecretProvider inner = new EnvironmentVariableSecretProvider(serviceProvider.GetRequiredService<IConfiguration>());
        InMemoryIntegrationSecretStore overlay = serviceProvider.GetRequiredService<InMemoryIntegrationSecretStore>();

        return new CompositeSecretProvider(inner, overlay);
    }

    public IIntegrationSecretWriter CreateIntegrationSecretWriter(
        IServiceProvider serviceProvider,
        ArchLucidSecretOptions options)
    {
        return new InMemoryIntegrationSecretWriter(serviceProvider.GetRequiredService<InMemoryIntegrationSecretStore>());
    }
}