using ArchLucid.ArtifactSynthesis.FindingVerification.Models;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.DecisionGradeVerification;

namespace ArchLucid.Application.Findings.DecisionGradeVerification;

/// <summary>
///     Builds the buyer-facing verification section for the existing finding-verification export.
/// </summary>
public static class DecisionGradeVerificationExportSectionBuilder
{
    public static DecisionGradeVerificationExportSection Build(IReadOnlyList<Finding>? findings)
    {
        List<Finding> source = findings?.Where(finding => finding is not null).ToList() ?? [];
        List<FindingVerifierRecord> verifiers = source.Select(FindingVerifierKindResolver.Resolve).ToList();
        VerificationIndependenceSummary summary =
            VerificationIndependenceSummaryCalculator.Calculate(source, verifiers);

        List<string> lines = source.Select(finding => Describe(finding, verifiers)).ToList();

        return new DecisionGradeVerificationExportSection
        {
            EvidenceBasis = summary.EvidenceBasis,
            VerificationPassExists = summary.VerificationPassExists,
            IndependentlyVerifiedCount = summary.IndependentlyVerifiedCount,
            TotalDecisionGradeFindings = summary.TotalDecisionGradeFindings,
            FindingLines = lines,
        };
    }

    private static string Describe(Finding finding, IReadOnlyList<FindingVerifierRecord> verifiers)
    {
        FindingVerifierRecord verifier = verifiers.First(record => record.FindingId == finding.FindingId);
        FindingEvidenceScopeStatement scope = FindingEvidenceScopeResolver.Resolve(finding);
        AdversarialFalsificationResult falsification = AdversarialFalsificationExecutor.Execute(finding);
        DecisionGradeSealDecision seal = DecisionGradeSealGate.Decide(finding, verifier, scope, falsification);
        JudgmentEngineIdentity engines = JudgmentEngineIdentityResolver.Resolve(finding);
        string origin = string.IsNullOrWhiteSpace(finding.EngineType) ? "Origin was not stored." : finding.EngineType.Trim();
        string support = finding.EvidenceRefs.Count(reference => !string.IsNullOrWhiteSpace(reference)).ToString();

        return
            $"{finding.FindingId}: origin {origin}; support refs {support}; verifier {verifier.BuyerLabel}; "
            + $"engines {engines.BuyerLabel}; "
            + $"examined {scope.Examined}; omitted {scope.Omitted}; limitation {scope.Limitation}; "
            + $"falsification {falsification.Disposition} ({falsification.Reason}); "
            + $"seal {(seal.Sealed ? "in lane" : "held")}: {seal.Reason}";
    }
}
