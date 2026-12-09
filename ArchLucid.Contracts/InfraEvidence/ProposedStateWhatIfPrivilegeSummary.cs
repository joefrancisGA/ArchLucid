namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>FND-147 privilege concentration counterfactual summary for proposed-state what-if results.</summary>
public sealed class ProposedStateWhatIfPrivilegeSummary
{
    public int BaselineConcentratedPrincipalCount
    {
        get;
        init;
    }

    public int ProposedConcentratedPrincipalCount
    {
        get;
        init;
    }

    public IReadOnlyList<string> IntroducedConcentratedPrincipals
    {
        get;
        init;
    } = [];

    public string ChangedPremise
    {
        get;
        init;
    } = string.Empty;
}