namespace ArchLucid.Contracts.Governance.PolicyPacks;

/// <summary>Read-only AI-06 rule proof contract for operator pack detail (FND-191).</summary>
public sealed class AgenticAiMcpProofDispositionRow
{
    public string RuleId
    {
        get;
        init;
    } = string.Empty;

    public string? Title
    {
        get;
        init;
    }

    public string? Severity
    {
        get;
        init;
    }

    public string ProofKind
    {
        get;
        init;
    } = string.Empty;

    public string SatisfactionSummary
    {
        get;
        init;
    } = string.Empty;
}