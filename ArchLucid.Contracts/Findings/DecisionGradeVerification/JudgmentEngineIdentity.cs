namespace ArchLucid.Contracts.Findings.DecisionGradeVerification;

/// <summary>Generator, critic, and escalation engine lineage for one judgment (TB-2407).</summary>
public sealed record JudgmentEngineIdentity(
    string FindingId,
    string GeneratorEngineType,
    string? GeneratorCatalogAlias,
    string? CriticEngineId,
    string? CriticCatalogAlias,
    string? EscalationCatalogAlias,
    bool CriticIsStructurallyIndependent,
    bool EscalationIsStructurallyIndependent,
    string BuyerLabel);