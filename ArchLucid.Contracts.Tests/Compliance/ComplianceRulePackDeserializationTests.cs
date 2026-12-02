using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Compliance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Compliance;

[Trait("Category", "Unit")]
public sealed class ComplianceRulePackDeserializationTests
{
    [Fact]
    public void Deserialize_null_version_yields_empty_string_not_null()
    {
        const string json = """
            {
              "rulePackId": "pack-1",
              "version": null
            }
            """;

        ComplianceRulePack? result =
            JsonSerializer.Deserialize<ComplianceRulePack>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.Version.Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_null_rules_yields_empty_list_not_null()
    {
        const string json = """
            {
              "rules": null
            }
            """;

        ComplianceRulePack? result =
            JsonSerializer.Deserialize<ComplianceRulePack>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.Rules.Should().NotBeNull().And.BeEmpty();
    }
    [Fact]
    public void Deserialize_null_rule_pack_identity_strings_yield_empty_strings_not_null()
    {
        const string json = """
            {
              "rulePackId": null,
              "name": null,
              "rulePackHash": null,
              "sourcePath": null,
              "version": null
            }
            """;

        ComplianceRulePack? result =
            JsonSerializer.Deserialize<ComplianceRulePack>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.RulePackId.Should().BeEmpty();
        result.Name.Should().BeEmpty();
        result.RulePackHash.Should().BeEmpty();
        result.SourcePath.Should().BeEmpty();
        result.Version.Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_pack_keeps_cloud_scoped_and_unconditional_rules_distinct()
    {
        const string json = """
            {
              "rulePackId": "backup-pack",
              "version": "1",
              "rules": [
                {
                  "ruleId": "azure-backup",
                  "applicability": {"cloudProviders": ["Azure"]}
                },
                {"ruleId": "verify-restore"}
              ]
            }
            """;

        ComplianceRulePack result = JsonSerializer.Deserialize<ComplianceRulePack>(json, ContractJson.CamelCaseCompact)!;

        result.RulePackId.Should().Be("backup-pack");
        result.Version.Should().Be("1");
        result.Rules.Should().HaveCount(2);
        ComplianceRule scoped = result.Rules.Should().ContainSingle(r => r.RuleId == "azure-backup").Which;
        scoped.Applicability.Should().NotBeNull();
        scoped.Applicability!.CloudProviders.Should().Equal("Azure");
        result.Rules.Should().ContainSingle(r => r.RuleId == "verify-restore").Which.Applicability.Should().BeNull();
    }
}
