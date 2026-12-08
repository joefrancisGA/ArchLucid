namespace ArchLucid.Core.AzureExtractor;

public sealed class AzureInventoryDataFlowFloorResource
{
    public required string ResourceId { get; init; }

    public string? ArmType { get; init; }

    public bool IsExternalSource { get; init; }
}