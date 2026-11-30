using ArchLucid.Application.Runs.Orchestration;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Runs.Orchestration;

[Trait("Category", "Unit")]
public sealed class TerraformAzurermResourceTypeParserTests
{
    [Fact]
    public void TryStripTrailingInstanceKey_treats_quoted_and_unquoted_for_each_keys_as_same_root()
    {
        const string root = "azurerm_app_service.main";

        TerraformAzurermResourceTypeParser.TryStripTrailingInstanceKey($"{root}[\"primary\"]")
            .Should()
            .Be(root);

        TerraformAzurermResourceTypeParser.TryStripTrailingInstanceKey($"{root}[primary]")
            .Should()
            .Be(root);
    }

    [Fact]
    public void CanonicalizeTerraformAddressForLookup_strips_single_and_double_quotes_from_instance_keys()
    {
        const string root = "azurerm_app_service.main";

        TerraformAzurermResourceTypeParser.CanonicalizeTerraformAddressForLookup($"{root}['primary']")
            .Should()
            .Be($"{root}[primary]");

        TerraformAzurermResourceTypeParser.CanonicalizeTerraformAddressForLookup($"{root}[\"primary\"]")
            .Should()
            .Be($"{root}[primary]");
    }

    [Theory]
    [InlineData("module.regions[\"west\"].azurerm_storage_account.logs[\"team.azurerm_blue\"]", "storage_account",
        "azurerm_storage_account.logs[team.azurerm_blue]")]
    [InlineData("module.regions[\"west\"].azuread_application.portal[\"team.azurerm_blue\"]", "azuread_application",
        "azuread_application.portal[team.azurerm_blue]")]
    [InlineData("azurerm_storage_account.logs[team.azuread_green]", "storage_account",
        "azurerm_storage_account.logs[team.azuread_green]")]
    [InlineData("azurerm_storage_account.logs[\"team]blue.azuread_green\"]", "storage_account",
        "azurerm_storage_account.logs[\"team]blue.azuread_green\"]")]
    [InlineData("module.regions[\"team\\\"].azurerm_blue\"].azurerm_storage_account.logs[0]", "storage_account",
        "azurerm_storage_account.logs[0]")]
    public void Resource_type_tokens_inside_instance_keys_are_not_resource_types(string sourceId, string slug, string leaf)
    {
        TerraformAzurermResourceTypeParser.TryParseSlug(sourceId).Should().Be(slug);
        TerraformAzurermResourceTypeParser.TryParseLeafResourceAddress(sourceId).Should().Be(leaf);
        TopologyProposalTerraformSourceIdHeuristics.TryNormalizeTerraformEndpointIdentity(sourceId).Should().Be(leaf);
        TerraformAzurermResourceTypeParser.TryStripTrailingInstanceKey(leaf).Should().Be(leaf[..leaf.IndexOf('[')]);
        TopologyProposalTerraformSourceIdHeuristics.LooksLikeTerraformServiceSourceId(sourceId).Should().BeTrue();
    }

    [Fact]
    public void Non_azure_resource_with_azure_text_in_its_key_is_not_recognized_as_azure()
    {
        const string sourceId = "aws_s3_bucket.logs[\"team.azurerm_storage_account.blue\"]";

        TerraformAzurermResourceTypeParser.TryParseSlug(sourceId).Should().BeNull();
        TerraformAzurermResourceTypeParser.TryParseLeafResourceAddress(sourceId).Should().BeNull();
        TopologyProposalTerraformSourceIdHeuristics.LooksLikeTerraformDatastoreSourceId(sourceId).Should().BeFalse();
    }
}
