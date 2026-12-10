using System.Text.Json.Serialization;

namespace ArchLucid.Architecture.Tests.ModularDeployment;

internal sealed class ReplaceableUnitRegistryDocument
{
    public int SchemaVersion
    {
        get;
        set;
    }

    public ReplaceableUnitRegistrationDoor RegistrationDoor
    {
        get;
        set;
    } = new();

    public IReadOnlyList<ReplaceableUnitEntry> Units
    {
        get;
        set;
    } = [];

    public IReadOnlyList<string> ExplicitlyOutOfScope
    {
        get;
        set;
    } = [];
}

internal sealed class ReplaceableUnitRegistrationDoor
{
    public string InvariantId
    {
        get;
        set;
    } = string.Empty;

    public string EntryType
    {
        get;
        set;
    } = string.Empty;

    public string OrchestratorMethod
    {
        get;
        set;
    } = string.Empty;
}

internal sealed class ReplaceableUnitEntry
{
    public string Id
    {
        get;
        set;
    } = string.Empty;

    public string DisplayName
    {
        get;
        set;
    } = string.Empty;

    public IReadOnlyList<string> PortTypes
    {
        get;
        set;
    } = [];

    [JsonPropertyName("compositionFacadeMethods")]
    public IReadOnlyList<string>? CompositionFacadeMethods
    {
        get;
        set;
    }

    [JsonPropertyName("configurationKeys")]
    public IReadOnlyList<string>? ConfigurationKeys
    {
        get;
        set;
    }
}