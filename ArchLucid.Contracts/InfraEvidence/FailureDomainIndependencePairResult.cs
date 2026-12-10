namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>Per-pair FND-146 advisory binding (batch routes).</summary>
public sealed class FailureDomainIndependencePairResult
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

    public FailureDomainIndependenceAdvisoryResponse? Advisory
    {
        get;
        set;
    }

    /// <summary><c>failure_domain_pair_invalid</c> or <c>failure_domain_pair_unavailable</c> when <see cref="Advisory"/> is null.</summary>
    public string? BindingGap
    {
        get;
        set;
    }
}