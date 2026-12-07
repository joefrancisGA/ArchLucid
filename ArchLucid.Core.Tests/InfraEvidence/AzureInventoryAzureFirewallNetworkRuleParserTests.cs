using ArchLucid.Core.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureInventoryAzureFirewallNetworkRuleParserTests
{
    [Fact]
    public void Parse_reads_network_rule_collections_json()
    {
        Dictionary<string, string> properties = new(StringComparer.OrdinalIgnoreCase)
        {
            [AzureInventoryAzureFirewallNetworkRuleParser.NetworkRuleCollectionsPropertyKey] = """
                [
                  {
                    "properties": {
                      "priority": 200,
                      "rules": [
                        {
                          "properties": {
                            "name": "allow-internet",
                            "priority": 100,
                            "action": { "type": "Allow" },
                            "sourceAddresses": ["*"],
                            "destinationAddresses": ["*"],
                            "destinationPorts": ["*"],
                            "ipProtocols": ["TCP"]
                          }
                        }
                      ]
                    }
                  }
                ]
                """,
        };

        IReadOnlyList<AzureInventoryAzureFirewallNetworkRule> rules =
            AzureInventoryAzureFirewallNetworkRuleParser.Parse(properties);

        rules.Should().ContainSingle();
        rules[0].Action.Should().Be("Allow");
        rules[0].DestinationAddresses.Should().Contain("*");
    }

    [Fact]
    public void HasNetworkRuleCollections_true_when_parse_returns_rules()
    {
        Dictionary<string, string> properties = new(StringComparer.OrdinalIgnoreCase)
        {
            [AzureInventoryAzureFirewallNetworkRuleParser.NetworkRuleCollectionsPropertyKey] = """
                [
                  {
                    "properties": {
                      "priority": 200,
                      "rules": [
                        {
                          "properties": {
                            "name": "allow-internet",
                            "priority": 100,
                            "action": { "type": "Allow" },
                            "sourceAddresses": ["*"],
                            "destinationAddresses": ["*"],
                            "destinationPorts": ["*"],
                            "ipProtocols": ["TCP"]
                          }
                        }
                      ]
                    }
                  }
                ]
                """,
        };

        AzureInventoryAzureFirewallNetworkRuleParser.HasNetworkRuleCollections(properties).Should().BeTrue();
        AzureInventoryAzureFirewallNetworkRuleParser.Parse(properties).Should().NotBeEmpty();
    }

    [Fact]
    public void Evaluate_allow_rule_matches_internet_flow()
    {
        AzureInventoryAzureFirewallNetworkRule rule = new()
        {
            Priority = 100,
            Action = "Allow",
            SourceAddresses = ["*"],
            DestinationAddresses = ["*"],
            DestinationPorts = ["*"],
            Protocols = ["TCP"],
        };

        AzureInventoryNetworkEdgeControlDecision decision =
            AzureInventoryAzureFirewallNetworkRuleEvaluator.Evaluate(
                [rule],
                hasUnevaluatedApplicationRules: false,
                sourceAddress: "*",
                destinationAddress: "*",
                destinationPort: 443,
                protocol: "TCP");

        decision.Should().Be(AzureInventoryNetworkEdgeControlDecision.Allow);
    }

    [Fact]
    public void Evaluate_deny_rule_blocks_flow()
    {
        AzureInventoryAzureFirewallNetworkRule rule = new()
        {
            Priority = 100,
            Action = "Deny",
            SourceAddresses = ["*"],
            DestinationAddresses = ["*"],
            DestinationPorts = ["*"],
            Protocols = ["TCP"],
        };

        AzureInventoryNetworkEdgeControlDecision decision =
            AzureInventoryAzureFirewallNetworkRuleEvaluator.Evaluate(
                [rule],
                hasUnevaluatedApplicationRules: false,
                sourceAddress: "*",
                destinationAddress: "*",
                destinationPort: 443,
                protocol: "TCP");

        decision.Should().Be(AzureInventoryNetworkEdgeControlDecision.Deny);
    }

    [Fact]
    public void Evaluate_allow_rule_matches_destination_port_in_hyphenated_range()
    {
        AzureInventoryAzureFirewallNetworkRule rule = new()
        {
            Priority = 100,
            Action = "Allow",
            SourceAddresses = ["*"],
            DestinationAddresses = ["*"],
            DestinationPorts = ["8080-8090"],
            Protocols = ["TCP"],
        };

        AzureInventoryNetworkEdgeControlDecision decision =
            AzureInventoryAzureFirewallNetworkRuleEvaluator.Evaluate(
                [rule],
                hasUnevaluatedApplicationRules: false,
                sourceAddress: "10.0.0.1",
                destinationAddress: "10.0.0.2",
                destinationPort: 8085,
                protocol: "TCP");

        decision.Should().Be(AzureInventoryNetworkEdgeControlDecision.Allow);
    }

    [Fact]
    public void Evaluate_deny_rule_matches_destination_port_in_hyphenated_range()
    {
        AzureInventoryAzureFirewallNetworkRule rule = new()
        {
            Priority = 100,
            Action = "Deny",
            SourceAddresses = ["*"],
            DestinationAddresses = ["*"],
            DestinationPorts = ["8080-8090"],
            Protocols = ["TCP"],
        };

        AzureInventoryNetworkEdgeControlDecision decision =
            AzureInventoryAzureFirewallNetworkRuleEvaluator.Evaluate(
                [rule],
                hasUnevaluatedApplicationRules: false,
                sourceAddress: "10.0.0.1",
                destinationAddress: "10.0.0.2",
                destinationPort: 8090,
                protocol: "TCP");

        decision.Should().Be(AzureInventoryNetworkEdgeControlDecision.Deny);
    }

    [Fact]
    public void Evaluate_port_outside_hyphenated_range_does_not_match_allow_rule()
    {
        AzureInventoryAzureFirewallNetworkRule allowRule = new()
        {
            Priority = 100,
            Action = "Allow",
            SourceAddresses = ["*"],
            DestinationAddresses = ["*"],
            DestinationPorts = ["8080-8090"],
            Protocols = ["TCP"],
        };

        AzureInventoryNetworkEdgeControlDecision decision =
            AzureInventoryAzureFirewallNetworkRuleEvaluator.Evaluate(
                [allowRule],
                hasUnevaluatedApplicationRules: false,
                sourceAddress: "10.0.0.1",
                destinationAddress: "10.0.0.2",
                destinationPort: 8079,
                protocol: "TCP");

        decision.Should().Be(AzureInventoryNetworkEdgeControlDecision.Deny);
    }

    [Fact]
    public void Evaluate_single_destination_port_still_matches()
    {
        AzureInventoryAzureFirewallNetworkRule rule = new()
        {
            Priority = 100,
            Action = "Allow",
            SourceAddresses = ["*"],
            DestinationAddresses = ["*"],
            DestinationPorts = ["443"],
            Protocols = ["TCP"],
        };

        AzureInventoryNetworkEdgeControlDecision decision =
            AzureInventoryAzureFirewallNetworkRuleEvaluator.Evaluate(
                [rule],
                hasUnevaluatedApplicationRules: false,
                sourceAddress: "10.0.0.1",
                destinationAddress: "10.0.0.2",
                destinationPort: 443,
                protocol: "TCP");

        decision.Should().Be(AzureInventoryNetworkEdgeControlDecision.Allow);
    }

    [Fact]
    public void Evaluate_wildcard_destination_port_still_matches()
    {
        AzureInventoryAzureFirewallNetworkRule rule = new()
        {
            Priority = 100,
            Action = "Allow",
            SourceAddresses = ["*"],
            DestinationAddresses = ["*"],
            DestinationPorts = ["*"],
            Protocols = ["TCP"],
        };

        AzureInventoryNetworkEdgeControlDecision decision =
            AzureInventoryAzureFirewallNetworkRuleEvaluator.Evaluate(
                [rule],
                hasUnevaluatedApplicationRules: false,
                sourceAddress: "10.0.0.1",
                destinationAddress: "10.0.0.2",
                destinationPort: 12345,
                protocol: "TCP");

        decision.Should().Be(AzureInventoryNetworkEdgeControlDecision.Allow);
    }

    [Fact]
    public void HasApplicationRuleCollections_false_when_property_is_whitespace_only()
    {
        Dictionary<string, string> properties = new(StringComparer.OrdinalIgnoreCase)
        {
            [AzureInventoryAzureFirewallNetworkRuleParser.ApplicationRuleCollectionsPropertyKey] = "   ",
        };

        AzureInventoryAzureFirewallNetworkRuleParser.HasApplicationRuleCollections(properties).Should().BeFalse();
    }

    [Fact]
    public void HasNetworkRuleCollections_false_when_property_is_empty_json_array()
    {
        Dictionary<string, string> properties = new(StringComparer.OrdinalIgnoreCase)
        {
            [AzureInventoryAzureFirewallNetworkRuleParser.NetworkRuleCollectionsPropertyKey] = "[]",
        };

        AzureInventoryAzureFirewallNetworkRuleParser.HasNetworkRuleCollections(properties).Should().BeFalse();
        AzureInventoryAzureFirewallNetworkRuleParser.Parse(properties).Should().BeEmpty();
    }

    [Fact]
    public void HasApplicationRuleCollections_false_when_property_is_empty_json_array()
    {
        Dictionary<string, string> properties = new(StringComparer.OrdinalIgnoreCase)
        {
            [AzureInventoryAzureFirewallNetworkRuleParser.ApplicationRuleCollectionsPropertyKey] = "[]",
        };

        AzureInventoryAzureFirewallNetworkRuleParser.HasApplicationRuleCollections(properties).Should().BeFalse();
    }

    [Fact]
    public void HasApplicationRuleCollections_true_when_property_is_non_empty_json_array()
    {
        Dictionary<string, string> properties = new(StringComparer.OrdinalIgnoreCase)
        {
            [AzureInventoryAzureFirewallNetworkRuleParser.ApplicationRuleCollectionsPropertyKey] = """
                [
                  {
                    "properties": {
                      "priority": 100,
                      "action": { "type": "Allow" },
                      "rules": []
                    }
                  }
                ]
                """,
        };

        AzureInventoryAzureFirewallNetworkRuleParser.HasApplicationRuleCollections(properties).Should().BeTrue();
        AzureInventoryAzureFirewallNetworkRuleParser.HasNetworkRuleCollections(properties).Should().BeFalse();
    }

    [Fact]
    public void HasNetworkRuleCollections_false_when_collections_contain_only_empty_rules_arrays()
    {
        Dictionary<string, string> properties = new(StringComparer.OrdinalIgnoreCase)
        {
            [AzureInventoryAzureFirewallNetworkRuleParser.NetworkRuleCollectionsPropertyKey] = """
                [
                  {
                    "properties": {
                      "priority": 200,
                      "rules": []
                    }
                  }
                ]
                """,
        };

        AzureInventoryAzureFirewallNetworkRuleParser.HasNetworkRuleCollections(properties).Should().BeFalse();
        AzureInventoryAzureFirewallNetworkRuleParser.Parse(properties).Should().BeEmpty();
    }

    [Fact]
    public void HasNetworkRuleCollections_false_when_rules_missing_action()
    {
        Dictionary<string, string> properties = new(StringComparer.OrdinalIgnoreCase)
        {
            [AzureInventoryAzureFirewallNetworkRuleParser.NetworkRuleCollectionsPropertyKey] = """
                [
                  {
                    "properties": {
                      "priority": 200,
                      "rules": [
                        {
                          "properties": {
                            "destinationAddresses": ["*"],
                            "destinationPorts": ["443"],
                            "ipProtocols": ["TCP"]
                          }
                        }
                      ]
                    }
                  }
                ]
                """,
        };

        AzureInventoryAzureFirewallNetworkRuleParser.HasNetworkRuleCollections(properties).Should().BeFalse();
        AzureInventoryAzureFirewallNetworkRuleParser.Parse(properties).Should().BeEmpty();
    }

    [Fact]
    public void HasNetworkRuleCollections_false_when_collection_has_action_but_empty_rules_array()
    {
        Dictionary<string, string> properties = new(StringComparer.OrdinalIgnoreCase)
        {
            [AzureInventoryAzureFirewallNetworkRuleParser.NetworkRuleCollectionsPropertyKey] = """
                [
                  {
                    "properties": {
                      "action": { "type": "Allow" },
                      "priority": 200,
                      "rules": []
                    }
                  }
                ]
                """,
        };

        AzureInventoryAzureFirewallNetworkRuleParser.HasNetworkRuleCollections(properties).Should().BeFalse();
    }
}
