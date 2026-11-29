using ArchLucid.Contracts.Analysis;

namespace ArchLucid.Core.Analysis;

/// <summary>Safe, bounded statements for generated documents. Coverage never implies approval.</summary>
public static class AnalysisCoverageCopy
{
    public static string Explain(AnalysisCoverageSummary coverage)
    {
        List<string> statements = [ExplainState(coverage)];
        string[] gaps = coverage.MissingSources.Select(SourceName).OfType<string>().Distinct().ToArray();

        if (gaps.Length > 0)
            statements.Add($"Coverage gaps include {string.Join(", ", gaps)}.");

        if (coverage.Recovery == "recovered")
            statements.Add("Analysis completed after recovery.");

        string lead = string.Join(' ', statements);
        return coverage.ResourceCoverage is { } resources
            ? lead + "\n\n" + string.Join("\n", ResourceLines(resources))
            : coverage.Stages.Any(stage => stage.Stage == "resource_analysis")
                ? lead + " Per-resource execution detail was not verified for this record."
                : lead;
    }

    private static IEnumerable<string> ResourceLines(ResourceAnalysisCoverageDetail coverage)
    {
        yield return $"Resource analysis coverage: {Words(coverage.State)}. Evidence artifact: {coverage.EvidenceArtifactId:D}.";

        if (coverage.Counts.Count > 0)
            yield return string.Join("; ", coverage.Counts.Select(p => $"{Words(p.Key)}: {p.Value}")) + ".";

        foreach (var row in coverage.Rows)
        {
            string outcome = row.FindingCount is int findings ? $" ({findings} findings)" : string.Empty;
            yield return $"- {Literal(row.ResourceName)} [{Literal(row.ResourceType)}] {Literal(row.ResourceId)}"
                + $" / {Literal(row.Dimension ?? "no declared dimension")}: {Words(row.State)}{outcome}. {Words(row.Reason)}.";
        }

        if (coverage.OmittedRows > 0)
            yield return $"{coverage.OmittedRows} additional resource and dimension rows are included only in the totals.";
    }

    private static string Words(string? token) => Literal(token?.Replace('_', ' ') ?? "unknown");

    private static string Literal(string value) => System.Net.WebUtility.HtmlEncode(
        string.Concat(value.Select(character => char.IsControl(character) ? ' ' : character)))
        .Replace("\\", "&#92;", StringComparison.Ordinal)
        .Replace("[", "&#91;", StringComparison.Ordinal)
        .Replace("]", "&#93;", StringComparison.Ordinal)
        .Replace("`", "&#96;", StringComparison.Ordinal)
        .Replace("*", "&#42;", StringComparison.Ordinal);

    private static string? SourceName(string source) => source switch
    {
        "finding_engines" => "finding engines",
        "requirement_comparison" => "requirement comparison",
        "inventory_capture" => "inventory capture",
        "path_engines" => "path engines",
        "path_ranking" => "path ranking",
        "resource_analysis" => "resource analysis",
        _ => null,
    };

    private static string ExplainState(AnalysisCoverageSummary coverage) => (coverage.State, coverage.Freshness) switch
    {
        (AnalysisCoverageStates.Complete, "historical") =>
            "Coverage was complete for the recorded analysis scope. It does not describe the current environment.",
        (AnalysisCoverageStates.Complete, "current") =>
            "Coverage was complete for the evaluated scope only.",
        (_, AnalysisCoverageStates.Stale) =>
            "Evidence is out of date. Do not infer absence of findings for the current environment.",
        (AnalysisCoverageStates.Pending, _) =>
            "Analysis is still pending. Absence of findings cannot be established.",
        (AnalysisCoverageStates.NotApplicable, _) =>
            "This analysis did not apply to the recorded scope.",
        (AnalysisCoverageStates.Failed, _) when coverage.Recovery == "retry_exhausted" =>
            "Analysis exhausted its retry budget. Absence of findings cannot be established.",
        (AnalysisCoverageStates.Incomplete, _) when coverage.AdvisoryOnlyDegradation =>
            "Advisory engine coverage was incomplete. Recorded findings remain usable, but absence of findings cannot be established.",
        _ => "Coverage was not verified as complete. Absence of findings cannot be established.",
    };
}
