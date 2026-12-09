using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class OperationalDependencyConcentrationPreviewResponse
{
    public bool CompleteTopology
    {
        get;
        set;
    }

    private List<OperationalDependencyConcentrationPreviewCase> cases = [];

    public List<OperationalDependencyConcentrationPreviewCase> Cases
    {
        get => cases;
        set => cases = ContractCollectionDefaults.Coalesce(value);
    }

    public bool AuthorizesExecution
    {
        get;
        set;
    }
}