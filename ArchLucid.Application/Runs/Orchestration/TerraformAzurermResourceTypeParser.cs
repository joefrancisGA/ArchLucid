using System.Text.RegularExpressions;

namespace ArchLucid.Application.Runs.Orchestration;

/// <summary>
/// Reads the resource type token from a Terraform source id, excluding instance keys.
/// The lookbehind keeps the token from matching inside a longer identifier.
/// <c>azurerm_</c> returns the slug. <c>azuread_</c> returns the full
/// <c>azuread_&lt;slug&gt;</c> token so it cannot collide with an azurerm slug.
/// </summary>
internal static partial class TerraformAzurermResourceTypeParser
{
    [GeneratedRegex(@"(?i)(?<![A-Za-z0-9_])(azurerm_|azuread_)([A-Za-z0-9_]+)", RegexOptions.CultureInvariant)]
    private static partial Regex ProviderTypeToken();

    internal static string? TryParseSlug(string? sourceId)
    {
        if (string.IsNullOrWhiteSpace(sourceId))
            return null;

        Match? token = FindLastTypeToken(sourceId.Trim());

        if (token is null)
            return null;

        string slug = token.Groups[2].Value;
        return token.Groups[1].Value.Equals("azuread_", StringComparison.OrdinalIgnoreCase) ? "azuread_" + slug : slug;
    }

    /// <summary>Normalizes the trailing instance key for endpoint lookup without erasing structural delimiters.</summary>
    internal static string CanonicalizeTerraformAddressForLookup(string terraformAddress)
    {
        if (string.IsNullOrWhiteSpace(terraformAddress))
            return terraformAddress;

        string trimmed = terraformAddress.Trim();
        int bracket = FindTrailingInstanceKeyStart(trimmed);

        if (bracket <= 0)
            return trimmed;

        string interior = trimmed[(bracket + 1)..^1].Trim();

        if (interior.Length >= 2
            && (interior[0] is '"' or '\'')
            && interior[^1] == interior[0])
        {
            string key = interior[1..^1];

            // Unquoted aliases are supported for simple keys. Keep quotes when removing
            // them would make brackets or escaped syntax part of the address grammar.
            if (key.Length > 0 && key.Length == key.Trim().Length && key.IndexOfAny(['[', ']', '\\', '"', '\'']) < 0)
                interior = key;
        }

        return trimmed[..bracket] + "[" + interior + "]";
    }

    internal static string? TryParseLeafResourceAddress(string? sourceId)
    {
        if (string.IsNullOrWhiteSpace(sourceId))
            return null;

        string trimmed = sourceId.Trim();
        Match? token = FindLastTypeToken(trimmed);

        if (token is null)
            return null;

        string leaf = trimmed[token.Index..];

        // A dot inside an instance key is not the separator after a resource type.
        if (leaf.Length <= token.Length || leaf[token.Length] != '.')
            return null;

        return CanonicalizeTerraformAddressForLookup(leaf);
    }

    /// <summary>
    ///     Drops a trailing Terraform instance key (<c>[0]</c> or <c>[key]</c>) from a resource address.
    ///     Count and for_each addresses stay distinct until this strip; the resource address is the span before the key.
    /// </summary>
    internal static string? TryStripTrailingInstanceKey(string? terraformAddress)
    {
        if (string.IsNullOrWhiteSpace(terraformAddress))
            return null;

        string trimmed = terraformAddress.Trim();
        int bracket = FindTrailingInstanceKeyStart(trimmed);

        if (bracket <= 0)
            return null;

        string resourceAddress = trimmed[..bracket];

        return resourceAddress.Contains('.', StringComparison.Ordinal) ? resourceAddress : null;
    }

    private static Match? FindLastTypeToken(string source)
    {
        Match? last = null;
        int start = 0;

        while (start < source.Length)
        {
            int bracket = source.IndexOf('[', start);
            int end = bracket < 0 ? source.Length : bracket;

            for (Match match = ProviderTypeToken().Match(source, start, end - start); match.Success; match = match.NextMatch())
                last = match;

            if (bracket < 0)
                break;

            int close = FindInstanceKeyEnd(source, bracket);

            if (close < 0)
                break;

            start = close + 1;
        }

        return last;
    }

    private static int FindTrailingInstanceKeyStart(string source)
    {
        if (!source.EndsWith(']'))
            return -1;

        int start = 0;

        while (start < source.Length)
        {
            int bracket = source.IndexOf('[', start);
            if (bracket < 0)
                break;

            int close = FindInstanceKeyEnd(source, bracket);
            if (close < 0)
                break;

            if (close == source.Length - 1)
                return bracket;

            start = close + 1;
        }

        return -1;
    }

    private static int FindInstanceKeyEnd(string source, int open)
    {
        int start = open + 1;

        while (start < source.Length && char.IsWhiteSpace(source[start]))
            start++;

        if (start < source.Length && (source[start] is '"' or '\''))
        {
            char quote = source[start++];

            while (start < source.Length)
            {
                char ch = source[start++];

                if (ch == '\\')
                    start++;
                else if (ch == quote)
                    break;
            }
        }

        return start < source.Length ? source.IndexOf(']', start) : -1;
    }
}
