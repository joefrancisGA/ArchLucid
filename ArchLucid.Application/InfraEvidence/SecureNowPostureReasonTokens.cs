namespace ArchLucid.Application.InfraEvidence;

/// <summary>
/// Canonical kebab-case SecureNow posture reason tokens.
/// Accepts legacy snake_case aliases by normalizing underscores to hyphens.
/// </summary>
internal static class SecureNowPostureReasonTokens
{
    /// <summary>Returns the kebab-case contract form; empty input stays empty.</summary>
    internal static string Canonical(string? reason)
    {
        if (string.IsNullOrEmpty(reason))
            return string.Empty;

        // Alias layer: previously emitted snake_case tokens remain readable as kebab-case.
        return reason.Replace('_', '-');
    }
}
