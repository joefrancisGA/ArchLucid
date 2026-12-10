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
        // Take(2) allows us to detect duplicates without enumerating the whole sequence unnecessarily.
        List<ISecretProviderBackend> matches = backends
            .Where(backend => backend.Kind == kind)
            .Take(2)
            .ToList();

        if (matches.Count == 0)
        {
            throw new InvalidOperationException(
                $"No {nameof(ISecretProviderBackend)} is registered for SecretProviderKind.{kind}.");
        }

        if (matches.Count > 1)
        {
            string duplicateTypes = string.Join(
                ", ",
                matches.Select(b => b.GetType().FullName ?? b.GetType().Name));

            throw new InvalidOperationException(
                $"Multiple {nameof(ISecretProviderBackend)} registrations were found for SecretProviderKind.{kind}: {duplicateTypes}. " +
                $"Ensure exactly one backend is registered per {nameof(SecretProviderKind)}.");
        }

        return matches[0];
    }
}