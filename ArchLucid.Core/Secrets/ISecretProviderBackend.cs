using ArchLucid.Core.IntegrationSecrets;

namespace ArchLucid.Core.Secrets;

/// <summary>
///     Composition-only backend seam for <see cref="SecretProviderKind" /> values. Adding a third kind registers a new
///     backend in host composition without branching product call sites on Key Vault types.
/// </summary>
public interface ISecretProviderBackend
{
    SecretProviderKind Kind
    {
        get;
    }

    ISecretProvider CreateSecretProvider(IServiceProvider serviceProvider, ArchLucidSecretOptions options);

    IIntegrationSecretWriter CreateIntegrationSecretWriter(IServiceProvider serviceProvider, ArchLucidSecretOptions options);
}