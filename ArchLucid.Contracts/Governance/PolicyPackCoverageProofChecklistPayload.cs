namespace ArchLucid.Contracts.Governance;

/// <summary>Structured AI-06 coverage proof payload on the policy-pack-coverage-proof checklist row.</summary>
public sealed class PolicyPackCoverageProofChecklistPayload
{
    public string? Headline
    {
        get;
        init;
    }

    public IReadOnlyList<PolicyPackCoverageProofUnprovenAgentRuleRow> UnprovenAgentRules
    {
        get;
        init;
    } = [];

    /// <summary>First in-scope pack id for an assignment with <c>agent-*</c> rule keys (pack detail deep link).</summary>
    public string? AgenticPolicyPackId
    {
        get;
        init;
    }
}