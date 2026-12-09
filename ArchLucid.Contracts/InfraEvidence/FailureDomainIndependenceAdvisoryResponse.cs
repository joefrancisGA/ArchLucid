using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>FND-146 recorded-graph failure-domain comparison (advisory; never authorizes failover or deployment).</summary>
public sealed class FailureDomainIndependenceAdvisoryResponse
{
    /// <summary><c>unknown</c>, <c>shared</c>, or <c>independent_within_coverage</c>.</summary>
    public string Verdict
    {
        get;
        set;
    } = "unknown";

    private List<FailureDomainSharedDependencyReceipt> sharedDependencies = [];

    public List<FailureDomainSharedDependencyReceipt> SharedDependencies
    {
        get => sharedDependencies;
        set => sharedDependencies = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> missingCoverageClasses = [];

    public List<string> MissingCoverageClasses
    {
        get => missingCoverageClasses;
        set => missingCoverageClasses = ContractCollectionDefaults.Coalesce(value);
    }

    public bool AuthorizesExecution
    {
        get;
        set;
    }
}