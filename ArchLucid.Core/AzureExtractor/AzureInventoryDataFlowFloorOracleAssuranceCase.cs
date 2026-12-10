using System.Text.Json;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     JSON assurance case for the inventory data-flow floor oracle (FND-190).
/// </summary>
public sealed class AzureInventoryDataFlowFloorOracleAssuranceCase
{
    public required string CaseId { get; init; }

    public required IReadOnlyList<AzureInventoryDataFlowFloorResource> Resources { get; init; }

    public required IReadOnlyList<AzureInventoryDataFlowFloorRelationship> Relationships { get; init; }

    public required IReadOnlySet<string> CanvasNodeIds { get; init; }

    public required IReadOnlySet<string> PaintedEdgeKeys { get; init; }

    public IReadOnlyList<AzureInventoryDataFlowFloorGapKind> ExpectedGapKinds { get; init; } =
        [];

    public int? ExpectedGapCount { get; init; }

    public static AzureInventoryDataFlowFloorOracleAssuranceCase Parse(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        string caseId = root.TryGetProperty("caseId", out JsonElement caseIdElement)
            ? caseIdElement.GetString() ?? string.Empty
            : string.Empty;

        List<AzureInventoryDataFlowFloorResource> resources = [];

        foreach (JsonElement resourceElement in root.GetProperty("resources").EnumerateArray())
        {
            resources.Add(
                new AzureInventoryDataFlowFloorResource
                {
                    ResourceId = resourceElement.GetProperty("resourceId").GetString()!,
                    ArmType = resourceElement.TryGetProperty("armType", out JsonElement armType)
                        ? armType.GetString()
                        : null,
                    IsExternalSource = resourceElement.TryGetProperty("isExternalSource", out JsonElement external)
                        && AzureInventoryArmTolerantScalarReader.TryReadBooleanLiteral(external, out bool isExternal)
                        && isExternal,
                });
        }

        List<AzureInventoryDataFlowFloorRelationship> relationships = [];

        foreach (JsonElement relationshipElement in root.GetProperty("relationships").EnumerateArray())
        {
            relationships.Add(
                new AzureInventoryDataFlowFloorRelationship
                {
                    FromResourceId = relationshipElement.GetProperty("fromResourceId").GetString()!,
                    ToResourceId = relationshipElement.GetProperty("toResourceId").GetString()!,
                    AssociationType = relationshipElement.GetProperty("associationType").GetString()!,
                    InferenceSource = relationshipElement.TryGetProperty("inferenceSource", out JsonElement inferenceSource)
                        ? inferenceSource.GetString()
                        : null,
                    FromArmType = relationshipElement.TryGetProperty("fromArmType", out JsonElement fromArmType)
                        ? fromArmType.GetString()
                        : null,
                    ToArmType = relationshipElement.TryGetProperty("toArmType", out JsonElement toArmType)
                        ? toArmType.GetString()
                        : null,
                });
        }

        HashSet<string> canvasNodeIds = ReadStringSet(root, "canvasNodeIds");
        HashSet<string> paintedEdgeKeys = ReadStringSet(root, "paintedEdgeKeys");
        List<AzureInventoryDataFlowFloorGapKind> expectedGapKinds = ReadExpectedGapKinds(root);

        int? expectedGapCount = null;

        if (root.TryGetProperty("expectedGapCount", out JsonElement expectedCountElement)
            && AzureInventoryArmTolerantScalarReader.TryReadInt32(expectedCountElement, out int parsedGapCount))
        {
            expectedGapCount = parsedGapCount;
        }

        return new AzureInventoryDataFlowFloorOracleAssuranceCase
        {
            CaseId = caseId,
            Resources = resources,
            Relationships = relationships,
            CanvasNodeIds = canvasNodeIds,
            PaintedEdgeKeys = paintedEdgeKeys,
            ExpectedGapKinds = expectedGapKinds,
            ExpectedGapCount = expectedGapCount,
        };
    }

    public IReadOnlyList<AzureInventoryDataFlowFloorGap> EvaluateGaps()
    {
        return AzureInventoryDataFlowFloorOracle.FindGaps(
            Resources,
            Relationships,
            CanvasNodeIds,
            PaintedEdgeKeys);
    }

    private static HashSet<string> ReadStringSet(JsonElement root, string propertyName)
    {
        HashSet<string> values = new(StringComparer.OrdinalIgnoreCase);

        if (!root.TryGetProperty(propertyName, out JsonElement array)
            || array.ValueKind is not JsonValueKind.Array)
        {
            return values;
        }

        foreach (JsonElement item in array.EnumerateArray())
        {
            string? text = item.GetString();

            if (!string.IsNullOrWhiteSpace(text))
            {
                values.Add(text.Trim());
            }
        }

        return values;
    }

    private static List<AzureInventoryDataFlowFloorGapKind> ReadExpectedGapKinds(JsonElement root)
    {
        List<AzureInventoryDataFlowFloorGapKind> kinds = [];

        if (!root.TryGetProperty("expectedGapKinds", out JsonElement array)
            || array.ValueKind is not JsonValueKind.Array)
        {
            return kinds;
        }

        foreach (JsonElement item in array.EnumerateArray())
        {
            string? name = item.GetString();

            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            kinds.Add(ParseExpectedGapKind(name));
        }

        return kinds;
    }

    private static AzureInventoryDataFlowFloorGapKind ParseExpectedGapKind(string name)
    {
        if (name.Equals(nameof(AzureInventoryDataFlowFloorGapKind.SourceCard), StringComparison.OrdinalIgnoreCase))
        {
            return AzureInventoryDataFlowFloorGapKind.SourceCard;
        }

        if (name.Equals(nameof(AzureInventoryDataFlowFloorGapKind.MovementEdge), StringComparison.OrdinalIgnoreCase))
        {
            return AzureInventoryDataFlowFloorGapKind.MovementEdge;
        }

        if (name.Equals(nameof(AzureInventoryDataFlowFloorGapKind.StoreReachHop), StringComparison.OrdinalIgnoreCase))
        {
            return AzureInventoryDataFlowFloorGapKind.StoreReachHop;
        }

        throw new JsonException($"Unknown expectedGapKinds value '{name}'.");
    }
}