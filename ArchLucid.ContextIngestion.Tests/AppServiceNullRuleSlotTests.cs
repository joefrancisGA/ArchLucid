using ArchLucid.ContextIngestion.Canonicalization;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AppServiceNullRuleSlotTests
{
    [Theory]
    [InlineData("""[null, {"ipAddress":"192.0.2.10"}, null]""")]
    [InlineData("""[null, {"ip_address":"192.0.2.10"}, null]""")]
    public void Null_rule_slots_are_ignored_without_renumbering_valid_unnamed_rules(string rules)
    {
        CanonicalObject service = new()
        {
            ObjectId = "app-example",
            ObjectType = "TopologyResource",
            Name = "Example service",
            SourceType = "InfrastructureDeclaration",
            SourceId = "example-declaration",
            Properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["resourceType"] = "Microsoft.Web/sites",
                ["ipSecurityRestrictions"] = rules,
            },
        };

        IReadOnlyList<CanonicalObject> expanded = AppServiceNetworkAccessSecurityBaselineExpander.Expand([service]);

        Assert.Same(service, expanded[0]);
        CanonicalObject rule = Assert.Single(expanded, item => item.ObjectType == "SecurityBaseline");
        Assert.Equal("app-service-iprule-1", rule.Properties["controlId"]);
        Assert.Equal("192.0.2.10", rule.Properties["ipAddress"]);
        Assert.Equal("obj-app-example", rule.Properties["protectedTopologyNodeIds"]);
        Assert.Equal(service.SourceId, rule.SourceId);
    }

    [Fact]
    public void Named_rule_evidence_ids_stay_with_their_rules_when_reordered()
    {
        static Dictionary<string, CanonicalObject> ExpandByAddress(string rules)
        {
            CanonicalObject service = new()
            {
                ObjectId = "app-example",
                ObjectType = "TopologyResource",
                Name = "Example service",
                SourceType = "InfrastructureDeclaration",
                SourceId = "example-declaration",
                Properties = new Dictionary<string, string>
                {
                    ["resourceType"] = "Microsoft.Web/sites",
                    ["ipSecurityRestrictions"] = rules,
                },
            };

            return AppServiceNetworkAccessSecurityBaselineExpander.Expand([service])
                .Where(item => item.ObjectType == "SecurityBaseline")
                .ToDictionary(item => item.Properties["ipAddress"]);
        }

        Dictionary<string, CanonicalObject> first = ExpandByAddress("""
            [
              { "name": " Office ", "ipAddress": "192.0.2.10" },
              { "name": "Studio", "ipAddress": "192.0.2.11" }
            ]
            """);
        Dictionary<string, CanonicalObject> reordered = ExpandByAddress("""
            [
              { "name": "studio", "ipAddress": "192.0.2.11" },
              { "name": "OFFICE", "ipAddress": "192.0.2.10" }
            ]
            """);

        Assert.Equal(2, first.Count);
        Assert.Equal(2, reordered.Count);
        Assert.Equal(first["192.0.2.10"].ObjectId, reordered["192.0.2.10"].ObjectId);
        Assert.Equal(first["192.0.2.11"].ObjectId, reordered["192.0.2.11"].ObjectId);
        Assert.NotEqual(first["192.0.2.10"].ObjectId, first["192.0.2.11"].ObjectId);
        Assert.Equal("app-service-iprule-office", reordered["192.0.2.10"].Properties["controlId"]);
        Assert.Equal("app-service-iprule-studio", reordered["192.0.2.11"].Properties["controlId"]);
    }
}
