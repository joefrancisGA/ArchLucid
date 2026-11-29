using ArchLucid.Application.Analysis;

namespace ArchLucid.Application.Tests.Analysis;

[Trait("Category", "Unit")]
public sealed class ComparisonReplayPayloadShapeTests
{
    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("\"legacy payload\"")]
    [InlineData("{not-json")]
    public void Non_object_or_invalid_payload_uses_unstructured_fallback(string payload)
    {
        List<string> factors = [];

        Assert.Equal(1, ComparisonReplayPayloadComplexity.ScorePayloadComplexity(payload, factors));
        Assert.Contains("not structured", Assert.Single(factors), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Non_numeric_artifact_sizes_do_not_hide_valid_sizes()
    {
        List<string> factors = [];
        const string payload = """{"artifactSizesBytes":[null,"unknown",700000,1400000]}""";

        Assert.Equal(2, ComparisonReplayPayloadComplexity.ScorePayloadComplexity(payload, factors));
        Assert.Contains("Large referenced artifact", Assert.Single(factors), StringComparison.Ordinal);
    }

    [Fact]
    public void Non_numeric_optional_confidence_does_not_make_a_delta_substantive()
    {
        List<string> factors = [];
        const string payload =
            """{"agentResultDiff":{"agentDeltas":[{"leftConfidence":"unknown","rightConfidence":false}]}}""";

        Assert.Equal(0, ComparisonReplayPayloadComplexity.ScorePayloadComplexity(payload, factors));
        Assert.Empty(factors);
    }

    [Fact]
    public void Numeric_confidence_change_remains_substantive()
    {
        List<string> factors = [];
        const string payload =
            """{"agentResultDiff":{"agentDeltas":[{"leftConfidence":0.42,"rightConfidence":0.87}]}}""";

        Assert.Equal(1, ComparisonReplayPayloadComplexity.ScorePayloadComplexity(payload, factors));
        Assert.Contains("Agent result deltas present", Assert.Single(factors), StringComparison.Ordinal);
    }
}
