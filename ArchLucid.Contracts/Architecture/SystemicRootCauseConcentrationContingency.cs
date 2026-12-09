using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

/// <summary>Caller-supplied N-1/N-2 loss set for portfolio concentration preview (FND-149).</summary>
public sealed class SystemicRootCauseConcentrationContingency
{
    private List<string> unavailableDependencyIds = [];

    public List<string> UnavailableDependencyIds
    {
        get => unavailableDependencyIds;
        set => unavailableDependencyIds = ContractCollectionDefaults.Coalesce(value);
    }
}