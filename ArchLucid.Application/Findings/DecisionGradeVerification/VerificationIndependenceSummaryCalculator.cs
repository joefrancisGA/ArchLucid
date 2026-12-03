using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.DecisionGradeVerification;

namespace ArchLucid.Application.Findings.DecisionGradeVerification;

/// <summary>
///     Counts independent verification for a package. An empty pass is stated as no pass, not as a rate.
/// </summary>
public static class VerificationIndependenceSummaryCalculator
{
    public const string NoPassRecorded = "No verification pass was recorded.";

    public static VerificationIndependenceSummary Calculate(
        IReadOnlyList<Finding>? findings,
        IReadOnlyList<FindingVerifierRecord>? verifiers)
    {
        List<Finding> decisionGrade = (findings ?? [])
            .Where(finding => finding.Classification is not FindingClassification.ChecklistCoverage)
            .ToList();

        if (decisionGrade.Count == 0)
        {
            return new VerificationIndependenceSummary(0, 0, 0, 0, NoPassRecorded, false);
        }

        Dictionary<string, FindingVerifierRecord> byId = (verifiers ?? [])
            .Where(record => !string.IsNullOrWhiteSpace(record.FindingId))
            .GroupBy(record => record.FindingId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Last(), StringComparer.Ordinal);

        int independent = 0;
        int modelOnly = 0;
        int unverified = 0;

        foreach (Finding finding in decisionGrade)
        {
            if (!byId.TryGetValue(finding.FindingId, out FindingVerifierRecord? record))
            {
                unverified++;

                continue;
            }

            if (record.Kind == FindingVerifierKind.ModelSelfCheck)
            {
                modelOnly++;

                continue;
            }

            if (record.IsIndependent)
            {
                independent++;

                continue;
            }

            unverified++;
        }

        string basis =
            $"{independent} of {decisionGrade.Count} decision-grade findings have an independent verifier. "
            + "Model self-check is not counted as verified.";

        return new VerificationIndependenceSummary(
            decisionGrade.Count,
            independent,
            modelOnly,
            unverified,
            basis,
            true);
    }
}
