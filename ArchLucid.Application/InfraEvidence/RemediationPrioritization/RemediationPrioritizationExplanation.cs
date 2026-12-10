using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.RemediationPrioritization;

public sealed class RemediationPrioritizationExplanation
{
    public Guid FindingId
    {
        get;
        init;
    }

    public decimal TotalScore
    {
        get;
        init;
    }

    public string ExplanationSummary
    {
        get;
        init;
    } = string.Empty;

    public string BreakdownJson
    {
        get;
        init;
    } = string.Empty;

    public string RuleVersion
    {
        get;
        init;
    } = string.Empty;

    public IReadOnlyDictionary<RemediationRiskFactor, decimal> Weights
    {
        get;
        init;
    } = new Dictionary<RemediationRiskFactor, decimal>();

    /// <summary>FND-155 — authority for the cited evidence path when hops exist (never authorizes execution).</summary>
    public AttackerSecurityStatePathAuthorityResponse? StateAwarePathAuthority
    {
        get;
        init;
    }
}