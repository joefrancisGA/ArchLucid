using System.Reflection;
using System.Text.Json;

using ArchLucid.Application.Tests.InfraEvidence;

namespace ArchLucid.Api.Tests.Security;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd122OperationalPlanApprovalScenarioHarnessTests
{
    [Fact]
    public void Approval_scenario_catalog_matches_mounted_http_inline_data()
    {
        using JsonDocument document = AssuranceFixtureReader.ReadJson("fnd122", "operational-plan-approval-scenarios.json");
        Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());

        HashSet<string> catalogIds = document.RootElement.GetProperty("scenarios").EnumerateArray()
            .Select(row => row.GetProperty("id").GetString()!)
            .ToHashSet(StringComparer.Ordinal);
        Assert.Equal(7, catalogIds.Count);

        MethodInfo approvalMethod = typeof(SignedReviewedOperationalPlanSourceTests).GetMethod(
            nameof(SignedReviewedOperationalPlanSourceTests.Approval_route_commits_only_a_current_independent_signed_review),
            BindingFlags.Public | BindingFlags.Instance)!;

        HashSet<string> inlineIds = approvalMethod.GetCustomAttributes<InlineDataAttribute>()
            .Select(attribute => (string)attribute.GetData(approvalMethod).First()[0]!)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Equal(catalogIds, inlineIds);

        JsonElement current = document.RootElement.GetProperty("scenarios").EnumerateArray()
            .Single(row => row.GetProperty("id").GetString() == "current");
        Assert.True(current.GetProperty("expect").GetProperty("succeeded").GetBoolean());
        Assert.False(current.GetProperty("expect").GetProperty("authorizesExecution").GetBoolean());
    }
}