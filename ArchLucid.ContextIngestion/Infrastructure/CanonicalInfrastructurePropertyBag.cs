namespace ArchLucid.ContextIngestion.Infrastructure;

using ArchLucid.Core.Text;

using System.Globalization;
using System.Text.Json;

/// <summary>
///     Shared <c>tf.*</c> property bag rules for infrastructure declaration parsers
///     (truncation, redaction, and per-resource caps).
/// </summary>
public static class CanonicalInfrastructurePropertyBag
{
    public const int MaxTfPropertyCount = 24;

    public const int MaxPropertyValueLength = 512;

    public const int MaxSecurityJsonPropertyValueLength = 4096;

    private static readonly string[] SecurityPriorityPropertyNames =
    [
        "ipSecurityRestrictions",
        "networkAcls",
        "ip_security_restrictions",
    ];

    private static readonly string[] SensitiveKeyFragments =
    [
        "password",
        "secret",
        "token",
        "connection_string",
        "access_key",
        "private_key",
        "client_secret",
        "primary_key",
    ];

    private static readonly string[] NonSecretK8sPropertyKeys =
    [
        "automountserviceaccounttoken",
        "imagepullsecret",
        "dnsnameserver",
        "dnssearch",
        "hostaliasip",
        "dnsoptiontrustad",
        "dnsoptiondebug",
        "dnsoptioninet6",
        "dnsoptionip6dotint",
        "dnsoptionip6bytestring",
        "dnsoptionnoaaaa",
        "dnsoptionip6nobind",
        "dnsoptionnoreload",
        "dnsoptionnoglue",
        "dnsoptionnotldquery",
        "dnsoptionedns0",
        "dnsoptionsinglerequestreopen",
        "dnsoptionusevc",
        "dnsoptionrotate",
        "dnsoptiontimeout",
        "dnsoptionattempts",
        "dnsoptionsinglerequest",
        "dnsoptionndots",
        "dnsoptionip6arpa",
        "dnsoptionlocalise",
        "dnsoptionnochecknames",
        "hostaliashostname",
        "readinessgate",
    ];

    public static string SanitizePropertyKey(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return string.Empty;

        ReadOnlySpan<char> span = name.AsSpan();
        Span<char> buffer = stackalloc char[span.Length];
        int writeIndex = 0;

        foreach (char character in span)
        {
            if (char.IsLetterOrDigit(character) || character is '_' or '-')
                buffer[writeIndex++] = character;
            else
                buffer[writeIndex++] = '_';
        }

        return new string(buffer[..writeIndex]);
    }

    public static string CanonicalizeNumberText(JsonElement value)
    {
        if (value.TryGetDecimal(out decimal decimalValue))
        {
            decimal truncated = decimal.Truncate(decimalValue);

            if (decimalValue == truncated)
                return truncated.ToString(CultureInfo.InvariantCulture);

            return decimalValue.ToString(CultureInfo.InvariantCulture);
        }

        if (value.TryGetInt64(out long intValue))
            return intValue.ToString(CultureInfo.InvariantCulture);

        return value.GetRawText();
    }

    public static bool ShouldRedactKey(string rawKey)
    {
        if (string.IsNullOrWhiteSpace(rawKey))
            return false;

        string normalized = NormalizeSensitiveKeyName(rawKey);

        if (IsNonSecretK8sPropertyKey(normalized))
            return false;

        foreach (string fragment in SensitiveKeyFragments)
        {
            if (normalized.Contains(NormalizeSensitiveKeyName(fragment), StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private static bool IsNonSecretK8sPropertyKey(string normalizedKey)
    {
        foreach (string allowed in NonSecretK8sPropertyKeys)
        {
            if (string.Equals(normalizedKey, allowed, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private static string NormalizeSensitiveKeyName(string rawKey)
    {
        return rawKey.Trim()
            .ToLowerInvariant()
            .Replace("_", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal);
    }

    internal static bool IsRedactionToken(string rawValue)
    {
        return string.Equals(rawValue, "[REDACTED]", StringComparison.OrdinalIgnoreCase);
    }

    public static string CanonicalizeScalarValue(string rawValue)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
            return string.Empty;

        return rawValue.Trim().ToLowerInvariant();
    }

    public static string UnquoteInfrastructureScalar(string rawValue)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
            return string.Empty;

        if (rawValue.Length >= 2 && rawValue[0] == '"' && rawValue[^1] == '"')
            return UnescapeDoubleQuotedInner(rawValue[1..^1]);

        if (rawValue.Length >= 2 && rawValue[0] == '\'' && rawValue[^1] == '\'')
            return UnescapeSingleQuotedInner(rawValue[1..^1]);

        return rawValue;
    }

    private static string UnescapeSingleQuotedInner(string inner)
    {
        if (string.IsNullOrEmpty(inner) || !inner.Contains("''", StringComparison.Ordinal))
            return inner;

        System.Text.StringBuilder builder = new(inner.Length);

        for (int index = 0; index < inner.Length; index++)
        {
            char character = inner[index];

            if (character == '\'' && index + 1 < inner.Length && inner[index + 1] == '\'')
            {
                builder.Append('\'');
                index++;
                continue;
            }

            builder.Append(character);
        }

        return builder.ToString();
    }

    private static string UnescapeDoubleQuotedInner(string inner)
    {
        if (string.IsNullOrEmpty(inner) || !inner.Contains('\\', StringComparison.Ordinal))
            return inner;

        System.Text.StringBuilder builder = new(inner.Length);

        for (int index = 0; index < inner.Length; index++)
        {
            char character = inner[index];

            if (character == '\\' && index + 1 < inner.Length)
            {
                char escaped = inner[index + 1];

                if (escaped is '"' or '\\')
                {
                    builder.Append(escaped);
                    index++;
                    continue;
                }
            }

            builder.Append(character);
        }

        return builder.ToString();
    }

    public static string StripTrailingHclComment(string rawValue)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
            return string.Empty;

        bool inDoubleQuotes = false;
        bool inSingleQuotes = false;

        for (int index = 0; index < rawValue.Length; index++)
        {
            if (inDoubleQuotes && rawValue[index] == '\\' && index + 1 < rawValue.Length)
            {
                index++;
                continue;
            }

            char character = rawValue[index];

            if (character == '"' && !inSingleQuotes)
                inDoubleQuotes = !inDoubleQuotes;

            if (character == '\'' && !inDoubleQuotes)
                inSingleQuotes = !inSingleQuotes;

            if (character == '#' && !inDoubleQuotes && !inSingleQuotes)
                return rawValue[..index].TrimEnd();
        }

        return rawValue;
    }

    public static string StripTrailingSlashSlashComment(string rawValue)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
            return string.Empty;

        bool inDoubleQuotes = false;
        bool inSingleQuotes = false;

        for (int index = 0; index < rawValue.Length - 1; index++)
        {
            if (inDoubleQuotes && rawValue[index] == '\\' && index + 1 < rawValue.Length)
            {
                index++;
                continue;
            }

            char character = rawValue[index];

            if (character == '"' && !inSingleQuotes)
                inDoubleQuotes = !inDoubleQuotes;

            if (character == '\'' && !inDoubleQuotes)
                inSingleQuotes = !inSingleQuotes;

            if (character == '/' && rawValue[index + 1] == '/' && !inDoubleQuotes && !inSingleQuotes)
                return rawValue[..index].TrimEnd();
        }

        return rawValue;
    }

    public static string StripTrailingBlockComment(string rawValue)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
            return string.Empty;

        bool inDoubleQuotes = false;
        bool inSingleQuotes = false;

        for (int index = 0; index < rawValue.Length - 1; index++)
        {
            if (inDoubleQuotes && rawValue[index] == '\\' && index + 1 < rawValue.Length)
            {
                index++;
                continue;
            }

            char character = rawValue[index];

            if (character == '"' && !inSingleQuotes)
                inDoubleQuotes = !inDoubleQuotes;

            if (character == '\'' && !inDoubleQuotes)
                inSingleQuotes = !inSingleQuotes;

            if (character == '/' && rawValue[index + 1] == '*' && !inDoubleQuotes && !inSingleQuotes)
                return rawValue[..index].TrimEnd();
        }

        return rawValue;
    }

    public static bool TryAddTfProperty(
        Dictionary<string, string> properties,
        string rawKey,
        string rawValue)
    {
        ArgumentNullException.ThrowIfNull(properties);

        if (CountTfProperties(properties) >= MaxTfPropertyCount)
            return false;

        string sanitizedKey = SanitizePropertyKey(rawKey).ToLowerInvariant();

        if (string.IsNullOrEmpty(sanitizedKey))
            return false;

        string valueText = ShouldRedactKey(rawKey) || IsRedactionToken(rawValue)
            ? "[REDACTED]"
            : CanonicalizeScalarValue(rawValue);

        if (string.IsNullOrWhiteSpace(valueText))
            return false;

        if (valueText.Length > MaxPropertyValueLength)
            valueText = UnicodeTextBoundary.ScalarPrefix(valueText, MaxPropertyValueLength);

        properties[$"tf.{sanitizedKey}"] = valueText;

        return true;
    }

    public static bool TryAddTfBlockProperty(
        Dictionary<string, string> properties,
        string blockName,
        string blockBody)
    {
        ArgumentNullException.ThrowIfNull(properties);

        if (string.IsNullOrWhiteSpace(blockBody))
            return false;

        string sanitizedBlockName = SanitizePropertyKey(blockName).ToLowerInvariant();

        if (string.IsNullOrEmpty(sanitizedBlockName))
            return false;

        string trimmedBody = blockBody.Trim();

        if (trimmedBody.Length > MaxPropertyValueLength)
            trimmedBody = UnicodeTextBoundary.ScalarPrefix(trimmedBody, MaxPropertyValueLength);

        string valueText = ShouldRedactKey(blockName) || ContainsSensitiveKeyAssignment(blockBody)
            ? "[REDACTED]"
            : trimmedBody.ToLowerInvariant();

        properties[$"tf.{sanitizedBlockName}"] = valueText;

        return true;
    }

    private static bool ContainsSensitiveKeyAssignment(string blockBody)
    {
        bool inBlockComment = false;

        foreach (string line in blockBody.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (inBlockComment)
            {
                int closeIndex = line.IndexOf("*/", StringComparison.Ordinal);

                if (closeIndex < 0)
                    continue;

                inBlockComment = false;

                string afterClose = line[(closeIndex + 2)..];

                if (ContainsSensitiveKeyOnAssignmentLine(afterClose))
                    return true;

                continue;
            }

            string trimmedLine = line.Trim();

            if (trimmedLine.StartsWith("#", StringComparison.Ordinal)
                || trimmedLine.StartsWith("//", StringComparison.Ordinal))
            {
                continue;
            }

            if (trimmedLine.StartsWith("/*", StringComparison.Ordinal)
                && trimmedLine.EndsWith("*/", StringComparison.Ordinal))
            {
                continue;
            }

            int blockOpenIndex = line.IndexOf("/*", StringComparison.Ordinal);

            if (blockOpenIndex >= 0)
            {
                int blockCloseIndex = line.IndexOf("*/", blockOpenIndex + 2, StringComparison.Ordinal);

                if (blockCloseIndex < 0)
                {
                    string beforeOpen = line[..blockOpenIndex];

                    if (ContainsSensitiveKeyOnAssignmentLine(beforeOpen))
                        return true;

                    inBlockComment = true;
                    continue;
                }

                string beforeComment = line[..blockOpenIndex];
                string afterComment = line[(blockCloseIndex + 2)..];

                if (ContainsSensitiveKeyOnAssignmentLine(beforeComment)
                    || ContainsSensitiveKeyOnAssignmentLine(afterComment))
                {
                    return true;
                }

                continue;
            }

            if (ContainsSensitiveKeyOnAssignmentLine(line))
                return true;
        }

        return false;
    }

    private static bool ContainsSensitiveKeyOnAssignmentLine(string line)
    {
        int equalsIndex = line.IndexOf('=');

        if (equalsIndex <= 0)
            return false;

        string rawKey = line[..equalsIndex].Trim().Trim('"', '\'');

        return ShouldRedactKey(rawKey);
    }

    public static bool TryAddTfJsonProperty(
        Dictionary<string, string> properties,
        string rawKey,
        JsonElement value)
    {
        ArgumentNullException.ThrowIfNull(properties);

        if (CountTfProperties(properties) >= MaxTfPropertyCount)
            return false;

        if (ShouldRedactKey(rawKey) || CanonicalTfJsonSerializer.ContainsSensitiveNestedKey(value))
            return TryAddTfProperty(properties, rawKey, "[REDACTED]");

        string serialized = CanonicalTfJsonSerializer.Serialize(value);

        if (string.IsNullOrWhiteSpace(serialized))
            return false;

        string sanitizedKey = SanitizePropertyKey(rawKey).ToLowerInvariant();

        if (string.IsNullOrEmpty(sanitizedKey))
            return false;

        int maxLength = IsSecurityPriorityProperty(rawKey)
            ? MaxSecurityJsonPropertyValueLength
            : MaxPropertyValueLength;

        if (serialized.Length > maxLength)
            serialized = serialized[..maxLength];

        properties[$"tf.{sanitizedKey}"] = serialized;

        return true;
    }

    public static bool IsSecurityPriorityProperty(string rawKey)
    {
        if (string.IsNullOrWhiteSpace(rawKey))
            return false;

        string normalized = SanitizePropertyKey(rawKey).ToLowerInvariant();

        foreach (string priorityName in SecurityPriorityPropertyNames)
        {
            if (string.Equals(normalized, SanitizePropertyKey(priorityName).ToLowerInvariant(), StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    public static int CountTfProperties(IReadOnlyDictionary<string, string> properties)
    {
        ArgumentNullException.ThrowIfNull(properties);

        return properties.Keys.Count(static key => key.StartsWith("tf.", StringComparison.OrdinalIgnoreCase));
    }

    public const int MaxK8sPropertyCount = 24;

    public static bool TryAddK8sProperty(
        Dictionary<string, string> properties,
        string rawKey,
        string rawValue)
    {
        ArgumentNullException.ThrowIfNull(properties);

        if (CountK8sProperties(properties) >= MaxK8sPropertyCount)
            return false;

        string sanitizedKey = SanitizePropertyKey(rawKey).ToLowerInvariant();

        if (string.IsNullOrEmpty(sanitizedKey))
            return false;

        string valueText = ShouldRedactKey(rawKey) || IsRedactionToken(rawValue)
            ? "[REDACTED]"
            : CanonicalizeScalarValue(rawValue);

        if (string.IsNullOrWhiteSpace(valueText))
            return false;

        if (valueText.Length > MaxPropertyValueLength)
            valueText = UnicodeTextBoundary.ScalarPrefix(valueText, MaxPropertyValueLength);

        properties[$"k8s.{sanitizedKey}"] = valueText;

        return true;
    }

    public static int CountK8sProperties(IReadOnlyDictionary<string, string> properties)
    {
        ArgumentNullException.ThrowIfNull(properties);

        return properties.Keys.Count(static key => key.StartsWith("k8s.", StringComparison.OrdinalIgnoreCase));
    }
}
