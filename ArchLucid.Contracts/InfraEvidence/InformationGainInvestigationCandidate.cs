namespace ArchLucid.Contracts.InfraEvidence;

public sealed class InformationGainInvestigationCandidate
{
    public string HypothesisKey
    {
        get;
        init;
    } = string.Empty;

    public string EvidenceQuestion
    {
        get;
        init;
    } = string.Empty;

    public int OpenAssertionCount
    {
        get;
        init;
    }

    public int MarginalUnresolvedHighSeverityCount
    {
        get;
        init;
    }
}