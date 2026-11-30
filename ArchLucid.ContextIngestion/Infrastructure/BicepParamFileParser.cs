using System.Text.RegularExpressions;

namespace ArchLucid.ContextIngestion.Infrastructure;

/// <summary>
///     Line-based parser for Bicep <c>.bicepparam</c> assignment files (not a Bicep compiler).
/// </summary>
internal static class BicepParamFileParser
{
    private static readonly Regex UsingRegex = new(
        """
        ^\s*using\s+['"](?<path>[^'"]+)['"]\s*$
        """,
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ParamRegex = new(
        """
        ^\s*param\s+(?<name>[\w-]+)\s*=\s*(?<value>.+?)\s*$
        """,
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    internal static bool TryParse(
        string content,
        out string? bicepRelativePath,
        out Dictionary<string, string> parameters)
    {
        bicepRelativePath = null;
        parameters = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(content))
        {
            return false;
        }

        bool inBlockComment = false;
        foreach (string rawLine in content.Split('\n'))
        {
            string line = rawLine;
            if (InfrastructureDeclarationLineCommentScanner.TryConsumeBlockComment(ref line, ref inBlockComment))
                continue;

            line = CanonicalInfrastructurePropertyBag.StripTrailingSlashSlashComment(line);

            if (bicepRelativePath is null)
            {
                Match usingMatch = UsingRegex.Match(line);

                if (usingMatch.Success)
                {
                    bicepRelativePath = usingMatch.Groups["path"].Value.Trim();
                    continue;
                }
            }

            Match paramMatch = ParamRegex.Match(line);

            if (!paramMatch.Success)
            {
                continue;
            }

            string name = paramMatch.Groups["name"].Value.Trim();
            string rawValue = paramMatch.Groups["value"].Value.Trim();
            string value = CanonicalInfrastructurePropertyBag.UnquoteInfrastructureScalar(rawValue);

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            parameters[name] = value;
        }

        if (string.IsNullOrWhiteSpace(bicepRelativePath))
        {
            parameters.Clear();
            return false;
        }

        return parameters.Count > 0;
    }
}
