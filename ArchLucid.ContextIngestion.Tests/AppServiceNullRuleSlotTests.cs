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
}
