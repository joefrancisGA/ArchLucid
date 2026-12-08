using ArchLucid.Contracts.Findings;

namespace ArchLucid.Application.Governance;

/// <summary>Detects finding ids whose coarse severity changed between sealed snapshots.</summary>
internal static class ConditionalRiskAcceptanceFindingSeverityChangeScanner
{
    internal static IReadOnlyList<string> ListTouchedFindingIds(
        IReadOnlyList<Finding>? priorFindings,
        IReadOnlyList<Finding> currentFindings)
    {
        ArgumentNullException.ThrowIfNull(currentFindings);

        if (priorFindings is null || priorFindings.Count == 0)
            return [];

        Dictionary<string, FindingSeverity> priorById = new(StringComparer.OrdinalIgnoreCase);

        foreach (Finding finding in priorFindings)
        {
            if (string.IsNullOrWhiteSpace(finding.FindingId))
                continue;

            priorById[finding.FindingId.Trim()] = finding.Severity;
        }

        if (priorById.Count == 0)
            return [];

        HashSet<string> touched = new(StringComparer.OrdinalIgnoreCase);

        foreach (Finding current in currentFindings)
        {
            if (string.IsNullOrWhiteSpace(current.FindingId))
                continue;

            string findingId = current.FindingId.Trim();

            if (!priorById.TryGetValue(findingId, out FindingSeverity priorSeverity))
            {
                if (current.Severity >= FindingSeverity.Warning)
                    touched.Add(findingId);

                continue;
            }

            if (priorSeverity != current.Severity)
                touched.Add(findingId);
        }

        return touched.OrderBy(static id => id, StringComparer.OrdinalIgnoreCase).ToArray();
    }
}