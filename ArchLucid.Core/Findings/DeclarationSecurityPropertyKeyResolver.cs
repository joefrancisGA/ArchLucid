namespace ArchLucid.Core.Findings;

/// <summary>
///     Resolves declaration property bags across Terraform snake_case, compacted <c>tf.*</c> keys, and ARM camelCase aliases.
/// </summary>
public static class DeclarationSecurityPropertyKeyResolver
{
    private static readonly Dictionary<string, string[]> LogicalNameToCandidateKeys =
        new(StringComparer.Ordinal)
        {
            [DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess] =
            [
                "tf.public_network_access",
                "tf.public_network_access_enabled",
                "tf.publicnetworkaccess",
                "tf.publicly_accessible",
                "tf.publiclyaccessible",
                "tf.ipv4_enabled",
                "tf.ipv4enabled",
                "ipv4Enabled",
                "tf.enable_public_access",
                "tf.enablepublicaccess",
                "tf.internetaccessenabled",
                "tf.internet_access_enabled",
                "tf.networkaccessenabled",
                "tf.network_access_enabled",
                "enablePublicAccess",
                "publicNetworkAccess",
                "publiclyAccessible",
            ],
            [DeclarationSecurityPropertyLogicalNames.AllowBlobPublicAccess] =
            [
                "tf.allow_blob_public_access",
                "tf.allowblobpublicaccess",
                "tf.allow_nested_items_to_be_public",
                "allowBlobPublicAccess",
            ],
            [DeclarationSecurityPropertyLogicalNames.HttpsOnly] =
            [
                "tf.https_only",
                "tf.httpsonly",
                "httpsOnly",
                "tf.require_ssl",
                "tf.requiressl",
                "requireSsl",
                "tf.supports_https_traffic_only",
                "tf.supportshttpstrafficonly",
                "tf.https_traffic_only_enabled",
                "tf.enable_https_traffic_only",
                "tf.enablehttpstrafficonly",
                "supportsHttpsTrafficOnly",
            ],
            [DeclarationSecurityPropertyLogicalNames.MinimumTlsVersion] =
            [
                "tf.minimum_tls_version",
                "tf.minimumtlsversion",
                "minimumTlsVersion",
                "tf.minimal_tls_version",
                "tf.minimaltlsversion",
                "minimalTlsVersion",
                "tf.min_tls_version",
                "minTlsVersion",
            ],
            [DeclarationSecurityPropertyLogicalNames.SslEnforcementEnabled] =
            [
                "tf.ssl_enforcement_enabled",
                "tf.ssl_enforcement",
                "tf.sslenforcement",
                "tf.sslenforcementenabled",
                "sslEnforcementEnabled",
            ],
            [DeclarationSecurityPropertyLogicalNames.IngressBlob] =
            [
                "tf.ingress",
                "tf.network_rules",
                "tf.networkrules",
                "tf.networkacls",
                "tf.network_acls",
                "tf.ipsecurityrestrictions",
                "tf.ip_security_restrictions",
            ],
            [DeclarationSecurityPropertyLogicalNames.StorageEncrypted] =
            [
                "tf.storage_encrypted",
                "tf.storageencrypted",
                "tf.encryption_enabled",
                "tf.encryptionenabled",
                "encryptionEnabled",
                "storageEncrypted",
            ],
            [DeclarationSecurityPropertyLogicalNames.NetworkAclDefaultAction] =
            [
                "tf.defaultaction",
                "tf.default_action",
                "defaultAction",
                "tf.networkacls",
                "tf.network_acls",
                "tf.network_rules",
                "tf.networkrules",
            ],
            [DeclarationSecurityPropertyLogicalNames.K8sPrivileged] =
            [
                "k8s.privileged",
                "privileged",
            ],
            [DeclarationSecurityPropertyLogicalNames.K8sHostNetwork] =
            [
                "k8s.hostnetwork",
                "k8s.hostNetwork",
                "hostNetwork",
            ],
        };

    public static bool TryGet(
        IReadOnlyDictionary<string, string> properties,
        string logicalName,
        out string? canonicalKey,
        out string? value)
    {
        ArgumentNullException.ThrowIfNull(properties);

        if (string.IsNullOrWhiteSpace(logicalName))
        {
            canonicalKey = null;
            value = null;

            return false;
        }

        if (!LogicalNameToCandidateKeys.TryGetValue(logicalName, out string[]? candidates))
        {
            canonicalKey = null;
            value = null;

            return false;
        }

        foreach (string candidate in candidates)
        {
            if (TryGetDirect(properties, candidate, out string? directValue))
            {
                canonicalKey = candidate;
                value = directValue;

                return true;
            }
        }

        canonicalKey = null;
        value = null;

        return false;
    }

    private static bool TryGetDirect(
        IReadOnlyDictionary<string, string> properties,
        string key,
        out string? value)
    {
        foreach (KeyValuePair<string, string> entry in properties)
        {
            if (!string.Equals(entry.Key, key, StringComparison.OrdinalIgnoreCase))
                continue;

            if (string.IsNullOrWhiteSpace(entry.Value))
                continue;

            value = entry.Value.Trim();

            return true;
        }

        value = null;

        return false;
    }
}
