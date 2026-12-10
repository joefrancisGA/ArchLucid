using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class SecurityEvidencePathRankSummaryResponse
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

    public DateTime ComputedUtc
    {
        get;
        init;
    }

    /// <summary>True when an open finding on this path is tagged as AI agent exposure (FND-187).</summary>
    public bool AiAgentExposure
    {
        get;
        init;
    }

    /// <summary>True when an open finding on this path is tagged as retrieval store write exposure (FND-188).</summary>
    public bool AiRetrievalStoreWriteExposure
    {
        get;
        init;
    }

    /// <summary>True when an open finding on this path is tagged as AI egress exposure (FND-189).</summary>
    public bool AiEgressExposure
    {
        get;
        init;
    }

    /// <summary>True when an open finding on this path is tagged as declared untrusted influence exposure (FND-190).</summary>
    public bool AiDeclaredInfluenceExposure
    {
        get;
        init;
    }

    private IReadOnlyList<SecurityEvidenceCutPointSummaryResponse> relatedCutPoints = [];

    public IReadOnlyList<SecurityEvidenceCutPointSummaryResponse> RelatedCutPoints
    {
        get => relatedCutPoints;
        init => relatedCutPoints = ContractCollectionDefaults.CoalesceReadOnly(value);
    }

    /// <summary>FND-155 — reporting authority for ranked list rows (never authorizes execution).</summary>
    public AttackerSecurityStatePathAuthorityResponse? StateAwarePathAuthority
    {
        get;
        init;
    }
}