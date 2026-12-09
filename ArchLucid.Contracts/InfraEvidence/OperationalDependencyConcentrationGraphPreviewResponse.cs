using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class OperationalDependencyConcentrationGraphPreviewResponse
{
    private List<string> completenessGaps = [];

    public List<string> CompletenessGaps
    {
        get => completenessGaps;
        set => completenessGaps = ContractCollectionDefaults.Coalesce(value);
    }

    public OperationalDependencyConcentrationPreviewResponse? Preview
    {
        get;
        set;
    }

    public bool AuthorizesExecution
    {
        get;
        set;
    }
}