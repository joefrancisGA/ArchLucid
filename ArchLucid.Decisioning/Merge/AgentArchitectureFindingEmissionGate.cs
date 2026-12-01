using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Findings;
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

    public static void ApplyToResults(IReadOnlyList<AgentResult> results) =>
        ApplyToResults(results, onlyInventoryAssertions: false);

    /// <summary>Protects direct AgentResult submission without changing its other emission rules.</summary>
    public static void HoldUnverifiedInventoryAssertions(AgentResult result) =>
        ApplyToResults([result], onlyInventoryAssertions: true);

    private static void ApplyToResults(IReadOnlyList<AgentResult> results, bool onlyInventoryAssertions)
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
                    : HasTypedEmission(finding);

                if (canRetain)
                {
                    retained.Add(finding);
                    continue;
                }

                string withheldReason = ResolveWithheldReason(finding);
                result.WithheldFindings.Add(WithheldFindingSummaryMapper.FromHeldAgentFinding(finding, result, withheldReason));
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
