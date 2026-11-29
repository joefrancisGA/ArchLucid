using System.Globalization;
using System.Text.RegularExpressions;

using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.AuditEvidence;

public static partial class AuditEvidenceFreshnessParser
{
    public const int DefaultFreshDays = 90;

    [GeneratedRegex(@"\A(?:P(?<days>[0-9]+)D|(?<days>[0-9]+)(?:[ \t]*(?:days?|d))?)\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DayDuration();

    public static AuditEvidenceFreshnessPolicy Parse(string? requiredFreshness)
    {
        Match match = DayDuration().Match(requiredFreshness?.Trim() ?? string.Empty);

        if (!match.Success
            || !int.TryParse(match.Groups["days"].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture, out int days)
            || days is <= 0 or > int.MaxValue / 2)
        {
            return BuildPolicy(DefaultFreshDays, isParseable: false);
        }

        return BuildPolicy(days, isParseable: true);
    }

    private static AuditEvidenceFreshnessPolicy BuildPolicy(int freshDays, bool isParseable) =>
        new()
        {
            FreshDays = freshDays,
            StaleDays = freshDays,
            ExpireDays = freshDays * 2,
            IsParseable = isParseable,
        };
}
