using ArchLucid.Core.Configuration;
using ArchLucid.Core.Secrets;
using ArchLucid.Host.Core.Configuration;

namespace ArchLucid.Host.Core.Startup.Validation.Rules;

/// <summary>Validates bindings for the explicitly selected SecureNow hosting mode before a host starts.</summary>
internal static class SecureNowHostingBindingRules
{
    private const string HostingKey = "SecureNow:Hosting";

    public static void Collect(IConfiguration configuration, ArchLucidOptions storage, List<string> errors)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(errors);
        string? mode = configuration[HostingKey]?.Trim();

        if (mode is null || mode.Equals("ArchLucidHosted", StringComparison.OrdinalIgnoreCase))
            return;

        if (!mode.Equals("InTenant", StringComparison.OrdinalIgnoreCase))
        {
            errors.Add($"{HostingKey} must be ArchLucidHosted or InTenant when set.");
            return;
        }

        SqlTopologyOptions? topology = configuration.GetSection(SqlTopologyOptions.SectionPath).Get<SqlTopologyOptions>();

        // StorageRules validates both system and tenant connection strings once this topology is selected.
        if (!ArchLucidOptions.EffectiveIsSql(storage.StorageProvider)
            || topology?.Mode != SqlTopologyMode.SystemWithPerTenantCatalogs)
            errors.Add("SecureNow:Hosting=InTenant requires durable Sql with ArchLucid:SqlTopology:Mode=SystemWithPerTenantCatalogs.");

        if (!string.Equals(configuration["ArtifactLargePayload:BlobProvider"], "AzureBlob", StringComparison.OrdinalIgnoreCase)
            || !IsHttpsEndpoint(configuration["ArtifactLargePayload:AzureBlobServiceUri"]))
            errors.Add("SecureNow:Hosting=InTenant requires ArtifactLargePayload:BlobProvider=AzureBlob and an HTTPS ArtifactLargePayload:AzureBlobServiceUri.");

        ArchLucidSecretOptions? secrets = configuration.GetSection(ArchLucidSecretOptions.SectionName).Get<ArchLucidSecretOptions>();

        if (secrets?.Provider != SecretProviderKind.KeyVault || !IsHttpsEndpoint(secrets.KeyVaultUri))
            errors.Add("SecureNow:Hosting=InTenant requires ArchLucid:Secrets:Provider=KeyVault and an HTTPS ArchLucid:Secrets:KeyVaultUri.");
    }

    private static bool IsHttpsEndpoint(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out Uri? uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && uri.Host.Length > 0
        && uri.UserInfo.Length == 0
        && uri.Query.Length == 0
        && uri.Fragment.Length == 0;
}
