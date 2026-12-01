using System.Text.RegularExpressions;

namespace ArchLucid.Decisioning.Findings;

/// <summary>AgentResult citations do not independently attest this exact Azure Storage configuration assertion.</summary>
internal static partial class AgentStorageSharedKeyAssertion
{
    internal static bool IsClaim(string? text) => text is not null && ExplicitDisabledSetting().IsMatch(text);

    [GeneratedRegex(@"\A\s*(?:properties\.)?[""']?allowSharedKeyAccess[""']?\s*[:=]\s*false\s*[.;]?\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex ExplicitDisabledSetting();
}
