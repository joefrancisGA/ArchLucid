namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     One ARM type row in an inventory-floor flattened-key manifest (FND-189).
/// </summary>
public sealed class AzureInventoryFlattenedKeyManifestEntry
{
    public required string ResourceType { get; init; }

    public required IReadOnlyList<string> PromisedKeys { get; init; }
}