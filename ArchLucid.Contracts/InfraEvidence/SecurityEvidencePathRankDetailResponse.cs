namespace ArchLucid.Contracts.InfraEvidence;

public sealed class SecurityEvidencePathRankDetailResponse
{
    public Guid PathId
    {
        get;
        init;
    }

    public Guid SnapshotId
    {
        get;
        init;
    }

    public int RankOrder
    {
        get;
        init;
    }

    public string RuleVersion
    {
        get;
        init;
    } = string.Empty;

    public decimal TechnicalExposureScore
    {
        get;
        init;
    }

    public decimal PrivilegeDepthScore
    {
        get;
        init;
    }

    public decimal BlastRadiusScore
    {
        get;
        init;
    }

    public decimal? BusinessConsequenceScore
    {
        get;
        init;
    }

    public decimal ConfidenceBandScore
    {
        get;
        init;
    }

    public decimal CompositeSortScore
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

    public string PathKind
    {
        get;
        init;
    } = string.Empty;

    public string PathConfidenceBand
    {
        get;
        init;
    } = string.Empty;

    private SecurityEvidencePathRankDimensionProseResponse dimensionProse = new();

    public SecurityEvidencePathRankDimensionProseResponse DimensionProse
    {
        get => dimensionProse;
        init => dimensionProse = value ?? new();
    }

    public DateTime ComputedUtc
    {
        get;
        init;
    }

    /// <summary>
    /// Deterministic comparison to the next stored ranked path on this snapshot. Does not change rank order.
    /// </summary>
    public string NextStoredPathRankContext
    {
        get;
        init;
    } = string.Empty;

    /// <summary>FND-155 — reporting authority for rank detail reads (never authorizes execution).</summary>
    public AttackerSecurityStatePathAuthorityResponse? StateAwarePathAuthority
    {
        get;
        init;
    }
}