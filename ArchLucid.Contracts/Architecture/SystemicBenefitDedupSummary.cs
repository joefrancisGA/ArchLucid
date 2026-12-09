namespace ArchLucid.Contracts.Architecture;

/// <summary>Transparent deduplication of overlapping findings, paths and cut points across layers.</summary>
public sealed class SystemicBenefitDedupSummary
{
    public int RawCorrelatedFindingCount
    {
        get;
        set;
    }

    public int DedupedFindingCount
    {
        get;
        set;
    }

    public int RawCorrelatedPathCount
    {
        get;
        set;
    }

    public int DedupedPathCount
    {
        get;
        set;
    }

    public int RawCorrelatedCutPointCount
    {
        get;
        set;
    }

    public int DedupedCutPointCount
    {
        get;
        set;
    }

    /// <summary>Deterministic modeled points using deduped unions (not double-counted per layer).</summary>
    public long DedupedModeledCoveragePoints
    {
        get;
        set;
    }

    /// <summary>Sum of per-finding points if each symptom were remediated independently.</summary>
    public long ResourceLayerDoubleCountedPoints
    {
        get;
        set;
    }
}