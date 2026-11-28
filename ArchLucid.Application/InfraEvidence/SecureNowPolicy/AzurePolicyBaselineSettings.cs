using ArchLucid.Application.Analysis;
using ArchLucid.Core.Findings;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowPolicy;

internal static class AzurePolicyBaselineSettings
{
    internal const string BaselineInitiativeId =
        "/providers/microsoft.authorization/policysetdefinitions/48da5be7-5507-4c72-99a3-7b74141147c1";

    internal static string BaselineReference(AzurePolicyBaselineControl control) => control switch
    {
        AzurePolicyBaselineControl.StorageSecureTransfer => "blockStorageAccountInsecureTransfer",
        AzurePolicyBaselineControl.StorageAnonymousBlobAccess => "blockStorageAccountPublicAccess",
        AzurePolicyBaselineControl.StorageMinimumTls => "blockStorageAccountBelowMinimumTls",
        AzurePolicyBaselineControl.StorageSharedKey => "blockStorageAccountSharedKeyAccess",
        AzurePolicyBaselineControl.KeyVaultPublicNetwork => "blockKeyVaultPublicNetworkAccess",
        AzurePolicyBaselineControl.KeyVaultSoftDelete => "blockKeyVaultWithoutSoftDelete",
        AzurePolicyBaselineControl.KeyVaultPurgeProtection => "blockKeyVaultWithoutPurgeProtection",
        _ => throw new ArgumentOutOfRangeException(nameof(control)),
    };

    private const string BuiltInPrefix = "/providers/microsoft.authorization/policydefinitions/";

    internal static AzurePolicyBaselineControl[] ForResource(string type) => type.ToUpperInvariant() switch
    {
        "MICROSOFT.STORAGE/STORAGEACCOUNTS" =>
        [
            AzurePolicyBaselineControl.StorageSecureTransfer,
            AzurePolicyBaselineControl.StorageAnonymousBlobAccess,
            AzurePolicyBaselineControl.StorageMinimumTls,
            AzurePolicyBaselineControl.StorageSharedKey,
        ],
        "MICROSOFT.KEYVAULT/VAULTS" =>
        [
            AzurePolicyBaselineControl.KeyVaultPublicNetwork,
            AzurePolicyBaselineControl.KeyVaultSoftDelete,
            AzurePolicyBaselineControl.KeyVaultPurgeProtection,
        ],
        _ => [],
    };

    // Official Azure built-ins implementing the seven controls, not display-name or custom-policy guesses.
    internal static AzurePolicyBaselineControl? Identify(string? definitionId) =>
        ArmResourceIdNormalizer.Normalize(definitionId) switch
        {
            BuiltInPrefix + "404c3081-a854-4457-ae30-26a93ef643f9" => AzurePolicyBaselineControl.StorageSecureTransfer,
            BuiltInPrefix + "4fa4b6c0-31ca-4c0d-b10d-24b96f62a751" => AzurePolicyBaselineControl.StorageAnonymousBlobAccess,
            BuiltInPrefix + "fe83a0eb-a853-422d-aac2-1bffd182c5d0" => AzurePolicyBaselineControl.StorageMinimumTls,
            BuiltInPrefix + "8c6a50c6-9ffd-4ae7-986f-5fa6111f9a54" => AzurePolicyBaselineControl.StorageSharedKey,
            BuiltInPrefix + "405c5871-3e91-4644-8a63-58e19d68ff5b" => AzurePolicyBaselineControl.KeyVaultPublicNetwork,
            BuiltInPrefix + "1e66c121-a66a-4b1f-9b83-0fd99bf0fc2d" => AzurePolicyBaselineControl.KeyVaultSoftDelete,
            BuiltInPrefix + "0b60c0b2-2dc2-4e1c-b5c9-abbed971de53" => AzurePolicyBaselineControl.KeyVaultPurgeProtection,
            _ => null,
        };

    internal static AzurePolicyBaselineCompliance Evaluate(
        AzurePolicyBaselineControl control, IReadOnlyDictionary<string, string>? properties)
    {
        if (properties is null)
            return AzurePolicyBaselineCompliance.Unknown;

        bool? baseline = control switch
        {
            AzurePolicyBaselineControl.StorageSecureTransfer => Read(properties, ParseBoolean,
                "supportsHttpsTrafficOnly", "enableHttpsTrafficOnly") is string https ? https == "true" : null,
            AzurePolicyBaselineControl.StorageAnonymousBlobAccess => Read(properties, ParseBoolean,
                "allowBlobPublicAccess") is string publicBlob ? publicBlob == "false" : null,
            AzurePolicyBaselineControl.StorageMinimumTls => Read(properties, ParseTls, "minimumTlsVersion") is string tls
                ? tls is "1.2" or "1.3" : null,
            AzurePolicyBaselineControl.StorageSharedKey => EvaluateSharedKey(properties),
            AzurePolicyBaselineControl.KeyVaultPublicNetwork => AzureInventoryPublicNetworkAccessResolver
                .ResolvePublicAccess(properties) switch
                {
                    AzureInventoryPublicNetworkAccessResolver.ObservedPublicAccess.Disabled => true,
                    AzureInventoryPublicNetworkAccessResolver.ObservedPublicAccess.Enabled => false,
                    _ => null,
                },
            AzurePolicyBaselineControl.KeyVaultSoftDelete => Read(properties, ParseBoolean,
                "enableSoftDelete") is string softDelete ? softDelete == "true" : null,
            AzurePolicyBaselineControl.KeyVaultPurgeProtection => Read(properties, ParseBoolean,
                "enablePurgeProtection") is string purge ? purge == "true" : null,
            _ => null,
        };

        return baseline switch
        {
            true => AzurePolicyBaselineCompliance.Compliant,
            false => AzurePolicyBaselineCompliance.NonCompliant,
            _ => AzurePolicyBaselineCompliance.Unknown,
        };
    }

    internal static string? ParseTls(string value)
    {
        string version = DeclarationInventorySecurityPropertyValueComparer.ComparableToken(
            DeclarationSecurityPropertyLogicalNames.MinimumTlsVersion, value);
        return version is "1.0" or "1.1" or "1.2" or "1.3" ? version : null;
    }

    private static bool? EvaluateSharedKey(IReadOnlyDictionary<string, string> properties)
    {
        const string key = AzureInventoryStorageSharedKeyAccessResolver.AllowSharedKeyAccessPropertyKey;
        string? value = Read(properties, static raw => raw.Trim().ToUpperInvariant() switch
        {
            "TRUE" or "ENABLED" => "true",
            "FALSE" or "DISABLED" => "false",
            _ => null,
        }, key);

        // An omitted deployment setting defaults to allowed in Azure. An omitted or malformed
        // inventory value does not prove that the deployed setting was omitted.
        return value is null ? null : AzureInventoryStorageSharedKeyAccessResolver.Resolve(
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { [key] = value })
            == AzureInventoryStorageSharedKeyAccessState.Disabled;
    }

    private static string? ParseBoolean(string value) =>
        bool.TryParse(value, out bool result) ? (result ? "true" : "false") : null;

    private static string? Read(IReadOnlyDictionary<string, string> properties,
        Func<string, string?> parse, params string[] keys)
    {
        string? result = null;
        foreach (var property in properties)
        {
            string key = property.Key.StartsWith("properties.", StringComparison.OrdinalIgnoreCase)
                ? property.Key["properties.".Length..] : property.Key;
            if (!keys.Contains(key, StringComparer.OrdinalIgnoreCase))
                continue;

            string? value = parse(property.Value);
            if (value is null || (result is not null && result != value))
                return null;
            result = value;
        }

        return result;
    }
}
