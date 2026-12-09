using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Contracts.Architecture;

/// <summary>FND-146 failure-domain evaluation bound to a sealed operational dependency graph pin.</summary>
public sealed class SecondOrderRiskFailureDomainCandidateReceipt
{
    public string PrimaryNodeId
    {
        get;
        set;
    } = string.Empty;

    public string StandbyNodeId
    {
        get;
        set;
    } = string.Empty;

    public FailureDomainIndependenceAdvisoryResponse Advisory
    {
        get;
        set;
    } = new();
}