using System.Reflection;
using System.Text.Json;

using ArchLucid.Application.Tests.InfraEvidence;

namespace ArchLucid.Api.Tests.Security;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd122HostOperationalPlanReviewDefectHarnessTests
{
    [Fact]
    public void Host_review_authority_defect_catalog_matches_inline_theory()
    {
        using JsonDocument document = AssuranceFixtureReader.ReadJson("fnd122", "host-review-authority-defects.json");
        Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());

        HashSet<string> catalogIds = document.RootElement.GetProperty("defects").EnumerateArray()
            .Select(row => row.GetProperty("id").GetString()!)
            .ToHashSet(StringComparer.Ordinal);
        Assert.Equal(7, catalogIds.Count);

        MethodInfo method = typeof(global::ArchLucid.Api.Tests.HostOperationalPlanReviewAuthorityTests).GetMethod(
            nameof(HostOperationalPlanReviewAuthorityTests.Operational_plan_review_rejects_untrusted_context_before_loading_plan),
            BindingFlags.Public | BindingFlags.Instance)!;

        HashSet<string> inlineIds = method.GetCustomAttributes<InlineDataAttribute>()
            .Select(attribute => (string)attribute.GetData(method).First()[0]!)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Equal(catalogIds, inlineIds);
    }
}