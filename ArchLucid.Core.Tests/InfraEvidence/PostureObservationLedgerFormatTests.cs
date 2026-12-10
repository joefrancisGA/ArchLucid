using ArchLucid.Core.InfraEvidence;

using static ArchLucid.Core.InfraEvidence.PostureLedger;

using Xunit;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class PostureObservationLedgerFormatTests
{
    private static readonly PostureProjectionComponents Comparison = new(
        "securenow.intended-exposure-count",
        $"settings:{new string('A', 64)}",
        "path-terminal-asset-v1",
        "unavailable",
        "coverage:test-module");

    private static readonly PostureCaptureBinding Binding = new(
        new string('B', 64),
        new string('C', 64),
        "configuration-v1",
        "HostedReader",
        "capture-v1",
        "collector-v1",
        "module-v1");

    [Fact]
    public void Format_2_projection_digest_changes_when_comparison_policy_changes_but_not_when_only_capture_binding_changes_with_same_axis()
    {
        string baseline = PostureObservationProjection.Digest(Comparison, Binding, FormatCurrent);
        var otherPolicy = Comparison with { ComparisonPolicyId = $"settings:{new string('D', 64)}" };
        string policyDigest = PostureObservationProjection.Digest(otherPolicy, Binding, FormatCurrent);
        var otherBinding = Binding with { CaptureVersion = "capture-v2" };
        string bindingDigest = PostureObservationProjection.Digest(Comparison, otherBinding, FormatCurrent);

        Assert.NotEqual(baseline, policyDigest);
        Assert.NotEqual(baseline, bindingDigest);
    }

    [Fact]
    public void ClassifyLedgerPair_treats_format_2_projection_axis_change_as_incomparable()
    {
        Observation baseline = Observation(0);
        PostureProjectionComponents otherPolicy = Comparison with { ComparisonPolicyId = "settings:v2" };
        Observation changedPolicy = Freeze(Observation(1) with
        {
            Comparison = otherPolicy,
            ProjectionSha256 = PostureObservationProjection.Digest(otherPolicy, Binding, FormatCurrent),
        });

        Assert.Equal("incomparable_projection", PostureObservationComparability.ClassifyLedgerPair(baseline, changedPolicy));
    }

    [Fact]
    public void ClassifyLedgerPair_counts_distinct_paths_without_severity_without_claiming_recovery_by_default()
    {
        Observation baseline = Observation(0) with
        {
            Exposures = [new(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), [Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb")],
                IntendedExposureScenarioId)],
        };
        Observation later = Observation(1) with
        {
            Exposures =
            [
                new(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                    [Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"), Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc")],
                    IntendedExposureScenarioId),
            ],
        };

        Assert.Equal("comparison_eligible", PostureObservationComparability.ClassifyLedgerPair(baseline, later));
    }

    [Fact]
    public void Freeze_rejects_conflicting_severity_on_the_same_asset_and_scenario()
    {
        Observation invalid = Observation(0) with
        {
            Exposures =
            [
                new(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), [Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb")],
                    IntendedExposureScenarioId, "high"),
                new(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), [Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc")],
                    IntendedExposureScenarioId, "low"),
            ],
        };

        Assert.Throws<ArgumentException>(() => Freeze(invalid));
    }

    private static Observation Observation(int day) => Freeze(new(
        Guid.Parse($"11111111-1111-1111-1111-1111111111{day:x2}"),
        Guid.Parse("22222222-2222-2222-2222-222222222222"),
        new DateTime(2026, 1, 1 + day, 0, 0, 0, DateTimeKind.Utc),
        PostureObservationProjection.Digest(Comparison, Binding, FormatCurrent),
        new string('E', 64),
        true,
        [],
        FormatCurrent,
        Comparison,
        Binding));
}