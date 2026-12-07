using System.Text.Json;

using ArchLucid.Contracts.Compliance;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Governance.PolicyPacks;
using ArchLucid.Core.Governance.PolicyPacks.CuratedRules;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class TenantCuratedComplianceRulePackMergerTests
{
    [Fact]
    public void Merge_WhenCuratedMetadataContainsDuplicateRuleIds_ThrowsInvalidOperationException()
    {
        ComplianceRulePack file = new()
        {
            RulePackId = "file",
            Name = "File",
            Version = "1",
            RulePackHash = "h",
            SourcePath = "p",
            Rules =
            [
                new ComplianceRule
                {
                    RuleId = "a",
                    ControlId = "c",
                    ControlName = "n",
                    AppliesToCategory = "cat",
                    RequiredNodeType = "nt",
                    RequiredEdgeType = "et",
                    Description = "d",
                    Severity = "Warning",
                },
            ],
        };

        string curatedJson = JsonSerializer.Serialize(
            new
            {
                schemaVersion = 1,
                kind = "archlucid.policyPack.curatedRules.v1",
                pack = new { name = "TenantPack", version = "2.0.0" },
                rules = new[]
                {
                    new
                    {
                        id = "shared",
                        title = "One",
                        description = "Curated description",
                        severity = "High",
                    },
                    new
                    {
                        id = "SHARED",
                        title = "Two",
                        description = "Curated description",
                        severity = "Medium",
                    },
                },
            },
            PolicyPackJsonSerializerOptions.Default);

        PolicyPackContentDocument effective = new()
        {
            Metadata = { [PolicyPackCuratedRulesMetadataKey.V1] = curatedJson },
        };

        Action act = () => TenantCuratedComplianceRulePackMerger.MergeFilePackWithCuratedFromGovernance(file, effective);

        act.Should()
            .Throw<InvalidOperationException>()
            .WithMessage($"*duplicate rule ids*TenantPack*2.0.0*shared*");
    }
}