using ArchLucid.Core.IntegrationSecrets;
using ArchLucid.Core.Secrets;

namespace ArchLucid.Host.Composition.Secrets;

internal static class SecretProviderBackendResolver
{
    internal static ISecretProvider CreateSecretProvider(
        IServiceProvider serviceProvider,
        ArchLucidSecretOptions options,
        IEnumerable<ISecretProviderBackend> backends)
    {
        ISecretProviderBackend backend = Resolve(backends, options.Provider);

        return backend.CreateSecretProvider(serviceProvider, options);
    }

    internal static IIntegrationSecretWriter CreateIntegrationSecretWriter(
        IServiceProvider serviceProvider,
        ArchLucidSecretOptions options,
        IEnumerable<ISecretProviderBackend> backends)
    {
        ISecretProviderBackend backend = Resolve(backends, options.Provider);

        return backend.CreateIntegrationSecretWriter(serviceProvider, options);
    }

    private static ISecretProviderBackend Resolve(IEnumerable<ISecretProviderBackend> backends, SecretProviderKind kind)
    {
        ISecretProviderBackend? match = backends.FirstOrDefault(backend => backend.Kind == kind);

        if (match is null)
        {
            throw new InvalidOperationException(
                $"No {nameof(ISecretProviderBackend)} is registered for SecretProviderKind.{kind}.");
        }

        return match;
    }
}