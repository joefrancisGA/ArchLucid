using System.Text.Json;

using ArchLucid.Application.Common;
using ArchLucid.Application.Governance;
using ArchLucid.Application.Governance.PolicyPackDryRun.Stages;
using ArchLucid.Contracts.Compliance;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Llm.Redaction;
using ArchLucid.Core.Persistence.Ports;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class PolicyPackReviewInputValidationTests
{
    [Fact]
    public void Curated_rule_reader_keeps_usable_ids_when_a_row_is_null()
    {
        IReadOnlyCollection<string> ids = PolicyPackCuratedRuleKeyReader.ReadRuleIdsFromMetadata(
            new Dictionary<string, string>
            {
                ["Pack.CuratedRules.V1"] = """{"rules":[{"id":" one "},null,{"id":"two"}]}""",
            });

        Assert.Equal(new[] { "one", "two" }, ids);
    }

    [Fact]
    public async Task Authoring_validation_reports_null_question_and_still_checks_neighboring_questions()
    {
        PolicyPackContentDocument document = JsonSerializer.Deserialize<PolicyPackContentDocument>(
            """
            {
              "complianceRuleKeys": ["tenant-rule"],
              "elicitationQuestions": [
                null,
                { "questionKey": "owner", "prompt": "Who owns this rule?" }
              ]
            }
            """)!;
        document.ElicitationQuestions[1].RuleKeys = ["tenant-rule"];
        Mock<IComplianceRulePackProvider> provider = new();
        provider.Setup(pack => pack.GetRulePackAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new ComplianceRulePack
        {
            RulePackId = "test-pack",
            Name = "Test",
            Version = "1.0.0",
            RulePackHash = "hash",
            SourcePath = "test",
            Rules = [],
        });
        PolicyPackContentAuthoringValidationService service = new(provider.Object);

        PolicyPackContentValidationResponse response = await service.ValidateAsync(document, CancellationToken.None);

        Assert.False(response.Valid);
        Assert.Contains(response.Issues, issue => issue.Kind == PolicyPackContentValidationIssueKind.Error
            && issue.Path == "ElicitationQuestions[0]");
        Assert.Contains(response.Issues, issue => issue.Kind == PolicyPackContentValidationIssueKind.Warning
            && issue.Path == "elicitationQuestions.ruleKeys");
    }

    [Theory]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("-Infinity")]
    [InlineData("1e10000")]
    public void Dry_run_parser_omits_nonfinite_thresholds_without_dropping_finite_values(string invalid)
    {
        PolicyPackDryRunRedactAuditStage stage = new(
            Mock.Of<IPromptRedactor>(), Mock.Of<IAuditService>(), Mock.Of<IActorContext>(),
            NullLogger<PolicyPackDryRunRedactAuditStage>.Instance);

        Dictionary<string, double> thresholds = stage.ParseThresholds(new Dictionary<string, string>
        {
            ["maxCriticalFindings"] = invalid,
            ["maxTotalFindings"] = " 1.25e2 ",
        });

        Assert.False(thresholds.ContainsKey("maxCriticalFindings"));
        Assert.Equal(125d, thresholds["maxTotalFindings"]);
    }
}
