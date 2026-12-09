using System.Collections;

namespace ArchLucid.Integrations.AzureExtractor;

/// <summary>Resource observations with explicit pagination completeness.</summary>
public sealed class HostedAzureArmResourceCollection(
    IReadOnlyList<HostedAzureArmResourceRecord> resources,
    bool partialCollection,
    IReadOnlyDictionary<string, string>? listDocumentsByResourceId = null) : IReadOnlyList<HostedAzureArmResourceRecord>
{
    public bool PartialCollection { get; } = partialCollection;

    public IReadOnlyDictionary<string, string> ListDocumentsByResourceId { get; } =
        listDocumentsByResourceId is null
            ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, string>(listDocumentsByResourceId, StringComparer.OrdinalIgnoreCase);
    public int Count => resources.Count;
    public HostedAzureArmResourceRecord this[int index] => resources[index];
    public IEnumerator<HostedAzureArmResourceRecord> GetEnumerator() => resources.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
