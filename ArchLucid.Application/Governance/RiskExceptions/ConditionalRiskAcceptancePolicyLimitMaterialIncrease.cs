namespace ArchLucid.Application.Governance;

internal static class ConditionalRiskAcceptancePolicyLimitMaterialIncrease
{
    private const int DefaultMaterialIncrease = 5;

    internal static int? TryParse(string? policyLimitReference)
    {
        if (string.IsNullOrWhiteSpace(policyLimitReference))
            return null;

        string trimmed = policyLimitReference.Trim();

        if (trimmed.StartsWith("material-increase:", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(trimmed["material-increase:".Length..], out int explicitIncrease)
            && explicitIncrease > 0)
        {
            return explicitIncrease;
        }

        if (trimmed.StartsWith("rule:", StringComparison.OrdinalIgnoreCase))
            return DefaultMaterialIncrease;

        return null;
    }
}