using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class OperationalDependencyConcentrationPreviewCase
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

    private List<string> possibleNewCriticalOutages = [];

    public List<string> PossibleNewCriticalOutages
    {
        get => possibleNewCriticalOutages;
        set => possibleNewCriticalOutages = ContractCollectionDefaults.Coalesce(value);
    }
}