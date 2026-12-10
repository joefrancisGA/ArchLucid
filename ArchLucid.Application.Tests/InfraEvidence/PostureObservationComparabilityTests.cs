using ArchLucid.Core.InfraEvidence;

using static ArchLucid.Core.InfraEvidence.PostureObservationComparability;

using SupportRecord = ArchLucid.Core.InfraEvidence.PostureObservationComparability.Support;
using SpecimenRecord = ArchLucid.Core.InfraEvidence.PostureObservationComparability.Specimen;

using Xunit;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class PostureObservationComparabilityTests
{
    private static readonly SupportRecord FirstPath = new("exposure-a", "asset-a", "high", "path-one");
    private static readonly SupportRecord SecondPath = FirstPath with { Path = "path-two" };
    private static readonly SpecimenRecord Base = new("capture-1", 1, "sealed-pin-1", Supports: [FirstPath]);
    private static readonly SpecimenRecord Later = new("capture-2", 2, "sealed-pin-2", Supports: [FirstPath, SecondPath]);

    [Fact]
    public void Duplicate_capture_delivery_is_not_a_second_observation()
    {
        var replay = Later with { Supports = [SecondPath, FirstPath, FirstPath] };
        Assert.Equal("duplicate", ClassifyPair(Later, replay));
        var grouped = GroupExposures(replay);
        Assert.NotNull(grouped);
        AssertGroup(grouped!, ("exposure-a", "asset-a"), "high", "path-one", "path-two");
    }

    [Theory]
    [InlineData("another-pin", 1, true, true)]
    [InlineData("sealed-pin-1", 4, true, true)]
    [InlineData("sealed-pin-1", 1, false, true)]
    [InlineData("sealed-pin-1", 1, true, false)]
    public void Conflicting_content_under_the_same_capture_key_is_never_a_replacement(
        string sealedPin, int effectiveDay, bool complete, bool includeSupports)
    {
        SupportRecord[] supports = includeSupports ? [FirstPath] : [];
        var conflict = Base with { SealedPin = sealedPin, EffectiveDay = effectiveDay, Complete = complete, Supports = supports };
        Assert.Equal("integrity_conflict", ClassifyPair(Base, conflict));
    }

    [Theory]
    [InlineData("score")]
    [InlineData("policy")]
    [InlineData("identity")]
    [InlineData("criticality")]
    [InlineData("coverage_semantics")]
    public void Each_projection_axis_can_make_unchanged_inventory_incomparable(string axis)
    {
        foreach (SpecimenRecord observation in new[] { Base, Later with { Supports = Base.Supports } })
        {
            Projection projected = axis switch
            {
                "score" => observation.ResolvedProjection with { Score = "v2" },
                "policy" => observation.ResolvedProjection with { Policy = "v2" },
                "identity" => observation.ResolvedProjection with { Identity = "v2" },
                "criticality" => observation.ResolvedProjection with { Criticality = "v2" },
                "coverage_semantics" => observation.ResolvedProjection with { CoverageSemantics = "v2" },
                _ => throw new InvalidOperationException(),
            };
            var specimen = observation with { Projection = projected };
            Assert.Equal("incomparable_projection", ClassifyPair(Base, specimen));
        }
    }

    [Theory]
    [InlineData("tenant")]
    [InlineData("workspace")]
    [InlineData("project")]
    [InlineData("product")]
    [InlineData("boundary")]
    public void Scope_axes_are_not_cross_compared_even_for_the_same_capture(string axis)
    {
        Scope wrongScope = axis switch
        {
            "tenant" => Base.ResolvedScope with { Tenant = "foreign" },
            "workspace" => Base.ResolvedScope with { Workspace = "foreign" },
            "project" => Base.ResolvedScope with { Project = "foreign" },
            "product" => Base.ResolvedScope with { Product = "foreign" },
            "boundary" => Base.ResolvedScope with { Boundary = "foreign" },
            _ => throw new InvalidOperationException(),
        };
        var specimen = Base with { Scope = wrongScope };
        Assert.Equal("incomparable_scope", ClassifyPair(Base, specimen));
    }

    [Fact]
    public void Partial_empty_inventory_and_conflicting_support_are_not_recovery()
    {
        var absentButPartial = Later with { Complete = false, Supports = [] };
        var conflicting = Later with
        {
            Supports = [FirstPath, SecondPath with { Severity = "low" }],
        };
        Assert.Equal("unknown", ClassifyPair(Base, absentButPartial));
        Assert.Equal("unknown", ClassifyPair(Base, conflicting));
        Assert.Equal("unknown", ClassifyPair(Base with { Complete = false }, Later));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Late_older_capture_or_equal_effective_time_does_not_advance_the_baseline(int day)
    {
        Assert.Equal("no_forward_transition", ClassifyPair(Base, Later with { EffectiveDay = day }));
    }

    [Fact]
    public void Overlapping_paths_do_not_add_exposures_but_distinct_assets_and_scenarios_do()
    {
        var otherAsset = FirstPath with { Asset = "asset-b" };
        var otherScenario = FirstPath with { Scenario = "exposure-b" };
        var observed = Later with { Supports = [.. Later.Supports!, otherAsset, otherScenario] };
        Assert.Equal("comparison_eligible", ClassifyPair(Base, observed));
        var grouped = GroupExposures(observed);
        Assert.NotNull(grouped);
        AssertGroup(grouped!, ("exposure-a", "asset-a"), "high", "path-one", "path-two");
        AssertGroup(grouped, ("exposure-a", "asset-b"), "high", "path-one");
        AssertGroup(grouped, ("exposure-b", "asset-a"), "high", "path-one");
    }

    [Fact]
    public void Complete_empty_later_capture_is_eligible_but_does_not_reset_the_baseline()
    {
        var completeEmpty = Later with { Supports = [] };
        Assert.Equal("comparison_eligible", ClassifyPair(Base, completeEmpty));
        var grouped = GroupExposures(Base);
        Assert.NotNull(grouped);
        AssertGroup(grouped!, ("exposure-a", "asset-a"), "high", "path-one");
    }

    private static void AssertGroup(
        IReadOnlyDictionary<(string Scenario, string Asset), (string Severity, HashSet<string> Paths)> grouped,
        (string Scenario, string Asset) key,
        string severity,
        params string[] paths)
    {
        (string actualSeverity, HashSet<string> actualPaths) = grouped[key];
        Assert.Equal(severity, actualSeverity);
        Assert.True(new HashSet<string>(paths).SetEquals(actualPaths));
    }
}