using System.Text.RegularExpressions;

namespace ArchLucid.Application.Integrations.AzureBoards;

/// <summary>
/// Interprets the last persisted Azure Boards connection test without calling Azure DevOps.
/// Recognizes the whole persisted success summary, not words that can also appear in a failure diagnostic.
/// </summary>
public static partial class AzureBoardsLastConnectionTestInterpreter
{
    public static bool? TryInterpret(DateTime? lastTestUtc, string? lastTestSummary)
    {
        if (lastTestUtc is null && string.IsNullOrWhiteSpace(lastTestSummary))
        {
            return null;
        }

        if (IsSuccessSummary(lastTestSummary))
        {
            return true;
        }

        return false;
    }

    public static bool IsSuccessSummary(string? summary)
    {
        if (string.IsNullOrWhiteSpace(summary))
        {
            return false;
        }

        return SuccessSummaryPattern().IsMatch(summary.Trim());
    }

    // Keep in sync with the stored-health fallback in azure-boards-stored-health.ts.
    [GeneratedRegex(@"\A(?:Azure Boards reachable(?: \([0-9]+ project\(s\) discovered\))?|Connection check succeeded)\.?\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SuccessSummaryPattern();
}
