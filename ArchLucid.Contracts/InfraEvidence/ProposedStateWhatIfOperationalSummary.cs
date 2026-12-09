namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>FND-147 operational counterfactual summary for proposed-state what-if results.</summary>
public sealed class ProposedStateWhatIfOperationalSummary
{
    public int BaselineMaximumCriticalOutages
    {
        get;
        init;
    }

    public int ProposedMaximumCriticalOutages
    {
        get;
        init;
    }

    public bool IntroducedUnsafeOperationalDecision
    {
        get;
        init;
    }

    public string BaselineSafetyDecision
    {
        get;
        init;
    } = string.Empty;

    public string ProposedSafetyDecision
    {
        get;
        init;
    } = string.Empty;

    public string ChangedPremise
    {
        get;
        init;
    } = string.Empty;
}