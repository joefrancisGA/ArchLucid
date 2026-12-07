using System.Text.Json;

namespace ArchLucid.ArtifactSynthesis.Classifiers;

/// <summary>Deterministic security-baseline checks for Azure inventory <c>resources.json</c> rows (TB-2210).</summary>
public static class AzureInventorySecurityBaselineClassifier
{
    public static IReadOnlyList<InventorySecurityBaselineFinding> ClassifyFromResourcesJson(string resourcesJson)
        => ClassifyFromResourcesJson(resourcesJson, null);

    public static IReadOnlyList<InventorySecurityBaselineFinding> ClassifyFromResourcesJson(string resourcesJson,
        Action<JsonElement, InventorySecurityBaselineFinding?>? observeEvaluatedRow)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resourcesJson);

        using JsonDocument document = JsonDocument.Parse(resourcesJson);

        if (document.RootElement.ValueKind is not JsonValueKind.Array)
        {
            return [];
        }

        List<InventorySecurityBaselineFinding> findings = [];

        foreach (JsonElement row in document.RootElement.EnumerateArray())
        {
            InventorySecurityBaselineFinding? finding = TryClassifyRow(row);
            observeEvaluatedRow?.Invoke(row, finding);

            if (finding is not null)
            {
                findings.Add(finding);
            }
        }

        return findings;
    }

    private static InventorySecurityBaselineFinding? TryClassifyRow(JsonElement row)
    {
        string resourceType = ReadString(row, "resourceType");
        string resourceId = ReadString(row, "resourceId");
        bool resourceIdFromNameFallback = false;

        if (string.IsNullOrWhiteSpace(resourceId))
        {
            resourceId = ReadString(row, "name");
            resourceIdFromNameFallback = !string.IsNullOrWhiteSpace(resourceId);
        }

        if (string.IsNullOrWhiteSpace(resourceType) || string.IsNullOrWhiteSpace(resourceId))
        {
            return null;
        }

        string fallbackDisclosure = resourceIdFromNameFallback
            ? " Resource id was not stored; name was used to locate the row."
            : string.Empty;

        if (resourceType.Equals("Microsoft.MachineLearningServices/workspaces", StringComparison.OrdinalIgnoreCase))
        {
            row.TryGetProperty("properties", out JsonElement mlProperties);
            MachineLearningWorkspaceIsolationPosture mlPosture = EvaluateMachineLearningWorkspaceIsolation(mlProperties);

            if (mlPosture == MachineLearningWorkspaceIsolationPosture.SatisfiedForReviewedScope)
                return null;

            return new InventorySecurityBaselineFinding(
                resourceId,
                resourceType,
                (mlPosture == MachineLearningWorkspaceIsolationPosture.PublicNetworkEnabled
                    ? "Azure Machine Learning workspace reports public network access enabled. Review managed-network isolation and outbound approval before treating the workspace as network-isolated."
                    : mlPosture == MachineLearningWorkspaceIsolationPosture.OutboundNotRestricted
                        ? "Azure Machine Learning workspace managed network does not report approved-outbound-only isolation. Confirm managed-network settings and private endpoints for regulated workloads."
                        : "Insufficient evidence: Azure Machine Learning workspace network and identity isolation is unverified. Collect publicNetworkAccess, managed network isolation mode, and identity configuration.")
                + fallbackDisclosure,
                "network-isolation");
        }

        if (resourceType.Equals("Microsoft.ApiManagement/service", StringComparison.OrdinalIgnoreCase))
        {
            row.TryGetProperty("properties", out JsonElement apimProperties);
            ApimCredentialPosture posture = EvaluateApiManagementCredentialPosture(apimProperties);

            if (posture == ApimCredentialPosture.SatisfiedForReviewedScope)
                return null;

            IReadOnlyList<string>? inlineNamedValueNames = posture == ApimCredentialPosture.InlineCredentialRisk
                ? CollectInlineNamedValueNames(apimProperties)
                : null;

            return new InventorySecurityBaselineFinding(
                resourceId,
                resourceType,
                (posture == ApimCredentialPosture.InlineCredentialRisk
                    ? "API Management stores named values that may include inline secrets. Prefer Key Vault references and rotate issuer credentials through your credential process; secret values were not read."
                    : posture == ApimCredentialPosture.ManagementEndpointExposed
                        ? "API Management reports a public management endpoint or missing virtual-network integration. Review exposure before concluding credential posture."
                        : "Insufficient evidence: API Management credential and network posture is unverified. Collect tier, identity, named-value binding, and management exposure settings.")
                + fallbackDisclosure,
                "api-management-credential-posture",
                inlineNamedValueNames);
        }

        if (resourceType.Equals("Microsoft.EventGrid/topics", StringComparison.OrdinalIgnoreCase)
            || resourceType.Equals("Microsoft.EventGrid/domains", StringComparison.OrdinalIgnoreCase))
        {
            row.TryGetProperty("properties", out JsonElement eventGridProperties);
            EventGridLocalAuthenticationPosture posture = EvaluateEventGridLocalAuthentication(eventGridProperties);

            if (posture == EventGridLocalAuthenticationPosture.Disabled)
                return null;

            return new InventorySecurityBaselineFinding(
                resourceId,
                resourceType,
                (posture == EventGridLocalAuthenticationPosture.Enabled
                    ? "Event Grid local authentication is enabled. Migrate publishers to Microsoft Entra authentication before disabling local authentication."
                    : "Insufficient evidence: Event Grid local authentication is unverified. Collect the explicit disableLocalAuth setting before concluding compliance.")
                + fallbackDisclosure,
                "event-grid-local-authentication");
        }

        if (!row.TryGetProperty("properties", out JsonElement properties))
        {
            return null;
        }

        if (resourceType.Equals("Microsoft.Storage/storageAccounts", StringComparison.OrdinalIgnoreCase)
            && HasBlobPublicAccessEnabled(properties))
        {
            return new InventorySecurityBaselineFinding(
                resourceId,
                resourceType,
                "Storage account allows blob public access." + fallbackDisclosure,
                "data-protection");
        }

        if (resourceType.Equals("Microsoft.Network/networkSecurityGroups", StringComparison.OrdinalIgnoreCase)
            && HasOpenAdminIngress(properties))
        {
            return new InventorySecurityBaselineFinding(
                resourceId,
                resourceType,
                "Network security group allows administrative ingress from the internet." + fallbackDisclosure,
                "network-isolation");
        }

        if (resourceType.Equals("Microsoft.Sql/servers", StringComparison.OrdinalIgnoreCase)
            && HasWeakSqlServerPosture(properties))
        {
            return new InventorySecurityBaselineFinding(
                resourceId,
                resourceType,
                "SQL server reports weak TLS posture or public network access enabled." + fallbackDisclosure,
                "encryption");
        }

        return null;
    }

    public enum EventGridLocalAuthenticationPosture
    {
        InsufficientEvidence,
        Enabled,
        Disabled,
    }

    public enum ApimCredentialPosture
    {
        InsufficientEvidence,
        ManagementEndpointExposed,
        InlineCredentialRisk,
        SatisfiedForReviewedScope,
    }

    public enum MachineLearningWorkspaceIsolationPosture
    {
        InsufficientEvidence,
        PublicNetworkEnabled,
        OutboundNotRestricted,
        SatisfiedForReviewedScope,
    }

    public static MachineLearningWorkspaceIsolationPosture EvaluateMachineLearningWorkspaceIsolation(JsonElement properties)
    {
        if (properties.ValueKind != JsonValueKind.Object)
            return MachineLearningWorkspaceIsolationPosture.InsufficientEvidence;

        bool? publicNetworkAccess = ReadNullableBool(properties, "publicNetworkAccess");
        string isolationMode = string.Empty;

        if (properties.TryGetProperty("managedNetwork", out JsonElement managedNetwork)
            && managedNetwork.ValueKind == JsonValueKind.Object)
            isolationMode = ReadString(managedNetwork, "isolationMode");

        if (publicNetworkAccess == true)
            return MachineLearningWorkspaceIsolationPosture.PublicNetworkEnabled;

        if (isolationMode.Length > 0
            && !isolationMode.Equals("AllowInternetOutbound", StringComparison.OrdinalIgnoreCase)
            && !isolationMode.Equals("AllowOnlyApprovedOutbound", StringComparison.OrdinalIgnoreCase))
            return MachineLearningWorkspaceIsolationPosture.InsufficientEvidence;

        if (isolationMode.Equals("AllowInternetOutbound", StringComparison.OrdinalIgnoreCase))
            return MachineLearningWorkspaceIsolationPosture.OutboundNotRestricted;

        bool hasIdentity = properties.TryGetProperty("identity", out JsonElement identity)
            && identity.ValueKind == JsonValueKind.Object
            && !string.IsNullOrWhiteSpace(ReadString(identity, "type"));

        if (publicNetworkAccess == false
            && isolationMode.Equals("AllowOnlyApprovedOutbound", StringComparison.OrdinalIgnoreCase)
            && hasIdentity)
            return MachineLearningWorkspaceIsolationPosture.SatisfiedForReviewedScope;

        if (!publicNetworkAccess.HasValue && isolationMode.Length == 0 && !hasIdentity)
            return MachineLearningWorkspaceIsolationPosture.InsufficientEvidence;

        if (publicNetworkAccess == false && isolationMode.Length == 0)
            return MachineLearningWorkspaceIsolationPosture.OutboundNotRestricted;

        return MachineLearningWorkspaceIsolationPosture.SatisfiedForReviewedScope;
    }

    public static ApimCredentialPosture EvaluateApiManagementCredentialPosture(JsonElement properties)
    {
        if (properties.ValueKind != JsonValueKind.Object)
            return ApimCredentialPosture.InsufficientEvidence;

        bool? publicNetworkAccess = ReadNullableBool(properties, "publicNetworkAccess");
        string virtualNetworkType = ReadString(properties, "virtualNetworkType");
        bool inlineNamedValue = false;
        bool keyVaultReferenceObserved = false;
        bool namedValuesCollectionObserved = properties.TryGetProperty("namedValues", out JsonElement namedValues)
            && namedValues.ValueKind == JsonValueKind.Array;

        if (namedValuesCollectionObserved)
        {
            foreach (JsonElement namedValue in namedValues.EnumerateArray())
            {
                if (!namedValue.TryGetProperty("properties", out JsonElement namedValueProperties))
                    continue;

                if (namedValueProperties.TryGetProperty("keyVault", out JsonElement keyVault)
                    && keyVault.ValueKind == JsonValueKind.Object
                    && !string.IsNullOrWhiteSpace(ReadString(keyVault, "secretIdentifier")))
                    keyVaultReferenceObserved = true;

                if (namedValueProperties.TryGetProperty("value", out JsonElement inline)
                    && inline.ValueKind == JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(inline.GetString()))
                    inlineNamedValue = true;
            }
        }

        if (virtualNetworkType.Length > 0
            && !virtualNetworkType.Equals("External", StringComparison.OrdinalIgnoreCase)
            && !virtualNetworkType.Equals("Internal", StringComparison.OrdinalIgnoreCase)
            && !virtualNetworkType.Equals("None", StringComparison.OrdinalIgnoreCase))
            return ApimCredentialPosture.InsufficientEvidence;

        if (publicNetworkAccess == true)
            return ApimCredentialPosture.ManagementEndpointExposed;

        if (inlineNamedValue && !keyVaultReferenceObserved)
            return ApimCredentialPosture.InlineCredentialRisk;

        bool hasIdentity = properties.TryGetProperty("identity", out JsonElement identity)
            && identity.ValueKind == JsonValueKind.Object
            && !string.IsNullOrWhiteSpace(ReadString(identity, "type"));
        bool hasNetworkEvidence = publicNetworkAccess.HasValue || virtualNetworkType.Length > 0;

        if (!namedValuesCollectionObserved)
            return ApimCredentialPosture.InsufficientEvidence;

        if (!hasIdentity || !hasNetworkEvidence)
            return ApimCredentialPosture.InsufficientEvidence;

        return ApimCredentialPosture.SatisfiedForReviewedScope;
    }

    /// <summary>Named-value identifiers with inline secret bindings; secret values are not read.</summary>
    public static IReadOnlyList<string> CollectInlineNamedValueNames(JsonElement properties)
    {
        if (properties.ValueKind != JsonValueKind.Object
            || !properties.TryGetProperty("namedValues", out JsonElement namedValues)
            || namedValues.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        List<string> names = [];

        foreach (JsonElement namedValue in namedValues.EnumerateArray())
        {
            if (!namedValue.TryGetProperty("properties", out JsonElement namedValueProperties))
                continue;

            if (!namedValueProperties.TryGetProperty("value", out JsonElement inline)
                || inline.ValueKind != JsonValueKind.String
                || string.IsNullOrWhiteSpace(inline.GetString()))
                continue;

            string name = ReadString(namedValue, "name");

            if (name.Length == 0)
                name = ReadString(namedValueProperties, "displayName");

            if (name.Length == 0)
                continue;

            names.Add(name);
        }

        return names;
    }

    public static EventGridLocalAuthenticationPosture EvaluateEventGridLocalAuthentication(JsonElement properties)
    {
        if (properties.ValueKind != JsonValueKind.Object)
            return EventGridLocalAuthenticationPosture.InsufficientEvidence;

        bool? disabled = null;

        foreach (JsonProperty property in properties.EnumerateObject())
        {
            if (!property.Name.Equals("disableLocalAuth", StringComparison.OrdinalIgnoreCase)
                && !property.Name.Equals("properties.disableLocalAuth", StringComparison.OrdinalIgnoreCase))
                continue;

            bool value;

            if (property.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
                value = property.Value.GetBoolean();
            else if (property.Value.ValueKind == JsonValueKind.String
                     && bool.TryParse(property.Value.GetString(), out bool parsed))
                value = parsed;
            else
                return EventGridLocalAuthenticationPosture.InsufficientEvidence;

            if (disabled.HasValue && disabled.Value != value)
                return EventGridLocalAuthenticationPosture.InsufficientEvidence;

            disabled = value;
        }

        return disabled switch
        {
            true => EventGridLocalAuthenticationPosture.Disabled,
            false => EventGridLocalAuthenticationPosture.Enabled,
            _ => EventGridLocalAuthenticationPosture.InsufficientEvidence,
        };
    }

    private static bool HasBlobPublicAccessEnabled(JsonElement properties)
    {
        if (!properties.TryGetProperty("allowBlobPublicAccess", out JsonElement allowBlobPublicAccess))
        {
            return false;
        }

        if (allowBlobPublicAccess.ValueKind is JsonValueKind.True)
        {
            return true;
        }

        if (allowBlobPublicAccess.ValueKind is JsonValueKind.False)
        {
            return false;
        }

        return string.Equals(allowBlobPublicAccess.GetString(), "true", StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasOpenAdminIngress(JsonElement properties)
    {
        if (!properties.TryGetProperty("securityRules", out JsonElement securityRules))
        {
            return false;
        }

        if (securityRules.ValueKind is not JsonValueKind.Array)
        {
            return false;
        }

        foreach (JsonElement rule in securityRules.EnumerateArray())
        {
            if (!IsAllowInboundAdminRule(rule))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    private static bool IsAllowInboundAdminRule(JsonElement rule)
    {
        JsonElement ruleProperties = rule;

        if (rule.TryGetProperty("properties", out JsonElement nestedProperties))
        {
            ruleProperties = nestedProperties;
        }

        string access = ReadString(ruleProperties, "access");

        if (access.Length > 0
            && !access.Equals("Allow", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string direction = ReadString(ruleProperties, "direction");

        if (direction.Length > 0
            && !direction.Equals("Inbound", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!HasInternetSource(ruleProperties))
        {
            return false;
        }

        return HasAdministrativeDestinationPort(ruleProperties);
    }

    private static bool HasInternetSource(JsonElement ruleProperties)
    {
        string sourceAddressPrefix = ReadString(ruleProperties, "sourceAddressPrefix");
        string sourcePrefix = ReadString(ruleProperties, "sourcePrefix");

        if (sourceAddressPrefix is "*" or "0.0.0.0/0" or "Internet")
        {
            return true;
        }

        if (sourcePrefix is "*" or "0.0.0.0/0" or "Internet")
        {
            return true;
        }

        if (!ruleProperties.TryGetProperty("sourceAddressPrefixes", out JsonElement prefixes)
            || prefixes.ValueKind is not JsonValueKind.Array)
        {
            return false;
        }

        foreach (JsonElement prefix in prefixes.EnumerateArray())
        {
            string? value = prefix.GetString();

            if (value is "*" or "0.0.0.0/0" or "Internet")
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasAdministrativeDestinationPort(JsonElement ruleProperties)
    {
        string destinationPortRange = ReadString(ruleProperties, "destinationPortRange");

        if (PortRangeIncludesAdminPort(destinationPortRange))
        {
            return true;
        }

        if (!ruleProperties.TryGetProperty("destinationPortRanges", out JsonElement portRanges)
            || portRanges.ValueKind is not JsonValueKind.Array)
        {
            return false;
        }

        foreach (JsonElement portRange in portRanges.EnumerateArray())
        {
            string? value = portRange.GetString();

            if (value is not null && PortRangeIncludesAdminPort(value))
            {
                return true;
            }
        }

        return false;
    }

    private static bool PortRangeIncludesAdminPort(string portRange)
    {
        if (string.IsNullOrWhiteSpace(portRange))
        {
            return false;
        }

        if (portRange.Equals("*", StringComparison.Ordinal))
        {
            return true;
        }

        if (portRange.Equals("22", StringComparison.Ordinal) || portRange.Equals("3389", StringComparison.Ordinal))
        {
            return true;
        }

        int separatorIndex = portRange.IndexOf('-', StringComparison.Ordinal);

        if (separatorIndex < 0)
        {
            return false;
        }

        if (!int.TryParse(portRange.AsSpan(0, separatorIndex), out int fromPort))
        {
            return false;
        }

        if (!int.TryParse(portRange.AsSpan(separatorIndex + 1), out int toPort))
        {
            return false;
        }

        return fromPort <= 22 && toPort >= 22
               || fromPort <= 3389 && toPort >= 3389;
    }

    private static bool HasWeakSqlServerPosture(JsonElement properties)
    {
        string minimalTlsVersion = ReadString(properties, "minimalTlsVersion");

        if (minimalTlsVersion.Equals("1.0", StringComparison.OrdinalIgnoreCase)
            || minimalTlsVersion.Equals("1.1", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        string publicNetworkAccess = ReadString(properties, "publicNetworkAccess");

        return publicNetworkAccess.Equals("Enabled", StringComparison.OrdinalIgnoreCase);
    }

    private static bool? ReadNullableBool(JsonElement row, string propertyName)
    {
        if (!row.TryGetProperty(propertyName, out JsonElement value))
            return null;

        if (value.ValueKind is JsonValueKind.True or JsonValueKind.False)
            return value.GetBoolean();

        if (value.ValueKind == JsonValueKind.String
            && bool.TryParse(value.GetString(), out bool parsed))
            return parsed;

        return null;
    }

    private static string ReadString(JsonElement row, string propertyName)
    {
        if (!row.TryGetProperty(propertyName, out JsonElement value))
        {
            return string.Empty;
        }

        return value.GetString()?.Trim() ?? string.Empty;
    }
}
