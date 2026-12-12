namespace ArchLucid.Core.InfraEvidence;

/// <summary>
///     Resolves <c>disableLocalAuth</c> on Azure resources that gate account-key data-plane access.
/// </summary>
public static class AzureInventoryDisableLocalAuthResolver
{
    public const string DisableLocalAuthPropertyKey = "disableLocalAuth";

    public static AzureInventoryDisableLocalAuthPosture Resolve(IReadOnlyDictionary<string, string>? properties)
    {
        if (properties is null || properties.Count == 0)
        {
            return AzureInventoryDisableLocalAuthPosture.LocalAuthAllowedPlatformDefault;
        }

        if (!TryReadDisableLocalAuth(properties, out bool? disabled))
        {
            return AzureInventoryDisableLocalAuthPosture.LocalAuthAllowedPlatformDefault;
        }

        if (!disabled.HasValue)
        {
            return AzureInventoryDisableLocalAuthPosture.LocalAuthAllowedPlatformDefault;
        }

        return disabled.Value
            ? AzureInventoryDisableLocalAuthPosture.LocalAuthDisabled
            : AzureInventoryDisableLocalAuthPosture.LocalAuthEnabled;
    }

    public static bool PermitsListKeysConversion(AzureInventoryDisableLocalAuthPosture posture) =>
        posture is not AzureInventoryDisableLocalAuthPosture.LocalAuthDisabled;

    public static string QualifierForListKeysConversion(
        AzureInventoryDisableLocalAuthPosture posture,
        string enabledQualifier,
        string platformDefaultQualifier)
    {
        return posture switch
        {
            AzureInventoryDisableLocalAuthPosture.LocalAuthEnabled => enabledQualifier,
            AzureInventoryDisableLocalAuthPosture.LocalAuthAllowedPlatformDefault => platformDefaultQualifier,
            _ => throw new InvalidOperationException("Qualifier requested for a posture that does not permit list-keys conversion."),
        };
    }

    private static bool TryReadDisableLocalAuth(IReadOnlyDictionary<string, string> properties, out bool? disabled)
    {
        disabled = null;

        if (TryReadProperty(properties, DisableLocalAuthPropertyKey, out string? direct)
            && bool.TryParse(direct, out bool directValue))
        {
            if (disabled.HasValue && disabled.Value != directValue)
            {
                disabled = null;
                return false;
            }

            disabled = directValue;
        }

        if (TryReadProperty(properties, "properties.disableLocalAuth", out string? nested)
            && bool.TryParse(nested, out bool nestedValue))
        {
            if (disabled.HasValue && disabled.Value != nestedValue)
            {
                disabled = null;
                return false;
            }

            disabled = nestedValue;
        }

        return disabled.HasValue;
    }

    private static bool TryReadProperty(
        IReadOnlyDictionary<string, string> properties,
        string key,
        out string? value)
    {
        if (properties.TryGetValue(key, out string? direct))
        {
            value = direct;
            return true;
        }

        foreach (KeyValuePair<string, string> entry in properties)
        {
            if (entry.Key.Equals(key, StringComparison.OrdinalIgnoreCase))
            {
                value = entry.Value;
                return true;
            }
        }

        value = null;
        return false;
    }
}