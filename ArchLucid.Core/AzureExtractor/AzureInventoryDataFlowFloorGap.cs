namespace ArchLucid.Core.AzureExtractor;

public sealed class AzureInventoryDataFlowFloorGap
{
    public required AzureInventoryDataFlowFloorGapKind Kind { get; init; }

    public required string Caption { get; init; }

    public required string SubjectId { get; init; }

    public string? AssociationType { get; init; }

    public string? RelatedResourceId { get; init; }
}