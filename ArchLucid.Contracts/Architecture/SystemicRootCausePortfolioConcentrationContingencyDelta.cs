using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

/// <summary>FND-148 definite contingency row bound into FND-149 portfolio compare.</summary>
public sealed class SystemicRootCausePortfolioConcentrationContingencyDelta
{
    private List<string> unavailableDependencyIds = [];

    public List<string> UnavailableDependencyIds
    {
        get => unavailableDependencyIds;
        set => unavailableDependencyIds = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> definiteNewCriticalOutages = [];

    public List<string> DefiniteNewCriticalOutages
    {
        get => definiteNewCriticalOutages;
        set => definiteNewCriticalOutages = ContractCollectionDefaults.Coalesce(value);
    }
}