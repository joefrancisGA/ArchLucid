using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class OperationalDependencyConcentrationPreviewContingency
{
    private List<string> unavailableDependencyIds = [];

    public List<string> UnavailableDependencyIds
    {
        get => unavailableDependencyIds;
        set => unavailableDependencyIds = ContractCollectionDefaults.Coalesce(value);
    }
}