using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureInventorySqlDatabasePrincipalParserTests
{
    [Fact]
    public void TryParse_rejects_rows_containing_table_name_field()
    {
        string json = """
                      {
                        "databaseArmId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Sql/servers/sql1/databases/appdb",
                        "principalName": "archlucid-api",
                        "typeDesc": "EXTERNAL_USER",
                        "collectionStatus": "Succeeded",
                        "table_name": "Users"
                      }
                      """;

        using JsonDocument document = JsonDocument.Parse(json);

        bool parsed = AzureInventorySqlDatabasePrincipalParser.TryParse(
            document.RootElement,
            out AzureInventorySqlDatabasePrincipalRow? row,
            out string? errorMessage);

        parsed.Should().BeFalse();
        row.Should().BeNull();
        errorMessage.Should().Contain("table_name");
    }

    [Fact]
    public void TryParse_accepts_external_user_principal_row()
    {
        string json = """
                      {
                        "databaseArmId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Sql/servers/sql1/databases/appdb",
                        "principalName": "archlucid-api",
                        "typeDesc": "EXTERNAL_USER",
                        "collectionStatus": "Succeeded"
                      }
                      """;

        using JsonDocument document = JsonDocument.Parse(json);

        bool parsed = AzureInventorySqlDatabasePrincipalParser.TryParse(
            document.RootElement,
            out AzureInventorySqlDatabasePrincipalRow? row,
            out string? _);

        parsed.Should().BeTrue();
        row!.PrincipalName.Should().Be("archlucid-api");
        row.TypeDesc.Should().Be("EXTERNAL_USER");
    }
    [Fact]
    public void TryParse_keeps_the_principal_name_well_formed_at_its_storage_cap()
    {
        string prefix = new('x', 259);
        JsonElement input = JsonSerializer.SerializeToElement(new
        {
            databaseArmId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Sql/servers/sql1/databases/appdb",
            principalName = prefix + "𠀀tail",
            typeDesc = "EXTERNAL_USER",
            collectionStatus = "Succeeded",
        });

        Assert.True(AzureInventorySqlDatabasePrincipalParser.TryParse(input, out var row, out var error));
        Assert.Null(error);
        Assert.Equal(prefix, row?.PrincipalName);
    }


    [Fact]
    public void TryParse_preserves_a_complete_supplementary_character_at_the_storage_cap()
    {
        string expectedName = new string('x', 258) + "𠀀";
        JsonElement input = JsonSerializer.SerializeToElement(new
        {
            databaseArmId = "/subscriptions/example/resourceGroups/rg/providers/Microsoft.Sql/servers/sql1/databases/appdb",
            principalName = expectedName + "tail",
            typeDesc = "EXTERNAL_USER",
            collectionStatus = "Succeeded",
        });

        Assert.True(AzureInventorySqlDatabasePrincipalParser.TryParse(input, out var row, out var error));
        Assert.Null(error);
        Assert.Equal(expectedName, row?.PrincipalName);
    }
}
