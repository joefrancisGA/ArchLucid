namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>FND-161: reproducible adequacy witness for bounded analytical runs. Timeouts and approximate search are not proof of safety.</summary>
public sealed record AnalyticalRunAdequacy(
    string InputRevision,
    string RulesRevision,
    AnalyticalEvaluationMode Mode,
    AnalyticalStoppingOutcome Stop,
    bool AllRequiredEvidenceVerified,
    bool MaySupportDefinitiveSecurityConclusion);

public enum AnalyticalEvaluationMode
{
    Exact,
    Approximate,
}

public enum AnalyticalStoppingOutcome
{
    Completed,
    BudgetExhausted,
    Cancelled,
    EvidenceUnavailable,
    StepLimitReached,
}