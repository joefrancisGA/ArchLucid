using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
public sealed class AzureInventoryDataFlowFloorOracleTests
{
    [Fact]
    public void FindGaps_reports_source_movement_and_store_hop_when_unpainted()
    {
        const string externalSourceId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.DataFactory/factories/adf1/linkedServices/SqlLinked";
        const string factoryId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.DataFactory/factories/adf1";
        const string storageId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";
        const string peId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateEndpoints/pe1";

        IReadOnlyList<AzureInventoryDataFlowFloorResource> resources =
        [
            new()
            {
                ResourceId = externalSourceId,
                ArmType = "Microsoft.DataFactory/factories/linkedservices",
                IsExternalSource = true,
            },
            new()
            {
                ResourceId = storageId,
                ArmType = "Microsoft.Storage/storageAccounts",
                IsExternalSource = false,
            },
        ];

        IReadOnlyList<AzureInventoryDataFlowFloorRelationship> relationships =
        [
            new()
            {
                FromResourceId = factoryId,
                ToResourceId = storageId,
                AssociationType = AzureInventoryRelationshipAssociationTypes.AdfWritesTo,
                FromArmType = "Microsoft.DataFactory/factories",
                ToArmType = "Microsoft.Storage/storageAccounts",
            },
            new()
            {
                FromResourceId = peId,
                ToResourceId = storageId,
                AssociationType = AzureInventoryRelationshipAssociationTypes.PeReachableTarget,
                FromArmType = "Microsoft.Network/privateEndpoints",
                ToArmType = "Microsoft.Storage/storageAccounts",
            },
        ];

        IReadOnlyList<AzureInventoryDataFlowFloorGap> gaps =
            AzureInventoryDataFlowFloorOracle.FindGaps(
                resources,
                relationships,
                canvasNodeIds: new HashSet<string>(StringComparer.OrdinalIgnoreCase),
                paintedEdgeKeys: new HashSet<string>(StringComparer.OrdinalIgnoreCase));

        gaps.Should().Contain(g => g.Kind == AzureInventoryDataFlowFloorGapKind.SourceCard && g.SubjectId == externalSourceId);
        gaps.Should().Contain(
            g =>
                g.Kind == AzureInventoryDataFlowFloorGapKind.MovementEdge
                && g.AssociationType == AzureInventoryRelationshipAssociationTypes.AdfWritesTo);
        gaps.Should().Contain(
            g =>
                g.Kind == AzureInventoryDataFlowFloorGapKind.StoreReachHop
                && g.AssociationType == AzureInventoryRelationshipAssociationTypes.PeReachableTarget);
        gaps.Should().OnlyContain(g => g.Caption == AzureInventoryDataFlowFloorCaptions.InsufficientEvidence);
    }

    [Fact]
    public void FindGaps_is_empty_when_canvas_and_edges_satisfy_floor_case()
    {
        const string externalSourceId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.DataFactory/factories/adf1/linkedServices/SqlLinked";
        const string factoryId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.DataFactory/factories/adf1";
        const string storageId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";

        IReadOnlyList<AzureInventoryDataFlowFloorResource> resources =
        [
            new()
            {
                ResourceId = externalSourceId,
                ArmType = "Microsoft.DataFactory/factories/linkedservices",
                IsExternalSource = true,
            },
        ];

        IReadOnlyList<AzureInventoryDataFlowFloorRelationship> relationships =
        [
            new()
            {
                FromResourceId = factoryId,
                ToResourceId = storageId,
                AssociationType = AzureInventoryRelationshipAssociationTypes.AdfWritesTo,
                FromArmType = "Microsoft.DataFactory/factories",
                ToArmType = "Microsoft.Storage/storageAccounts",
            },
        ];

        HashSet<string> canvasNodeIds = new(StringComparer.OrdinalIgnoreCase) { externalSourceId };
        HashSet<string> paintedEdgeKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            AzureInventoryDataFlowFloorOracle.BuildEdgeKey(
                factoryId,
                AzureInventoryRelationshipAssociationTypes.AdfWritesTo,
                storageId),
        };

        IReadOnlyList<AzureInventoryDataFlowFloorGap> gaps =
            AzureInventoryDataFlowFloorOracle.FindGaps(resources, relationships, canvasNodeIds, paintedEdgeKeys);

        gaps.Should().BeEmpty();
    }

    [Fact]
    public void Mini_assurance_fixture_matches_oracle_expectations()
    {
        string fixturePath = LocateMiniCaseFixture();

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(fixturePath));
        JsonElement root = document.RootElement;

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
                        && external.ValueKind == JsonValueKind.True,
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
                    FromArmType = relationshipElement.TryGetProperty("fromArmType", out JsonElement fromArmType)
                        ? fromArmType.GetString()
                        : null,
                    ToArmType = relationshipElement.TryGetProperty("toArmType", out JsonElement toArmType)
                        ? toArmType.GetString()
                        : null,
                });
        }

        HashSet<string> canvasNodeIds = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> paintedEdgeKeys = new(StringComparer.OrdinalIgnoreCase);

        IReadOnlyList<AzureInventoryDataFlowFloorGap> gaps =
            AzureInventoryDataFlowFloorOracle.FindGaps(resources, relationships, canvasNodeIds, paintedEdgeKeys);

        gaps.Count.Should().Be(3);
        gaps.Select(g => g.Kind).Should().BeEquivalentTo(
        [
            AzureInventoryDataFlowFloorGapKind.SourceCard,
            AzureInventoryDataFlowFloorGapKind.MovementEdge,
            AzureInventoryDataFlowFloorGapKind.StoreReachHop,
        ]);
    }

    private static string LocateMiniCaseFixture()
    {
        const string relativePath = "tests/assurance/inventory-floor/fnd190-data-flow-floor-oracle-mini-case.json";

        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            string candidate = Path.Combine(directory.FullName, relativePath);

            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException($"Fixture '{relativePath}' was not found.");
    }
}