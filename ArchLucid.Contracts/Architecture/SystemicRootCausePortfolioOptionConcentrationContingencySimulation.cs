using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

/// <summary>Per layer option, FND-148 contingency rows that touch that option's bound cloud resources on the operational graph.</summary>
public sealed class SystemicRootCausePortfolioOptionConcentrationContingencySimulation
{
    public string OptionId
    {
        get;
        set;
    } = string.Empty;

    private List<SystemicRootCausePortfolioConcentrationContingencyDelta> matchedContingencyDeltas = [];

    public List<SystemicRootCausePortfolioConcentrationContingencyDelta> MatchedContingencyDeltas
    {
        get => matchedContingencyDeltas;
        set => matchedContingencyDeltas = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> evidenceGaps = [];

    public List<string> EvidenceGaps
    {
        get => evidenceGaps;
        set => evidenceGaps = ContractCollectionDefaults.Coalesce(value);
    }
}