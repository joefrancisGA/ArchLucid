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

    /// <summary>Estimated Azure API calls when cost is known. Omit or leave zero when <see cref="CostEstimateUnavailable"/> is true.</summary>
    public int EstimatedAzureApiCalls
    {
        get;
        init;
    }

    /// <summary>Estimated worker milliseconds when cost is known.</summary>
    public long EstimatedWorkerMilliseconds
    {
        get;
        init;
    }

    public int EstimatedComputeUnits
    {
        get;
        init;
    }

    public int EstimatedTokenUnits
    {
        get;
        init;
    }

    /// <summary>When true, admission must use critical-capacity rules (FND-159) and unresolved work may require escalation (FND-160).</summary>
    public bool MandatoryCriticalInvestigation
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