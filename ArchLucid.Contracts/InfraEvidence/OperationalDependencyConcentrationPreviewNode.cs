using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class OperationalDependencyConcentrationPreviewNode
{
    public string Id
    {
        get;
        set;
    } = string.Empty;

    public bool Critical
    {
        get;
        set;
    }

    private List<List<string>> requires = [];

    public List<List<string>> Requires
    {
        get => requires;
        set => requires = ContractCollectionDefaults.Coalesce(value);
    }
}