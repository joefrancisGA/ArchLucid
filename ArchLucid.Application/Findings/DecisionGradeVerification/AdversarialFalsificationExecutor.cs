using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.DecisionGradeVerification;
using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Application.Findings.DecisionGradeVerification;

/// <summary>
///     Records a falsification attempt. A missing probe is NotTestable, not a silent pass.
/// </summary>
public static class AdversarialFalsificationExecutor
{
    public const string NoProbeReason = "No deterministic falsification probe was recorded for this finding.";

    public static AdversarialFalsificationResult Execute(Finding finding)
    {
        ArgumentNullException.ThrowIfNull(finding);

        if (TryReadDisposition(finding, out FalsificationDisposition disposition, out string reason))
        {
            return new AdversarialFalsificationResult(finding.FindingId, disposition, reason);
        }

        if (TryReadInventoryOutcome(finding, out FalsificationDisposition mapped, out string inventoryReason))
        {
            return new AdversarialFalsificationResult(finding.FindingId, mapped, inventoryReason);
        }

        return new AdversarialFalsificationResult(
            finding.FindingId,
            FalsificationDisposition.NotTestable,
            NoProbeReason);
    }

    private static bool TryReadDisposition(
        Finding finding,
        out FalsificationDisposition disposition,
        out string reason)
    {
        disposition = FalsificationDisposition.NotTestable;
        reason = string.Empty;

        if (!finding.Properties.TryGetValue(FindingPropertyKeys.FalsificationDisposition, out string? raw)
            || string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        if (!DefinedEnum.TryParse(raw.Trim(), ignoreCase: true, out disposition))
        {
            return false;
        }

        reason = $"Recorded falsification disposition: {disposition}.";

        return true;
    }

    private static bool TryReadInventoryOutcome(
        Finding finding,
        out FalsificationDisposition disposition,
        out string reason)
    {
        disposition = FalsificationDisposition.NotTestable;
        reason = string.Empty;

        if (!finding.Properties.TryGetValue(FindingPropertyKeys.InventoryFalsificationOutcome, out string? raw)
            || string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        if (!DefinedEnum.TryParse(raw.Trim(), ignoreCase: true, out InventoryFalsificationOutcome outcome))
        {
            return false;
        }

        disposition = Map(outcome);
        reason = $"Inventory falsification probe outcome {outcome} maps to {disposition}.";

        return true;
    }

    private static FalsificationDisposition Map(InventoryFalsificationOutcome outcome) =>
        outcome switch
        {
            InventoryFalsificationOutcome.Refuted => FalsificationDisposition.Refuted,
            InventoryFalsificationOutcome.SurvivedWithinTestedScope => FalsificationDisposition.Survived,
            InventoryFalsificationOutcome.HumanReviewRequired => FalsificationDisposition.NeedsHumanInput,
            _ => FalsificationDisposition.NotTestable,
        };
}
