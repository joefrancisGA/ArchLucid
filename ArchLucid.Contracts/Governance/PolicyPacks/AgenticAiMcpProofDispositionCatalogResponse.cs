namespace ArchLucid.Contracts.Governance.PolicyPacks;

public sealed class AgenticAiMcpProofDispositionCatalogResponse
{
    public string PackDisplayName
    {
        get;
        init;
    } = string.Empty;

    public string? FrameworkMappingDisclaimer
    {
        get;
        init;
    }

    public IReadOnlyList<AgenticAiMcpProofDispositionRow> Rules
    {
        get;
        init;
    } = [];
}