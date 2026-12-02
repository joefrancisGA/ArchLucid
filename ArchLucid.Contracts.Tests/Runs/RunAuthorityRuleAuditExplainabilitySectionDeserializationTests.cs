using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Runs;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Runs;

[Trait("Category", "Unit")]
public sealed class RunAuthorityRuleAuditExplainabilitySectionDeserializationTests
{
    [Fact]
    public void Deserialize_null_audit_lists_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "appliedRuleIds": null,
              "acceptedFindingIds": null,
              "requiredFindingIds": null,
              "allowedFindingIds": null,
              "preferredFindingIds": null,
              "rejectedFindingIds": null,
              "notes": null,
              "promptRefs": null
            }
            """;

        RunAuthorityRuleAuditExplainabilitySection? section =
            JsonSerializer.Deserialize<RunAuthorityRuleAuditExplainabilitySection>(json, ContractJson.CamelCaseCompact);

        section.Should().NotBeNull();
        section!.AppliedRuleIds.Should().NotBeNull().And.BeEmpty();
        section.AcceptedFindingIds.Should().NotBeNull().And.BeEmpty();
        section.RequiredFindingIds.Should().NotBeNull().And.BeEmpty();
        section.AllowedFindingIds.Should().NotBeNull().And.BeEmpty();
        section.PreferredFindingIds.Should().NotBeNull().And.BeEmpty();
        section.RejectedFindingIds.Should().NotBeNull().And.BeEmpty();
        section.Notes.Should().NotBeNull().And.BeEmpty();
        section.PromptRefs.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_audit_retains_trace_and_distinct_finding_dispositions()
    {
        const string json = """
            {
              "decisionTraceId": "10000000-0000-4000-8000-000000000001",
              "ruleSetId": "restore-rules",
              "ruleSetVersion": "v2",
              "appliedRuleIds": ["verify-restore"],
              "acceptedFindingIds": ["f-required", "f-optional"],
              "requiredFindingIds": ["f-required"],
              "allowedFindingIds": ["f-optional"],
              "rejectedFindingIds": ["f-unsupported"]
            }
            """;

        RunAuthorityRuleAuditExplainabilitySection section =
            JsonSerializer.Deserialize<RunAuthorityRuleAuditExplainabilitySection>(json, ContractJson.CamelCaseCompact)!;

        section.DecisionTraceId.Should().Be(Guid.Parse("10000000-0000-4000-8000-000000000001"));
        section.RuleSetId.Should().Be("restore-rules");
        section.RuleSetVersion.Should().Be("v2");
        section.AppliedRuleIds.Should().Equal("verify-restore");
        section.AcceptedFindingIds.Should().BeEquivalentTo(new[] { "f-required", "f-optional" });
        section.RequiredFindingIds.Should().Equal("f-required");
        section.AllowedFindingIds.Should().Equal("f-optional");
        section.RejectedFindingIds.Should().Equal("f-unsupported");
    }
}
