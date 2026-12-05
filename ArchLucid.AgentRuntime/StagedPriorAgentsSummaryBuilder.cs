using System.Globalization;
using System.Text;

using ArchLucid.AgentRuntime.Prompts;
using ArchLucid.Core.TechnologyLedger;
using ArchLucid.Core.Evidence;
using ArchLucid.Contracts.Agents;
using ArchLucid.Core.AgentEvaluation;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.TechnologyLedger;
using ArchLucid.Core.Configuration;

using ArchLucid.Core.Text;

namespace ArchLucid.AgentRuntime;

/// <summary>
///     Builds a bounded, redacted summary of non-Critic <see cref="AgentResult" /> rows for staged Critic execution.
/// </summary>
public static class StagedPriorAgentsSummaryBuilder
{
    /// <summary>Creates an <see cref="EvidenceNote" /> suitable for <see cref="EvidenceNoteTypes.StagedPriorAgentsSummary"/>.</summary>
    public static EvidenceNote CreateNote(
        IReadOnlyList<AgentResult> priorResults,
        StagedCriticAgentOptions options,
        IReadOnlyList<TechnologyLedgerEntry>? ledgerEntries = null)
    {
        ArgumentNullException.ThrowIfNull(priorResults);
        ArgumentNullException.ThrowIfNull(options);

        options.Normalize();

        string body = BuildBody(priorResults, options, ledgerEntries);

        return new EvidenceNote
        {
            NoteType = EvidenceNoteTypes.StagedPriorAgentsSummary,
            Message = body,
        };
    }

    private static string BuildBody(
        IReadOnlyList<AgentResult> priorResults,
        StagedCriticAgentOptions options,
        IReadOnlyList<TechnologyLedgerEntry>? ledgerEntries)
    {
        StringBuilder sb = new();
        int budget = options.SummaryMaxTotalChars;

        if (ledgerEntries is { Count: > 0 })
        {
            string ledgerSection = BuildLedgerSection(ledgerEntries);
            ledgerSection = RedactAndTruncateSection(ledgerSection, budget);

            if (!string.IsNullOrWhiteSpace(ledgerSection))
            {
                _ = sb.AppendLine(ledgerSection.TrimEnd());
                _ = sb.AppendLine();
                budget -= ledgerSection.Length;
            }
        }

        if (priorResults.Count == 0)
        {
            string emptyMessage =
                "No prior agent results were present in this batch (Critic ran without upstream completes). "
                + "Rely on the architecture request and evidence package only.";

            if (budget <= 0)
                return sb.ToString().Trim();

            _ = sb.AppendLine(ClipWithEllipsis(emptyMessage, budget));

            return ClipWithEllipsis(sb.ToString().Trim(), options.SummaryMaxTotalChars);
        }

        foreach (AgentResult r in priorResults.OrderBy(static x => x.AgentType))
        {
            if (budget <= 0)
                break;

            if (r.AgentType == AgentType.Critic)
                continue;

            string section = BuildAgentSection(r, options);
            section = RedactAndTruncateSection(section, options.SummaryPerAgentMaxChars);

            section = ClipWithEllipsis(section, budget);

            _ = sb.AppendLine(section.TrimEnd());
            _ = sb.AppendLine();
            budget -= section.Length;

            if (budget <= 0)
                break;
        }

        return ClipWithEllipsis(sb.ToString().Trim(), options.SummaryMaxTotalChars);
    }

    private static string BuildLedgerSection(IReadOnlyList<TechnologyLedgerEntry> ledgerEntries)
    {
        StringBuilder sb = new();
        _ = sb.AppendLine("## Technology Ledger (snapshot at staged Critic boundary)");
        TechnologyLedgerPromptFormatter.AppendLedgerEntryLines(sb, ledgerEntries);

        return sb.ToString().TrimEnd();
    }

    private static string ClipWithEllipsis(string total, int maxChars)
    {
        if (total.Length <= maxChars)
            return total;

        const string marker = "…";
        if (maxChars < marker.Length)
            return string.Empty;

        return UnicodeTextBoundary.ScalarPrefix(total, maxChars - marker.Length).TrimEnd() + marker;
    }

    private static string BuildAgentSection(AgentResult r, StagedCriticAgentOptions options)
    {
        StringBuilder sb = new();
        IFormatProvider inv = CultureInfo.InvariantCulture;

        _ = sb.Append("## ")
            .Append(r.AgentType.ToString())
            .Append(" (resultId ")
            .Append(r.ResultId)
            .AppendLine(")");

        _ = sb.Append("- confidence: ")
            .Append(r.Confidence.ToString("0.###", inv))
            .Append(", claims: ")
            .Append(r.Claims.Count.ToString(inv))
            .Append(", findings: ")
            .Append(r.Findings.Count.ToString(inv))
            .Append(", evidenceRefs: ")
            .Append(r.EvidenceRefs.Count.ToString(inv))
            .AppendLine();

        if (r.Findings.Count > 0)
        {
            Dictionary<string, int> sev = [];

            foreach (string key in r.Findings.Select(f => f.Severity.ToString()))
            {
                if (!sev.TryGetValue(key, out int n))
                    n = 0;

                sev[key] = n + 1;
            }

            _ = sb.Append("- findingsBySeverity: ")
                .AppendLine(string.Join(", ", sev.Select(static kv => $"{kv.Key}={kv.Value}")));
        }

        if (options.MaxFindingTitlesPerAgent > 0 && r.Findings.Count > 0)
        {
            _ = sb.AppendLine("- findingTitles (truncated):");

            foreach (ArchitectureFinding f in r.Findings.Take(options.MaxFindingTitlesPerAgent))
            {
                string title = PickFindingTitle(f);
                title = RedactAndClip(title, options.MaxFindingTitleChars);

                if (string.IsNullOrWhiteSpace(title))
                    continue;

                _ = sb.Append("  - ")
                    .Append(f.Severity.ToString())
                    .Append(": ")
                    .AppendLine(title);
            }
        }

        if (options.MaxClaimsPerAgentIncluded <= 0 || r.Claims.Count <= 0)
            return sb.ToString();
        _ = sb.AppendLine("- claimExcerpts (truncated, redacted):");

        foreach (string c in r.Claims.Take(options.MaxClaimsPerAgentIncluded))
        {
            string line = RedactAndClip(c, options.MaxClaimLineChars);

            if (string.IsNullOrWhiteSpace(line))
                continue;

            _ = sb.Append("  - ").AppendLine(line);
        }

        return sb.ToString();
    }

    private static string PickFindingTitle(ArchitectureFinding f)
    {
        if (!string.IsNullOrWhiteSpace(f.Message))
            return f.Message.Trim();

        return !string.IsNullOrWhiteSpace(f.Category) ? f.Category.Trim() : f.FindingId;
    }

    private static string RedactAndTruncateSection(string section, int maxChars)
    {
        if (string.IsNullOrEmpty(section))
            return string.Empty;

        string redacted = RedactPotentiallySensitive(section);

        return ClipWithEllipsis(redacted, maxChars);
    }

    private static string RedactAndClip(string? text, int maxChars)
    {
        string s = RedactPotentiallySensitive(text ?? string.Empty).Trim();

        return ClipWithEllipsis(s, maxChars);
    }

    private static string RedactPotentiallySensitive(string text)
    {
        return PromptFieldRedactor.RedactForPrompt(text);
    }
}
