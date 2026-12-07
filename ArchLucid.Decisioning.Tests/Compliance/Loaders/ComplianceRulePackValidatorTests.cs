using System.Text.Json;

using ArchLucid.Decisioning.Compliance.Loaders;
using ArchLucid.Decisioning.Compliance.Models;

using FluentAssertions;

namespace ArchLucid.Decisioning.Tests.Compliance.Loaders;

[Trait("Category", "Unit")]
public sealed class ComplianceRulePackValidatorTests
{
    private static ComplianceRule ValidRule(string ruleId = "rule-1") =>
        new()
        {
            RuleId = ruleId,
            ControlId = "CTL-1",
            ControlName = "Control",
            AppliesToCategory = "network",
            RequiredNodeType = "SecurityBaseline",
            RequiredEdgeType = "PROTECTS",
            Severity = "Warning",
            Description = "Description"
        };

    [Fact]
    public async Task Validate_BundledDefaultPack_Passes()
    {
        string path = Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            "ArchLucid.Decisioning",
            "Compliance",
            "RulePacks",
            "default-compliance.rules.json");
        path = Path.GetFullPath(path);

        FileComplianceRulePackLoader loader = new(path);
        ComplianceRulePack pack = await loader.LoadAsync(CancellationToken.None);

        ComplianceRulePackValidator validator = new();

        FluentActions.Invoking(() => validator.Validate(pack)).Should().NotThrow();
    }

    [Fact]
    public void Validate_RejectsRuleWithBlankAppliesToCategory()
    {
        ComplianceRule broken = ValidRule();
        broken.AppliesToCategory = "  ";

        ComplianceRulePack pack = new()
        {
            RulePackId = "pack",
            Version = "1",
            Rules = [broken]
        };

        ComplianceRulePackValidator validator = new();

        FluentActions
            .Invoking(() => validator.Validate(pack))
            .Should()
            .Throw<InvalidOperationException>()
            .WithMessage("*AppliesToCategory*");
    }

    [Fact]
    public void ValidateRuleDocument_RejectsMissingSeverity()
    {
        ComplianceRuleDocument doc = new()
        {
            RuleId = "r1",
            ControlId = "c",
            ControlName = "n",
            AppliesToCategory = "network",
            RequiredNodeType = "SecurityBaseline",
            RequiredEdgeType = "PROTECTS",
            Severity = null,
            Description = "d"
        };

        FluentActions
            .Invoking(() => ComplianceRulePackValidator.ValidateRuleDocument(doc))
            .Should()
            .Throw<InvalidOperationException>()
            .WithMessage("*Severity*");
    }

    [Fact]
    public void DeserializeRuleDocument_WithoutSeverity_DoesNotCoerceWarning()
    {
        const string json = """
            {
              "ruleId": "r1",
              "controlId": "c",
              "controlName": "n",
              "appliesToCategory": "network",
              "requiredNodeType": "SecurityBaseline",
              "requiredEdgeType": "PROTECTS",
              "description": "d"
            }
            """;

        ComplianceRuleDocument? doc = JsonSerializer.Deserialize<ComplianceRuleDocument>(
            json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        doc.Should().NotBeNull();
        doc!.Severity.Should().BeNull();
    }
}