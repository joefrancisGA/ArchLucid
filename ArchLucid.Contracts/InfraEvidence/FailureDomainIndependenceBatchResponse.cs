using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class FailureDomainIndependenceBatchResponse
{
    private List<FailureDomainIndependencePairResult> results = [];

    public List<FailureDomainIndependencePairResult> Results
    {
        get => results;
        set => results = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> evidenceGaps = [];

    public List<string> EvidenceGaps
    {
        get => evidenceGaps;
        set => evidenceGaps = ContractCollectionDefaults.Coalesce(value);
    }

    public bool AuthorizesExecution
    {
        get;
        set;
    }
}