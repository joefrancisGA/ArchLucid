namespace ArchLucid.Core.Governance.ConditionalRiskAcceptance;

public static class ConditionalRiskAcceptanceLifecycleWireOutcomeCodec
{
    public static string ToWire(ConditionalRiskAcceptanceLifecycleWireOutcome outcome) => outcome switch
    {
        ConditionalRiskAcceptanceLifecycleWireOutcome.Covered => "covered",
        ConditionalRiskAcceptanceLifecycleWireOutcome.ReviewRequired => "review-required",
        ConditionalRiskAcceptanceLifecycleWireOutcome.EvidenceInsufficient => "evidence-insufficient",
        ConditionalRiskAcceptanceLifecycleWireOutcome.Expired => "expired",
        ConditionalRiskAcceptanceLifecycleWireOutcome.LegacyUnverified => "legacy-unverified",
        ConditionalRiskAcceptanceLifecycleWireOutcome.Unauthorized => "unauthorized",
        ConditionalRiskAcceptanceLifecycleWireOutcome.OutOfScope => "out-of-scope",
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, null),
    };

    public static ConditionalRiskAcceptanceLifecycleWireOutcome FromWire(string wire) => wire switch
    {
        "covered" => ConditionalRiskAcceptanceLifecycleWireOutcome.Covered,
        "review-required" => ConditionalRiskAcceptanceLifecycleWireOutcome.ReviewRequired,
        "evidence-insufficient" => ConditionalRiskAcceptanceLifecycleWireOutcome.EvidenceInsufficient,
        "expired" => ConditionalRiskAcceptanceLifecycleWireOutcome.Expired,
        "legacy-unverified" => ConditionalRiskAcceptanceLifecycleWireOutcome.LegacyUnverified,
        "unauthorized" => ConditionalRiskAcceptanceLifecycleWireOutcome.Unauthorized,
        "out-of-scope" => ConditionalRiskAcceptanceLifecycleWireOutcome.OutOfScope,
        _ => throw new ArgumentException($"Unknown lifecycle wire outcome '{wire}'.", nameof(wire)),
    };
}