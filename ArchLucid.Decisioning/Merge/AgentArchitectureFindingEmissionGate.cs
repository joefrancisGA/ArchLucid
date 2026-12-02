using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Findings;
using ArchLucid.Decisioning.Findings;

namespace ArchLucid.Decisioning.Merge;

/// <summary>
///     TB-2222 / LP-03: holds agent findings without Kind B provenance and gates governance lift to typed emission paths.
/// </summary>
public static class AgentArchitectureFindingEmissionGate
{
    public static bool HasTypedEmission(ArchitectureFinding finding)
    {
        ArgumentNullException.ThrowIfNull(finding);

        return !AgentStorageSharedKeyAssertion.IsClaim(finding.Message) &&
               AgentArchitectureFindingProvenanceValidator.HasKindBProvenance(finding);
    }

    public static bool CanRequestIndependentVerification(ArchitectureFinding finding) =>
        finding.InventoryClaim is { IsSupported: true } &&
        finding.Classification != FindingClassification.ChecklistCoverage &&
        finding.Treatment != FindingTreatment.DemoteToChecklist &&
        GenericArchitectureAdvicePatterns.HasConcreteEvidenceCitation(finding.EvidenceRefs);

    public static bool HasIndependentAuthority(ArchitectureFinding finding, string? runId = null) =>
        finding.Classification == FindingClassification.DecisionGradeFinding &&
        finding.InventoryVerification is { } receipt &&
        receipt.Matches(finding.InventoryClaim, finding.Message) &&
        CanRequestIndependentVerification(finding) &&
        (runId is null || (Guid.TryParse(runId, out Guid run) && receipt.RunId == run));

    // Structural gate retained for legacy callers and citation coverage. It does not confer authority.
    public static void ApplyToResults(IReadOnlyList<AgentResult> results) =>
        ApplyCore(results, verifiedRunId: null, contradictions: null, onlyInventoryAssertions: false);

    /// <summary>Protects direct AgentResult submission without changing its other emission rules.</summary>
    public static void HoldUnverifiedInventoryAssertions(AgentResult result) =>
        ApplyCore([result], verifiedRunId: null, contradictions: null, onlyInventoryAssertions: true);

    public static void ApplyVerifiedToResults(
        IReadOnlyList<AgentResult> results, string runId, IReadOnlyDictionary<ArchitectureFinding, string> contradictions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        ApplyCore(results, runId, contradictions, onlyInventoryAssertions: false);
    }

    private static void ApplyCore(
        IReadOnlyList<AgentResult> results, string? verifiedRunId,
        IReadOnlyDictionary<ArchitectureFinding, string>? contradictions, bool onlyInventoryAssertions)
    {
        ArgumentNullException.ThrowIfNull(results);

        foreach (AgentResult result in results)
        {
            if (result is null)
                continue;

            if (result.Findings is not { Count: > 0 } findings)
                continue;

            result.WithheldFindings ??= [];

            List<ArchitectureFinding> retained = [];

            foreach (ArchitectureFinding finding in findings)
            {
                if (finding is null)
                    continue;

                bool canRetain = onlyInventoryAssertions
                    ? !AgentStorageSharedKeyAssertion.IsClaim(finding.Message)
                    : verifiedRunId is null ? HasTypedEmission(finding) :
                        HasIndependentAuthority(finding, verifiedRunId) && HasIndependentAuthority(finding, result.RunId);

                if (canRetain)
                {
                    retained.Add(finding);
                    continue;
                }

                string? contradiction = null;
                bool contradicted = contradictions is not null && contradictions.TryGetValue(finding, out contradiction);
                string withheldReason = verifiedRunId is null ? ResolveWithheldReason(finding) :
                    contradicted ? WithheldFindingReasons.IndependentFactContradicted :
                    HasTypedEmission(finding) ? WithheldFindingReasons.IndependentFactUnverified : ResolveWithheldReason(finding);
                var summary = WithheldFindingSummaryMapper.FromHeldAgentFinding(finding, result, withheldReason);
                if (contradiction is not null)
                    summary.Title = $"{contradiction} {summary.Title}".Trim();
                if (!result.WithheldFindings.Any(prior => prior.WithheldFindingId == summary.WithheldFindingId))
                    result.WithheldFindings.Add(summary);
            }

            result.Findings = retained;
        }
    }

    private static string ResolveWithheldReason(ArchitectureFinding finding)
    {
        if (AgentStorageSharedKeyAssertion.IsClaim(finding.Message))
            return WithheldFindingReasons.ProvenanceHoldEmission;

        bool hasAnyRef = finding.EvidenceRefs is { Count: > 0 } refs
                         && refs.Any(static reference => !string.IsNullOrWhiteSpace(reference));

        return hasAnyRef
            ? WithheldFindingReasons.ProvenanceHoldEmission
            : WithheldFindingReasons.ProseOnlyEmission;
    }
}
