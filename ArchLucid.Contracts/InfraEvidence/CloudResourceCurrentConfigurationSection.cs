using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class CloudResourceCurrentConfigurationSection
{
    public Guid SnapshotId
    {
        get;
        set;
    }

    public string AzureResourceId
    {
        get;
        set;
    } = string.Empty;

    public string ResourceType
    {
        get;
        set;
    } = string.Empty;

    public string? ResourceGroup
    {
        get;
        set;
    }

    public string? Region
    {
        get;
        set;
    }

    private Dictionary<string, string> properties = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, string> Properties
    {
        get => properties;
        set => properties = NormalizeKeys(value);
    }

    private Dictionary<string, string> tags = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, string> Tags
    {
        get => tags;
        set => tags = NormalizeKeys(value);
    }

    private static Dictionary<string, string> NormalizeKeys(Dictionary<string, string>? value)
    {
        if (value is null || value.Comparer == StringComparer.OrdinalIgnoreCase)
            return ContractCollectionDefaults.CoalesceStringDictionaryOrdinalIgnoreCase(value);

        Dictionary<string, string> normalized = new(value.Count, StringComparer.OrdinalIgnoreCase);
        // Match the hub projection: keep the first value for keys that differ only by case.
        foreach ((string key, string entryValue) in value)
            normalized.TryAdd(key, entryValue);

        return normalized;
    }
}
