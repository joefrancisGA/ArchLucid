using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
public sealed class AzureInventoryDataFlowFloorOracleTests
{
    public static IEnumerable<object[]> OracleCaseFiles =>
        InventoryFloorDataFlowOracleAssuranceFixtureReader
            .ListOracleCaseFilenames()
            .Select(filename => new object[] { filename });

    [Theory]
    [MemberData(nameof(OracleCaseFiles))]
    public void Assurance_fixture_matches_oracle_expectations(string caseFilename)
    {
        string json = InventoryFloorDataFlowOracleAssuranceFixtureReader.ReadText(caseFilename);
        AzureInventoryDataFlowFloorOracleAssuranceCase assuranceCase =
            AzureInventoryDataFlowFloorOracleAssuranceCase.Parse(json);

        IReadOnlyList<AzureInventoryDataFlowFloorGap> gaps = assuranceCase.EvaluateGaps();

        if (assuranceCase.ExpectedGapCount is int expectedCount)
        {
            gaps.Count.Should().Be(expectedCount, $"case '{assuranceCase.CaseId}' in {caseFilename}");
        }

        if (assuranceCase.ExpectedGapKinds.Count > 0)
        {
            gaps.Select(gap => gap.Kind).Should().BeEquivalentTo(assuranceCase.ExpectedGapKinds);
        }

        gaps.Should().OnlyContain(gap => gap.Caption == AzureInventoryDataFlowFloorCaptions.InsufficientEvidence);
    }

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
}