using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureInventoryNsgSecurityRuleParserTests
{
    [Fact]
    public void Parse_reads_security_rules_from_json_property()
    {
        Dictionary<string, string> properties = new(StringComparer.Ordinal)
        {
            ["securityRules"] =
                """
                [
                  {
                    "name": "allow-https",
                    "properties": {
                      "protocol": "TCP",
                      "destinationPortRange": "443",
                      "direction": "Inbound",
                      "access": "Allow",
                      "priority": 100,
                      "sourceAddressPrefix": "*",
                      "destinationAddressPrefix": "*"
                    }
                  }
                ]
                """,
        };

        IReadOnlyList<AzureInventoryNsgSecurityRule> rules = AzureInventoryNsgSecurityRuleParser.Parse(properties);

        rules.Should().ContainSingle();
        rules[0].Protocol.Should().Be("TCP");
        rules[0].DestinationPortRange.Should().Be("443");
        rules[0].Direction.Should().Be("Inbound");
        rules[0].Access.Should().Be("Allow");
    }

    [Fact]
    public void Parse_reads_application_security_group_ids_from_security_rules_json()
    {
        const string sourceAsg =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/applicationSecurityGroups/app";
        Dictionary<string, string> properties = new(StringComparer.Ordinal)
        {
            ["securityRules"] =
                $$"""
                [
                  {
                    "properties": {
                      "direction": "Inbound",
                      "access": "Deny",
                      "sourceApplicationSecurityGroups": [ { "id": "{{sourceAsg}}" } ]
                    }
                  }
                ]
                """,
        };

        IReadOnlyList<AzureInventoryNsgSecurityRule> rules = AzureInventoryNsgSecurityRuleParser.Parse(properties);

        rules.Should().ContainSingle();
        rules[0].SourceApplicationSecurityGroupArmIds.Should().ContainSingle().Which.Should().Be(sourceAsg);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("42")]
    [InlineData("[]")]
    public void Parse_skips_a_non_object_row_and_preserves_valid_rules(string nonObjectRow)
    {
        Dictionary<string, string> properties = new(StringComparer.Ordinal)
        {
            ["securityRules"] =
                $$"""
                [
                  { "name": "first", "properties": { "priority": 100 } },
                  {{nonObjectRow}},
                  { "name": "second", "priority": 200 }
                ]
                """,
        };

        IReadOnlyList<AzureInventoryNsgSecurityRule> rules = AzureInventoryNsgSecurityRuleParser.Parse(properties);

        rules.Select(rule => rule.RuleName).Should().Equal("first", "second");
        rules.Select(rule => rule.Priority).Should().Equal("100", "200");
    }

    [Fact]
    public void Parse_reads_destination_port_ranges_when_single_range_is_empty()
    {
        Dictionary<string, string> properties = new(StringComparer.Ordinal)
        {
            ["securityRules"] =
                """
                [
                  {
                    "name": "allow-web",
                    "properties": {
                      "protocol": "TCP",
                      "destinationPortRange": "",
                      "destinationPortRanges": ["443", "80"],
                      "direction": "Inbound",
                      "access": "Allow",
                      "priority": 100,
                      "sourceAddressPrefix": "*"
                    }
                  }
                ]
                """,
        };

        IReadOnlyList<AzureInventoryNsgSecurityRule> rules = AzureInventoryNsgSecurityRuleParser.Parse(properties);

        rules.Should().ContainSingle();
        rules[0].DestinationPortRanges.Should().Equal("443", "80");
    }

    [Fact]
    public void Parse_reads_explicit_flattened_rule_properties_when_suffix_casing_differs()
    {
        string rulePrefix = $"{InventoryDiagramNodeRelationshipPropertyKeys.NsgRulePrefix}0";
        Dictionary<string, string> properties = new(StringComparer.Ordinal)
        {
            [$"{rulePrefix}.Protocol"] = "TCP",
            [$"{rulePrefix}.DestinationPortRange"] = "443",
            [$"{rulePrefix}.Direction"] = "Inbound",
            [$"{rulePrefix}.Access"] = "Allow",
        };

        IReadOnlyList<AzureInventoryNsgSecurityRule> rules = AzureInventoryNsgSecurityRuleParser.Parse(properties);

        rules.Should().ContainSingle();
        rules[0].Protocol.Should().Be("TCP");
        rules[0].DestinationPortRange.Should().Be("443");
        rules[0].Direction.Should().Be("Inbound");
        rules[0].Access.Should().Be("Allow");
    }

    [Fact]
    public void Parse_keeps_optional_names_with_their_own_flattened_rule()
    {
        string prefix = InventoryDiagramNodeRelationshipPropertyKeys.NsgRulePrefix;
        Dictionary<string, string> properties = new(StringComparer.Ordinal)
        {
            [$"{prefix}1.protocol"] = "TCP",
            [$"{prefix}10.protocol"] = "TCP",
            [$"{prefix}10.Name"] = "inventory-display-label",
        };

        IReadOnlyList<AzureInventoryNsgSecurityRule> rules = AzureInventoryNsgSecurityRuleParser.Parse(properties);

        rules.Select(rule => rule.RuleName).Should().BeEquivalentTo(new string?[] { null, "inventory-display-label" });
    }
}
