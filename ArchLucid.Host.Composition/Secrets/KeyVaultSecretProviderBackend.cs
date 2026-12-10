using ArchLucid.Core.IntegrationSecrets;
using ArchLucid.Core.Secrets;
using ArchLucid.Host.Core.Configuration.IntegrationSecrets;
using ArchLucid.Host.Core.Configuration.Secrets;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ArchLucid.Host.Composition.Secrets;

internal sealed class KeyVaultSecretProviderBackend : ISecretProviderBackend
{
    public SecretProviderKind Kind => SecretProviderKind.KeyVault;

    public ISecretProvider CreateSecretProvider(IServiceProvider serviceProvider, ArchLucidSecretOptions options)
    {
        return new KeyVaultSecretProvider(
            Options.Create(options),
            serviceProvider.GetRequiredService<IMemoryCache>());
    }

    public IIntegrationSecretWriter CreateIntegrationSecretWriter(
        IServiceProvider serviceProvider,
        ArchLucidSecretOptions options)
    {
        return new KeyVaultIntegrationSecretWriter(
            Options.Create(options),
            serviceProvider.GetRequiredService<IMemoryCache>());
    }
}