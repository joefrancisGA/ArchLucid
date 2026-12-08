namespace ArchLucid.Core.AzureExtractor;

public sealed class AzureInventoryDataFlowFloorRelationship
{
    public required string FromResourceId { get; init; }

    public required string ToResourceId { get; init; }

    public required string AssociationType { get; init; }

    public string? InferenceSource { get; init; }

    public string? FromArmType { get; init; }

    public string? ToArmType { get; init; }
}