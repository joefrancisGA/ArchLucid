using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.RemediationPrioritization;

public sealed class RemediationPrioritizedFinding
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

    public Guid? CloudResourceId
    {
        get;
        init;
    }

    public string? ControlId
    {
        get;
        init;
    }

    public string? PatternKey
    {
        get;
        init;
    }

    /// <summary>True when finding metadata or title marks an AI agent exposure path (FND-187).</summary>
    public bool AiAgentExposure
    {
        get;
        init;
    }

    /// <summary>True when finding metadata or title marks retrieval store write exposure (FND-188).</summary>
    public bool AiRetrievalStoreWriteExposure
    {
        get;
        init;
    }

    /// <summary>True when finding metadata or title marks AI egress capability-to-flow (FND-189).</summary>
    public bool AiEgressExposure
    {
        get;
        init;
    }

    /// <summary>True when finding metadata or title marks declared untrusted influence exposure (FND-190).</summary>
    public bool AiDeclaredInfluenceExposure
    {
        get;
        init;
    }

    /// <summary>FND-155 — authority for the cited evidence path when hops exist (never authorizes execution).</summary>
    public AttackerSecurityStatePathAuthorityResponse? StateAwarePathAuthority
    {
        get;
        init;
    }
}