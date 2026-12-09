namespace ArchLucid.Core.Governance.ConditionalRiskAcceptance;

/// <summary>FND-138 wire outcomes persisted on the product lifecycle path.</summary>
public enum ConditionalRiskAcceptanceLifecycleWireOutcome
{
    Covered = 0,
    ReviewRequired = 1,
    EvidenceInsufficient = 2,
    Expired = 3,
    LegacyUnverified = 4,
    Unauthorized = 5,
    OutOfScope = 6,
}