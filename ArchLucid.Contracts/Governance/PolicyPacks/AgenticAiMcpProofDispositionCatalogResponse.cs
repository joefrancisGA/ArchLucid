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

    public string? RunId
    {
        get;
        init;
    }

    public IReadOnlyList<AgenticAiMcpRunRuleProofStatusRow> RunProofStatuses
    {
        get;
        init;
    } = [];
}