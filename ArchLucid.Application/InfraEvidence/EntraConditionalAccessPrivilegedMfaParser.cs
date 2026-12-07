using System.Text.Json;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Parses a least-privilege Conditional Access export for privileged phishing-resistant MFA signals.</summary>
public static class EntraConditionalAccessPrivilegedMfaParser
{
    public static bool TryRequiresPhishingResistantMfaForPrivileged(string? policiesJson, out bool required)
    {
        required = false;

        if (string.IsNullOrWhiteSpace(policiesJson))
            return false;

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(policiesJson);
        }
        catch (JsonException)
        {
            return false;
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Array)
                return false;

            foreach (JsonElement policy in document.RootElement.EnumerateArray())
            {
                if (!policy.TryGetProperty("state", out JsonElement state)
                    || !string.Equals(state.GetString(), "enabled", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!TargetsPrivilegedRoles(policy))
                    continue;

                if (!RequiresPhishingResistantGrant(policy))
                    continue;

                required = true;
                return true;
            }

            return true;
        }
    }

    private static bool TargetsPrivilegedRoles(JsonElement policy)
    {
        if (!policy.TryGetProperty("conditions", out JsonElement conditions))
            return false;

        if (!conditions.TryGetProperty("roles", out JsonElement roles))
            return false;

        if (!roles.TryGetProperty("includeRoles", out JsonElement include)
            || include.ValueKind != JsonValueKind.Array)
            return false;

        foreach (JsonElement role in include.EnumerateArray())
        {
            if (role.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(role.GetString()))
                return true;
        }

        return false;
    }

    private static bool RequiresPhishingResistantGrant(JsonElement policy)
    {
        if (!policy.TryGetProperty("grantControls", out JsonElement grantControls))
            return false;

        if (!grantControls.TryGetProperty("authenticationStrength", out JsonElement strength)
            || strength.ValueKind != JsonValueKind.Object)
            return false;

        if (!strength.TryGetProperty("allowedCombinations", out JsonElement combinations)
            || combinations.ValueKind != JsonValueKind.Array)
            return false;

        foreach (JsonElement combination in combinations.EnumerateArray())
        {
            if (combination.ValueKind == JsonValueKind.String
                && combination.GetString()?.Contains("phishing", StringComparison.OrdinalIgnoreCase) == true)
                return true;
        }

        return false;
    }
}