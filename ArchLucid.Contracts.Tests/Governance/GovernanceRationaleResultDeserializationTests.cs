using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class GovernanceRationaleResultDeserializationTests
{
    [Fact]
    public void Deserialize_null_bullets_yields_empty_list_not_null()
    {
        const string json = """
            {
              "schemaVersion": 1,
              "approvalRequestId": "req-1",
              "summary": "summary",
              "bullets": null
            }
            """;

        GovernanceRationaleResult result =
            JsonSerializer.Deserialize<GovernanceRationaleResult>(json, ContractJson.Default)!;

        result.Bullets.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_bullets_yields_empty_list_not_null()
    {
        const string json = """
            {
              "schemaVersion": 1,
              "approvalRequestId": "req-9",
              "summary": "Deterministic review context"
            }
            """;

        GovernanceRationaleResult result =
            JsonSerializer.Deserialize<GovernanceRationaleResult>(json, ContractJson.Default)!;

        result.Bullets.Should().NotBeNull().And.BeEmpty();
        result.ApprovalRequestId.Should().Be("req-9");
    }

    [Fact]
    public void Deserialize_populated_bullets_preserves_ordered_rationale_lines()
    {
        const string json = """
            {
              "schemaVersion": 1,
              "approvalRequestId": "req-10",
              "summary": "Promotion context",
              "bullets": [
                "Manifest version 3 introduces two new findings.",
                "Prior promotion to staging succeeded."
              ]
            }
            """;

        GovernanceRationaleResult result =
            JsonSerializer.Deserialize<GovernanceRationaleResult>(json, ContractJson.Default)!;

        result.Bullets.Should().HaveCount(2);
        result.Bullets[1].Should().Contain("staging");
    }
}
