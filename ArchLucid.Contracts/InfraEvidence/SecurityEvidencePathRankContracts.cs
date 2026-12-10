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

public sealed class SecurityEvidencePathRankDimensionProseResponse
{
    public string TechnicalExposure
    {
        get;
        init;
    } = string.Empty;

    public string PrivilegeDepth
    {
        get;
        init;
    } = string.Empty;

    public string BlastRadius
    {
        get;
        init;
    } = string.Empty;

    public string BusinessConsequence
    {
        get;
        init;
    } = string.Empty;

    public string ConfidenceBand
    {
        get;
        init;
    } = string.Empty;

    public string Overall
    {
        get;
        init;
    } = string.Empty;
}
