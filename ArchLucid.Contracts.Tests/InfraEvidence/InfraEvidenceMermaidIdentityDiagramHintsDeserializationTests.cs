using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class InfraEvidenceMermaidIdentityDiagramHintsDeserializationTests
{
    private const string PopulatedJson = """
        {
          "inventoryFilteredIdentityArmTypes": [
            {
              "armResourceType": "Microsoft.ManagedIdentity/userAssignedIdentities",
              "resourceCount": 4
            },
            {
              "armResourceType": "Microsoft.Authorization/roleAssignments",
              "resourceCount": 0
            }
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_inventory_filtered_identity_arm_types_yields_empty_list_not_null()
    {
        const string json = """
            {
              "inventoryFilteredIdentityArmTypes": null
            }
            """;

        InfraEvidenceMermaidIdentityDiagramHints? hints =
            JsonSerializer.Deserialize<InfraEvidenceMermaidIdentityDiagramHints>(json, ContractJson.Default);

        hints.Should().NotBeNull();
        hints!.InventoryFilteredIdentityArmTypes.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_arm_types()
    {
        const string json = "{}";

        InfraEvidenceMermaidIdentityDiagramHints? hints =
            JsonSerializer.Deserialize<InfraEvidenceMermaidIdentityDiagramHints>(json, ContractJson.Default);

        hints.Should().NotBeNull();
        hints!.InventoryFilteredIdentityArmTypes.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_arm_type_order_and_zero_count()
    {
        InfraEvidenceMermaidIdentityDiagramHints? hints =
            JsonSerializer.Deserialize<InfraEvidenceMermaidIdentityDiagramHints>(PopulatedJson, ContractJson.Default);

        hints.Should().NotBeNull();
        AssertPopulatedHints(hints!);
    }

    [Fact]
    public void Deserialize_round_trips_arm_types()
    {
        InfraEvidenceMermaidIdentityDiagramHints? hints =
            JsonSerializer.Deserialize<InfraEvidenceMermaidIdentityDiagramHints>(PopulatedJson, ContractJson.Default);

        hints.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(hints, ContractJson.Default);
        InfraEvidenceMermaidIdentityDiagramHints? restored =
            JsonSerializer.Deserialize<InfraEvidenceMermaidIdentityDiagramHints>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedHints(restored!);
        restored.InventoryFilteredIdentityArmTypes.Should().Equal(
            hints!.InventoryFilteredIdentityArmTypes,
            ArmTypeEquals);
    }

    private static void AssertPopulatedHints(InfraEvidenceMermaidIdentityDiagramHints hints)
    {
        hints.InventoryFilteredIdentityArmTypes.Should().HaveCount(2);
        AssertArmType(
            hints.InventoryFilteredIdentityArmTypes[0],
            "Microsoft.ManagedIdentity/userAssignedIdentities",
            4);
        // Zero is not null, so ContractJson.Default still writes resourceCount.
        AssertArmType(
            hints.InventoryFilteredIdentityArmTypes[1],
            "Microsoft.Authorization/roleAssignments",
            0);
    }

    private static void AssertArmType(
        InfraEvidenceMermaidIdentityDiagramSuppressedArmType armType,
        string armResourceType,
        int resourceCount)
    {
        armType.ArmResourceType.Should().Be(armResourceType);
        armType.ResourceCount.Should().Be(resourceCount);
    }

    private static bool ArmTypeEquals(
        InfraEvidenceMermaidIdentityDiagramSuppressedArmType left,
        InfraEvidenceMermaidIdentityDiagramSuppressedArmType right)
    {
        return left.ArmResourceType == right.ArmResourceType
            && left.ResourceCount == right.ResourceCount;
    }
}
