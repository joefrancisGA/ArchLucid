using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.ProductLearning.Planning;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.ProductLearning;

[Trait("Category", "Unit")]
public sealed class ProductLearningImprovementPlanRecordDeserializationTests
{
    [Fact]
    public void Deserialize_null_action_steps_yields_empty_list_not_null()
    {
        const string json = """
            {
              "planId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "tenantId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "workspaceId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
              "projectId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
              "themeId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
              "title": "Reduce triage friction",
              "summary": "Follow-on from theme",
              "actionSteps": null,
              "priorityScore": 10,
              "status": "Proposed",
              "createdUtc": "2026-10-29T12:00:00Z"
            }
            """;

        ProductLearningImprovementPlanRecord? record =
            JsonSerializer.Deserialize<ProductLearningImprovementPlanRecord>(json, ContractJson.CamelCaseCompact);

        record.Should().NotBeNull();
        record!.ActionSteps.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_populated_plan_preserves_action_ordinals_and_acceptance_criteria()
    {
        const string json = """
            {
              "actionSteps": [
                {
                  "ordinal": 1,
                  "actionType": "Investigate",
                  "description": "Measure current triage time",
                  "acceptanceCriteria": "Record a baseline from three reviews"
                },
                {
                  "ordinal": 2,
                  "actionType": "UX",
                  "description": "Reduce repeat triage inputs",
                  "acceptanceCriteria": "Remove one redundant entry step"
                }
              ]
            }
            """;

        ProductLearningImprovementPlanRecord record =
            JsonSerializer.Deserialize<ProductLearningImprovementPlanRecord>(json, ContractJson.CamelCaseCompact)!;

        record.ActionSteps.Should().SatisfyRespectively(
            first =>
            {
                first.Ordinal.Should().Be(1);
                first.ActionType.Should().Be("Investigate");
                first.Description.Should().Be("Measure current triage time");
                first.AcceptanceCriteria.Should().Be("Record a baseline from three reviews");
            },
            second =>
            {
                second.Ordinal.Should().Be(2);
                second.ActionType.Should().Be("UX");
                second.Description.Should().Be("Reduce repeat triage inputs");
                second.AcceptanceCriteria.Should().Be("Remove one redundant entry step");
            });
    }
}
