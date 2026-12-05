using System.Text;

using ArchLucid.Contracts.Abstractions.Integrations;

namespace ArchLucid.Integrations.GitHub;

public static class GitHubAuthorityRunSummaryMarkdown
{
    public static string Format(
        Guid runId,
        Guid manifestId,
        IReadOnlyList<AuthorityRunCompletedFindingLink> findings,
        string? operatorRunDeepLink)
    {
        StringBuilder sb = new();
        sb.AppendLine("## ArchLucid — run completed");
        sb.AppendLine();
        sb.AppendLine($"- **Run:** `{runId:D}`");
        sb.AppendLine($"- **Golden manifest id:** `{manifestId:D}`");
        sb.AppendLine();

        if (findings.Count > 0)
        {
            sb.AppendLine("### Findings by severity");
            sb.AppendLine();

            foreach (IGrouping<string, AuthorityRunCompletedFindingLink> group in findings
                         .GroupBy(f => string.IsNullOrWhiteSpace(f.Severity) ? "unspecified" : f.Severity.Trim(),
                             StringComparer.OrdinalIgnoreCase)
                         .OrderByDescending(g => g.Count()))
            {
                sb.AppendLine($"- **{group.Key}:** {group.Count()}");
            }

            sb.AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(operatorRunDeepLink))
        {
            sb.AppendLine($"[Open operator run]({operatorRunDeepLink.Trim()})");
            sb.AppendLine();
        }

        return sb.ToString();
    }
}
