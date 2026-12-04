namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Deterministic inputs for adaptive analysis depth (TB-2411).</summary>
public sealed class AdaptiveAnalysisBranchSignal
{
    public string BranchKey
    {
        get;
        init;
    } = string.Empty;

    public bool InternetExposed
    {
        get;
        init;
    }

    public bool PrivilegedIdentity
    {
        get;
        init;
    }

    public bool RegulatedOrCrownJewelData
    {
        get;
        init;
    }

    public bool CrossRegionWriteDependency
    {
        get;
        init;
    }

    public bool CascadingDependency
    {
        get;
        init;
    }

    public bool HasContradiction
    {
        get;
        init;
    }

    public decimal EvidenceCompletenessRatio
    {
        get;
        init;
    } = 1m;
}