using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ShipGateRoiEvidenceShapeTests
{
    [Theory]
    [InlineData("[]")]
    [InlineData("null")]
    public void Non_object_json_fails_as_evidence(string json)
    {
        ShipGateRoiCoherenceProbeResult result = Assert.Single(ShipGateRoiCoherenceProbe.EvaluateJson(json));
        Assert.Equal("json-shape", result.SignalId);
        Assert.False(result.Success);
    }

    [Theory]
    [InlineData("""{"totalEstimatedUsdSavings":"bad","basisBreakdown":{"openEstimatedUsd":1,"needsEvidenceUsd":0}}""")]
    [InlineData("""{"totalEstimatedUsdSavings":1,"basisBreakdown":{"openEstimatedUsd":79228162514264337593543950335,"needsEvidenceUsd":1}}""")]
    public void Unusable_values_fail_headline_math_without_aborting_the_gate(string json)
    {
        IReadOnlyList<ShipGateRoiCoherenceProbeResult> results = ShipGateRoiCoherenceProbe.EvaluateJson(json);
        ShipGateRoiCoherenceProbeResult math = Assert.Single(results, result => result.SignalId == "headline-math-coherent");
        Assert.False(math.Success);
        Assert.Contains(results, result => result.SignalId == "systems-array-present");
    }
}
