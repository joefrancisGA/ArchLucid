namespace ArchLucid.Decisioning.Risk;

internal sealed class ManifestTradeoffScanContext
{
    public ManifestTradeoffScanContext(string manifestText, IReadOnlyList<ManifestTradeoffComponentDependencies> componentDependencies)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(manifestText);

        ManifestText = manifestText;
        ComponentDependencies = componentDependencies;
    }

    public string ManifestText { get; }

    public IReadOnlyList<ManifestTradeoffComponentDependencies> ComponentDependencies { get; }

    public bool ContainsSignature(string signature) =>
        ManifestText.Contains(signature, StringComparison.OrdinalIgnoreCase);
}

internal sealed record ManifestTradeoffComponentDependencies(string Text, int FanIn);
