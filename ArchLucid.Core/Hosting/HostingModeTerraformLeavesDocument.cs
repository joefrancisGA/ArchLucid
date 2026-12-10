using System.Text.Json.Serialization;

namespace ArchLucid.Core.Hosting;

public sealed class HostingModeTerraformLeavesDocument
{
    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; init; }

    [JsonPropertyName("documentId")]
    public string DocumentId { get; init; } = string.Empty;

    [JsonPropertyName("hostedContainerAppsImageLifecycleIgnoreChanges")]
    public HostedContainerAppsImageLifecycleIgnoreChangesPolicy HostedContainerAppsImageLifecycleIgnoreChanges { get; init; } =
        new();

    [JsonPropertyName("hostingModes")]
    public Dictionary<string, HostingModeTerraformLeavesEntry> HostingModes { get; init; } =
        new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("leafHostBindings")]
    public Dictionary<string, LeafHostBindingEntry> LeafHostBindings { get; init; } =
        new(StringComparer.OrdinalIgnoreCase);
}

public sealed class HostedContainerAppsImageLifecycleIgnoreChangesPolicy
{
    [JsonPropertyName("appliesToHostingMode")]
    public string AppliesToHostingMode { get; init; } = string.Empty;

    [JsonPropertyName("terraformRoot")]
    public string TerraformRoot { get; init; } = string.Empty;

    [JsonPropertyName("ignoreChangesPath")]
    public string IgnoreChangesPath { get; init; } = string.Empty;
}

public sealed class HostingModeTerraformLeavesEntry
{
    [JsonPropertyName("compositionRoots")]
    public List<string> CompositionRoots { get; init; } = [];

    [JsonPropertyName("requiredLeaves")]
    public List<string> RequiredLeaves { get; init; } = [];

    [JsonPropertyName("optionalLeaves")]
    public List<string> OptionalLeaves { get; init; } = [];

    [JsonPropertyName("forbiddenHostedOnlyLeaves")]
    public List<string> ForbiddenHostedOnlyLeaves { get; init; } = [];
}

public sealed class LeafHostBindingEntry
{
    [JsonPropertyName("configurationKeys")]
    public List<string> ConfigurationKeys { get; init; } = [];

    [JsonPropertyName("skipWhenStorageInMemory")]
    public bool SkipWhenStorageInMemory { get; init; }

    [JsonPropertyName("skipWhenAgentSimulatorOrEcho")]
    public bool SkipWhenAgentSimulatorOrEcho { get; init; }

    [JsonPropertyName("requiredConfigurationValues")]
    public Dictionary<string, List<string>> RequiredConfigurationValues { get; init; } =
        new(StringComparer.OrdinalIgnoreCase);
}