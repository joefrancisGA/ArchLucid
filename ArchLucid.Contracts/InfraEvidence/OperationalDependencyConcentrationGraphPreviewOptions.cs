using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>FND-148 graph-preview options (POST body parity with GET query parameters).</summary>
public sealed class OperationalDependencyConcentrationGraphPreviewOptions
{
    public int MaxContingencies
    {
        get;
        set;
    } = 16;

    public bool IncludeAutoN2Contingencies
    {
        get;
        set;
    }

    private List<OperationalDependencyConcentrationPreviewContingency> explicitContingencies = [];

    /// <summary>Caller-supplied N-1/N-2 loss sets (each row 1–2 dependency ids).</summary>
    public List<OperationalDependencyConcentrationPreviewContingency> ExplicitContingencies
    {
        get => explicitContingencies;
        set => explicitContingencies = ContractCollectionDefaults.Coalesce(value);
    }
}