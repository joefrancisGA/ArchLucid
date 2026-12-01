using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureInventoryRestorePointCollectionSourceParserTests
{
    private const string VirtualMachineArmId =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm-app";

    [Fact]
    public void Parse_source_id_property_returns_protected_vm_arm_id()
    {
        Dictionary<string, string> properties = new(StringComparer.Ordinal)
        {
            ["source.id"] = VirtualMachineArmId,
        };

        AzureInventoryRestorePointCollectionSourceParser.Parse(properties)
            .Should()
            .Be(ArmResourceIdNormalizer.Normalize(VirtualMachineArmId));
    }

    [Fact]
    public void Parse_uses_captured_source_id_when_hydrated_source_is_invalid()
    {
        Dictionary<string, string> properties = new(StringComparer.Ordinal)
        {
            [InventoryDiagramParentAttachmentPropertyKeys.RestorePointSourceArmId] = "%ZZ",
            ["source.id"] = VirtualMachineArmId,
        };

        AzureInventoryRestorePointCollectionSourceParser.Parse(properties)
            .Should().Be(ArmResourceIdNormalizer.Normalize(VirtualMachineArmId));
        AzureInventoryRestorePointCollectionSourceParser.ParseGraphStorageArmId(properties)
            .Should().Be(VirtualMachineArmId);
    }

    [Fact]
    public void Parse_falls_back_to_captured_vm_when_hydrated_source_is_a_vm_extension()
    {
        Dictionary<string, string> properties = new(StringComparer.Ordinal)
        {
            [InventoryDiagramParentAttachmentPropertyKeys.RestorePointSourceArmId] =
                VirtualMachineArmId + "/extensions/agent",
            ["source.id"] = VirtualMachineArmId,
        };

        AzureInventoryRestorePointCollectionSourceParser.Parse(properties)
            .Should().Be(ArmResourceIdNormalizer.Normalize(VirtualMachineArmId));
        AzureInventoryRestorePointCollectionSourceParser.ParseGraphStorageArmId(properties)
            .Should().Be(VirtualMachineArmId);
    }

    [Theory]
    [InlineData("Microsoft.Compute/virtualMachines", false)]
    [InlineData("Microsoft.Compute/virtualMachines/vm-app/extensions/agent", false)]
    [InlineData("Microsoft.Storage/storageAccounts/archive", false)]
    [InlineData("Microsoft.Compute/virtualMachineScaleSets/pool", true)]
    [InlineData("Microsoft.Compute/virtualMachineScaleSets/pool/virtualMachines/0", true)]
    public void Parse_accepts_only_complete_protected_compute_references(
        string providerPath,
        bool expected)
    {
        string sourceArmId = "/subscriptions/sub/resourceGroups/rg/providers/" + providerPath;
        Dictionary<string, string> properties = new(StringComparer.Ordinal)
        {
            ["source"] = $$"""{"id":"{{sourceArmId}}"}""",
        };

        string? expectedArmId = expected ? ArmResourceIdNormalizer.Normalize(sourceArmId) : null;
        Assert.Equal(expectedArmId, AzureInventoryRestorePointCollectionSourceParser.Parse(properties));
        Assert.Equal(expectedArmId, AzureInventoryRestorePointCollectionSourceParser.ParseGraphStorageArmId(properties));
    }

    [Fact]
    public void Parse_uses_source_object_when_higher_priority_sources_are_invalid()
    {
        Dictionary<string, string> properties = new(StringComparer.Ordinal)
        {
            [InventoryDiagramParentAttachmentPropertyKeys.RestorePointSourceArmId] = "null",
            ["source.id"] = "50%",
            ["source"] = $$"""{"id":"{{VirtualMachineArmId}}"}""",
        };

        string normalized = ArmResourceIdNormalizer.Normalize(VirtualMachineArmId);
        AzureInventoryRestorePointCollectionSourceParser.Parse(properties).Should().Be(normalized);
        AzureInventoryRestorePointCollectionSourceParser.ParseGraphStorageArmId(properties).Should().Be(normalized);
    }

    [Fact]
    public void Parse_reads_arm_id_from_json_reference_on_source_id_property()
    {
        Dictionary<string, string> properties = new(StringComparer.Ordinal)
        {
            ["source.id"] =
                """
                {"id":"/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm-app"}
                """,
        };

        AzureInventoryRestorePointCollectionSourceParser.Parse(properties)
            .Should()
            .Be(ArmResourceIdNormalizer.Normalize(VirtualMachineArmId));
    }

    [Fact]
    public void Parse_reads_source_from_doubly_nested_json_reference_blob_on_source_property()
    {
        Dictionary<string, string> properties = new(StringComparer.Ordinal)
        {
            ["source"] =
                """
                {"id":{"id":"/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm-app"}}
                """,
        };

        AzureInventoryRestorePointCollectionSourceParser.Parse(properties)
            .Should()
            .Be(ArmResourceIdNormalizer.Normalize(VirtualMachineArmId));
    }

    [Fact]
    public void Parse_reads_source_from_json_blob_when_inner_arm_key_uses_capital_Id_casing()
    {
        Dictionary<string, string> properties = new(StringComparer.Ordinal)
        {
            ["source"] =
                """
                {"Id":"/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm-app"}
                """,
        };

        AzureInventoryRestorePointCollectionSourceParser.Parse(properties)
            .Should()
            .Be(ArmResourceIdNormalizer.Normalize(VirtualMachineArmId));
    }

    [Fact]
    public void Parse_reads_source_from_json_blob_when_id_inside_is_percent_encoded_plain_arm_scalar()
    {
        string blob = $$"""{"id":"{{Uri.EscapeDataString(VirtualMachineArmId)}}"}""";

        Dictionary<string, string> properties = new(StringComparer.Ordinal)
        {
            ["source"] = blob,
        };

        AzureInventoryRestorePointCollectionSourceParser.Parse(properties)
            .Should()
            .Be(ArmResourceIdNormalizer.Normalize(VirtualMachineArmId));
    }

    [Fact]
    public void Parse_reads_id_from_raw_json_when_another_property_contains_percent_encoding()
    {
        string blob = $$"""{"id":"{{VirtualMachineArmId}}","tag":"a%22b"}""";

        AzureInventoryRestorePointCollectionSourceParser.Parse(
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["source"] = blob,
                })
            .Should()
            .Be(ArmResourceIdNormalizer.Normalize(VirtualMachineArmId));
    }

    [Fact]
    public void Parse_reads_id_from_a_fully_percent_encoded_json_blob()
    {
        string blob = Uri.EscapeDataString($$"""{"id":"{{VirtualMachineArmId}}"}""");

        AzureInventoryRestorePointCollectionSourceParser.Parse(
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["source"] = blob,
                })
            .Should()
            .Be(ArmResourceIdNormalizer.Normalize(VirtualMachineArmId));
    }

    [Fact]
    public void Parse_reads_hydrated_restore_point_source_when_value_is_percent_encoded_plain_arm_scalar()
    {
        Dictionary<string, string> properties = new(StringComparer.Ordinal)
        {
            [InventoryDiagramParentAttachmentPropertyKeys.RestorePointSourceArmId] =
                Uri.EscapeDataString(VirtualMachineArmId),
        };

        AzureInventoryRestorePointCollectionSourceParser.Parse(properties)
            .Should()
            .Be(ArmResourceIdNormalizer.Normalize(VirtualMachineArmId));
    }

    [Fact]
    public void Parse_reads_source_id_when_value_is_percent_encoded_plain_arm_scalar()
    {
        Dictionary<string, string> properties = new(StringComparer.Ordinal)
        {
            ["source.id"] = Uri.EscapeDataString(VirtualMachineArmId),
        };

        AzureInventoryRestorePointCollectionSourceParser.Parse(properties)
            .Should()
            .Be(ArmResourceIdNormalizer.Normalize(VirtualMachineArmId));
    }

    [Fact]
    public void Parse_reads_source_id_when_value_is_double_percent_encoded_plain_arm_scalar()
    {
        Dictionary<string, string> properties = new(StringComparer.Ordinal)
        {
            ["source.id"] = Uri.EscapeDataString(Uri.EscapeDataString(VirtualMachineArmId)),
        };

        AzureInventoryRestorePointCollectionSourceParser.Parse(properties)
            .Should()
            .Be(ArmResourceIdNormalizer.Normalize(VirtualMachineArmId));
    }

    [Fact]
    public void Parse_with_malformed_percent_encoding_does_not_throw()
    {
        string encoded = Uri.EscapeDataString(VirtualMachineArmId);

        Dictionary<string, string> malformedTailProperties = new(StringComparer.Ordinal)
        {
            ["source.id"] = encoded + "%zz",
        };

        Action actTail = () => AzureInventoryRestorePointCollectionSourceParser.Parse(malformedTailProperties);

        actTail.Should().NotThrow();

        Dictionary<string, string> malformedHexProperties = new(StringComparer.Ordinal)
        {
            ["source.id"] = "%zz" + encoded,
        };

        Action actHex = () => AzureInventoryRestorePointCollectionSourceParser.Parse(malformedHexProperties);

        actHex.Should().NotThrow();
        AzureInventoryRestorePointCollectionSourceParser.Parse(malformedHexProperties).Should().BeNull();
    }

    [Fact]
    public void Parse_without_source_returns_null()
    {
        AzureInventoryRestorePointCollectionSourceParser.Parse(new Dictionary<string, string>())
            .Should()
            .BeNull();
    }

    [Fact]
    public void Parse_returns_null_instead_of_throwing_when_percent_encoding_is_malformed()
    {
        Dictionary<string, string> barePercent = new(StringComparer.Ordinal)
        {
            ["source.id"] = "50%",
        };

        Action act = () => AzureInventoryRestorePointCollectionSourceParser.Parse(barePercent);

        act.Should().NotThrow();
        AzureInventoryRestorePointCollectionSourceParser.Parse(barePercent).Should().BeNull();

        // Partially decodable: valid escapes decode, but the malformed "%ZZ" remains.
        Dictionary<string, string> partialDecode = new(StringComparer.Ordinal)
        {
            ["source.id"] = "%2Fsubscriptions%2Fsub%2FresourceGroups%2Frg%ZZ",
        };

        Action partialAct = () => AzureInventoryRestorePointCollectionSourceParser.Parse(partialDecode);

        partialAct.Should().NotThrow();
        AzureInventoryRestorePointCollectionSourceParser.Parse(partialDecode).Should().BeNull();
    }
}
