using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

/// <summary>Per layer option, FND-148 concentration graph preview on that option's scoped operational subgraph.</summary>
public sealed class SystemicRootCausePortfolioOptionConcentrationGraphPreview
{
    public string OptionId
    {
        get;
        set;
    } = string.Empty;

    public OperationalDependencyConcentrationGraphPreviewResponse? ConcentrationGraphPreview
    {
        get;
        set;
    }

    private List<string> concentrationAdvisoryGaps = [];

    /// <summary>Bounded <c>concentration_completeness:*</c> and <c>concentration_definite:*</c> tokens from the scoped preview.</summary>
    public List<string> ConcentrationAdvisoryGaps
    {
        get => concentrationAdvisoryGaps;
        set => concentrationAdvisoryGaps = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> evidenceGaps = [];

    public List<string> EvidenceGaps
    {
        get => evidenceGaps;
        set => evidenceGaps = ContractCollectionDefaults.Coalesce(value);
    }
}