using ArchLucid.Contracts.Findings;

namespace ArchLucid.Application.Integrations.Itsm;

/// <summary>Shared configured-status human-review mapping for inbound ITSM webhooks.</summary>
internal static class ItsmInboundHumanReviewMapHelper
{
    /// <summary>
    ///     Operator-provided keys win over defaults. Blank or invalid configured values are unmapped.
    /// </summary>
    public static bool TryConfiguredHumanReview(
        Dictionary<string, string> rawMap,
        string incomingKey,
        out string? humanReview,
        out bool matchedKeyWithInvalidValue)
    {
        humanReview = null;
        matchedKeyWithInvalidValue = false;

        if (rawMap.Count is 0)
            return false;

        string normalizedIncoming = ItsmInboundJsonElementReader.NormalizeStatusText(incomingKey);

        if (normalizedIncoming.Length is 0)
            return false;

        foreach (KeyValuePair<string, string> kv in rawMap.Where(kv => !string.IsNullOrWhiteSpace(kv.Key)
                     && string.Equals(kv.Key.Trim(), normalizedIncoming, StringComparison.OrdinalIgnoreCase)))
        {
            if (!global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(kv.Value?.Trim(), ignoreCase: true, out FindingHumanReviewStatus parsed))
            {
                matchedKeyWithInvalidValue = true;

                return false;
            }

            humanReview = parsed.ToString();

            return true;
        }

        return false;
    }
}
