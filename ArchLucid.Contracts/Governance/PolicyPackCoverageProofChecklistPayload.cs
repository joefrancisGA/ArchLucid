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
}