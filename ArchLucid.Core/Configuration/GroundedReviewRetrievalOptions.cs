namespace ArchLucid.Core.Configuration;

/// <summary>
///     Grounded architecture-review retrieval profile (FND-211 / TB-595). When enabled, agent policy-pack and
///     exemplar retrieval uses the faithfulness-cited substrate instead of the blended all-on advanced flags.
/// </summary>
public sealed class GroundedReviewRetrievalOptions
{
    public const string SectionPath = "Retrieval:GroundedReview";

    /// <summary>TB-595 ablation profile key pinned on the scored substrate packet (default all-advanced-off).</summary>
    public string FaithfulnessAblationProfileKey { get; set; } = "all-advanced-off";

    /// <summary>When true, grounded review agent retrieval skips harmful advanced hit classes (HyDE, Graph-RAG, rewrite).</summary>
    public bool UseFaithfulnessCitedSubstrate { get; set; } = true;
}