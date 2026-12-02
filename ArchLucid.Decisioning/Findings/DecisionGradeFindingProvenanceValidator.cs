using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Findings;
using ArchLucid.Decisioning.Services;

namespace ArchLucid.Decisioning.Findings;

/// <summary>TB-2227: structural provenance required for decision-grade findings at commit.</summary>
public static partial class DecisionGradeFindingProvenanceValidator
{
    public static IReadOnlyList<string> GetViolations(FindingsSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        List<string> violations = [];

        foreach (Finding finding in snapshot.Findings)
        {
            if (finding.Classification == FindingClassification.ChecklistCoverage)
                continue;

            string? violation = GetViolation(finding);

            if (violation is not null)
                violations.Add(violation);
        }

        return violations;
    }

    public static string? GetViolation(Finding finding)
    {
        ArgumentNullException.ThrowIfNull(finding);

        // Merge-conflict rows are triage metadata, not stored architecture findings, so Kind A
        // node+rule provenance does not apply (RelatedNodeIds stays empty by design).

        if (AuthorityAnalysisCoverage.IsMergeConflictTriageRow(finding))
            return null;

        if (AuthorityFindingAuthorityGate.RequiresIndependentVerification(finding))
            return AuthorityFindingAuthorityGate.IsExcludedFromAuthoritySnapshotMerge(finding)
                ? $"Finding '{finding.FindingId}' ({finding.FindingType}) lacks a scoped independent verification receipt."
                : null;

        if (AuthorityFindingAuthorityGate.IsAgentResultFinding(finding) &&
            AuthorityFindingAuthorityGate.ReadAgentInventoryReceipt(finding) is null)
            return $"Finding '{finding.FindingId}' ({finding.FindingType}) lacks a scoped independent inventory receipt.";

        if (InsightDensityFindingSourceClassifier.IsAgentArchitectureFinding(finding.FindingType))
        {
            // A legacy persisted citation is no substitute for the independently verified, typed specialist lane.
            if (AgentStorageSharedKeyAssertion.IsClaim(finding.Title) || AgentStorageSharedKeyAssertion.IsClaim(finding.Rationale))
                return $"Finding '{finding.FindingId}' ({finding.FindingType}) lacks independent Azure Storage Shared Key verification.";

            return HasAgentCitationProvenance(finding)
                ? null
                : $"Finding '{finding.FindingId}' ({finding.FindingType}) lacks agent citation Evidence provenance.";
        }

        return HasTypedEngineProvenance(finding)
            ? null
            : $"Finding '{finding.FindingId}' ({finding.FindingType}) lacks typed-engine Evidence provenance.";
    }

    private static bool HasTypedEngineProvenance(Finding finding)
    {
        if (HasInventoryDrivenEngineProvenance(finding))
            return true;

        if (HasGraphCoverageEngineProvenance(finding))
            return true;

        if (HasWorkloadExpectationEngineProvenance(finding))
            return true;

        if (HasCrossRunDiffEngineProvenance(finding))
            return true;

        bool hasNodes = finding.RelatedNodeIds is { Count: > 0 } nodes
                        && nodes.Any(static n => !string.IsNullOrWhiteSpace(n));

        bool hasRules = finding.Trace?.RulesApplied is { Count: > 0 } rules
                        && rules.Any(static r => !string.IsNullOrWhiteSpace(r));

        if (hasNodes && hasRules)
            return true;

        if (finding.Trace?.Citations is { Count: > 0 } citations
            && citations.Any(static c => !string.IsNullOrWhiteSpace(c)))
            return true;

        return false;
    }
}
