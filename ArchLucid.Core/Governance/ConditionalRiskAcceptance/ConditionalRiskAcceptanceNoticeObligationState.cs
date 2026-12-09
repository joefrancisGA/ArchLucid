namespace ArchLucid.Core.Governance.ConditionalRiskAcceptance;

/// <summary>FND-139 notice obligation tracking. Engineering records intents only; no customer delivery.</summary>
public enum ConditionalRiskAcceptanceNoticeObligationState
{
    None = 0,
    IntentRecorded = 1,
    Unresolved = 2,
}