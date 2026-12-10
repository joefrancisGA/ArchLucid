namespace ArchLucid.Core.Hosting;

/// <summary>
///     SecureNow hosting mode values from ADR 0104 (<c>SecureNow:Hosting</c>).
/// </summary>
public static class SecureNowHostingModes
{
    public const string ArchLucidHosted = "ArchLucidHosted";

    public const string InTenant = "InTenant";

    public static bool TryNormalize(string? raw, out string normalizedMode)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            normalizedMode = ArchLucidHosted;

            return false;
        }

        string trimmed = raw.Trim();

        if (IsArchLucidHosted(trimmed))
        {
            normalizedMode = ArchLucidHosted;

            return true;
        }

        if (IsInTenant(trimmed))
        {
            normalizedMode = InTenant;

            return true;
        }

        normalizedMode = trimmed;

        return false;
    }

    public static bool IsArchLucidHosted(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return true;
        }

        string trimmed = raw.Trim();

        return string.Equals(trimmed, ArchLucidHosted, StringComparison.OrdinalIgnoreCase)
               || string.Equals(trimmed, "archlucid-hosted", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsInTenant(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        string trimmed = raw.Trim();

        return string.Equals(trimmed, InTenant, StringComparison.OrdinalIgnoreCase)
               || string.Equals(trimmed, "in-tenant", StringComparison.OrdinalIgnoreCase)
               || string.Equals(trimmed, "intenant", StringComparison.OrdinalIgnoreCase);
    }
}