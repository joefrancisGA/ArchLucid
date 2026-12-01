using ArchLucid.Core.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class DefenderSecureScoreRankAdjustmentTests
{
    [Theory]
    [InlineData(DefenderSecureScoreOrdinalBand.Low, 0.5)]
    [InlineData(DefenderSecureScoreOrdinalBand.Medium, 0.25)]
    [InlineData(DefenderSecureScoreOrdinalBand.High, 0)]
    [InlineData(DefenderSecureScoreOrdinalBand.Unknown, 0)]
    public void BlastRadiusPostureAdjustment_maps_ordinal_bands(
        DefenderSecureScoreOrdinalBand band,
        decimal expectedAdjustment)
    {
        DefenderSecureScoreRankAdjustment.BlastRadiusPostureAdjustment(band).Should().Be(expectedAdjustment);
    }

    [Theory]
    [InlineData(DefenderSecureScoreOrdinalBand.Low, "defender-posture-low")]
    [InlineData(DefenderSecureScoreOrdinalBand.Medium, "defender-posture-medium")]
    [InlineData(DefenderSecureScoreOrdinalBand.High, "defender-posture-high")]
    [InlineData(DefenderSecureScoreOrdinalBand.Unknown, "")]
    public void DescribeBlastRadiusPostureSource_emits_only_the_documented_ordinal_tokens(
        DefenderSecureScoreOrdinalBand band,
        string token)
    {
        DefenderSecureScoreRankAdjustment.DescribeBlastRadiusPostureSource(band).Should().Be(token);
    }

    [Theory]
    [InlineData("resources:0+defender-posture-low", "Low")]
    [InlineData("shared-control-fan-out+defender-posture-medium", "Medium")]
    [InlineData("resources:2+defender-posture-high", "High")]
    public void TryReadOrdinalBandLabelFromBlastRadiusSource_maps_source_tokens(
        string source,
        string expectedLabel)
    {
        DefenderSecureScoreRankAdjustment.TryReadOrdinalBandLabelFromBlastRadiusSource(source)
            .Should()
            .Be(expectedLabel);
    }
}
