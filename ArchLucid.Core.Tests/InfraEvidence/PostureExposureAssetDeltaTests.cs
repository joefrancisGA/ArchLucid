using ArchLucid.Core.InfraEvidence;

using FluentAssertions;

using static ArchLucid.Core.InfraEvidence.PostureLedger;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class PostureExposureAssetDeltaTests
{
    private static readonly Guid AssetA = Guid.NewGuid();
    private static readonly Guid AssetB = Guid.NewGuid();
    private static readonly Guid AssetC = Guid.NewGuid();
    private static readonly Guid Path = Guid.NewGuid();

    [Fact]
    public void Churn_counts_new_resolved_and_evidenced_critical_without_double_counting_paths()
    {
        Exposure baselineA = new(AssetA, [Path]);
        Exposure baselineB = new(AssetB, [Path]);
        Exposure latestA = new(AssetA, [Path]);
        Exposure latestC = new(AssetC, [Path], CriticalityMethodId: "tier-v1", CriticalityValue: "critical");

        PostureExposureAssetDelta.Result delta = PostureExposureAssetDelta.Compare([baselineA, baselineB], [latestA, latestC]);

        delta.NewlyExposed.Should().Equal([AssetC]);
        delta.Resolved.Should().Equal([AssetB]);
        delta.NewlyExposedCritical.Should().Equal([AssetC]);
    }

    [Fact]
    public void Unavailable_criticality_method_does_not_infer_critical_assets()
    {
        Exposure exposure = new(AssetC, [Path], CriticalityMethodId: PostureExposureAssetDelta.CriticalityMethodUnavailable,
            CriticalityValue: "critical");

        PostureExposureAssetDelta.IsEvidencedCritical(exposure).Should().BeFalse();
    }
}