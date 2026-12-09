namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>FND-157 scoped read-only investigation candidate with marginal value and provenance.</summary>
public sealed class EvidenceAcquisitionInvestigationCandidate
{
    public string CandidateId
    {
        get;
        init;
    } = string.Empty;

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

    public string ScopeKey
    {
        get;
        init;
    } = string.Empty;

    public IReadOnlyList<string> AffectedAssertionIds
    {
        get;
        init;
    } = [];

    public IReadOnlyList<string> PrerequisiteProbeIds
    {
        get;
        init;
    } = [];

    public string EvidenceProvenance
    {
        get;
        init;
    } = string.Empty;

    public EvidenceAcquisitionMarginalValue MarginalValue
    {
        get;
        init;
    } = EvidenceAcquisitionMarginalValue.FromOrdinalRank(0);

    public bool CostEstimateUnavailable
    {
        get;
        init;
    }

    public DateTimeOffset? EvidenceCapturedUtc
    {
        get;
        init;
    }

    public DateTimeOffset? StaleAfterUtc
    {
        get;
        init;
    }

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