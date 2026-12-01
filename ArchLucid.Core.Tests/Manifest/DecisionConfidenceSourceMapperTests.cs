using ArchLucid.Core.Manifest;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Manifest;

[Trait("Category", "Unit")]
public sealed class DecisionConfidenceSourceMapperTests
{
    [Fact]
    public void ToBuyerLabel_null_or_whitespace_string_returns_not_stored_label()
    {
        DecisionConfidenceSourceMapper.ToBuyerLabel(null).Should().Be(BuyerDecisionConfidenceSource.NotStored);
        DecisionConfidenceSourceMapper.ToBuyerLabel("   ").Should().Be(BuyerDecisionConfidenceSource.NotStored);
    }

    [Theory]
    [InlineData(DecisionConfidenceSource.FindingEvaluation, BuyerDecisionConfidenceSource.EvidenceBacked)]
    [InlineData(DecisionConfidenceSource.RuleEngine, BuyerDecisionConfidenceSource.EvidenceBacked)]
    [InlineData(DecisionConfidenceSource.LlmAgent, BuyerDecisionConfidenceSource.ModelAssisted)]
    [InlineData(DecisionConfidenceSource.Unknown, BuyerDecisionConfidenceSource.Unknown)]
    [InlineData(DecisionConfidenceSource.NotComputed, BuyerDecisionConfidenceSource.NotComputed)]
    public void ToBuyerLabel_maps_internal_sources(DecisionConfidenceSource source, string expected)
    {
        DecisionConfidenceSourceMapper.ToBuyerLabel(source).Should().Be(expected);
    }

    [Fact]
    public void ToBuyerLabel_parses_persisted_enum_name()
    {
        DecisionConfidenceSourceMapper.ToBuyerLabel("LlmAgent").Should().Be(BuyerDecisionConfidenceSource.ModelAssisted);
    }

    [Fact]
    public void ToBuyerLabel_unrecognized_string_returns_unrecognized_label()
    {
        DecisionConfidenceSourceMapper.ToBuyerLabel("NotARealSource").Should().Be(BuyerDecisionConfidenceSource.Unrecognized);
    }

    [Theory]
    [InlineData("Unknown", "Unknown")]
    [InlineData("0.0", "Unknown")]
    [InlineData("5.0", "Model-assisted")]
    [InlineData("99.0", "Persisted confidence source was not recognized.")]
    public void ToBuyerLabel_distinguishes_persisted_unknown_from_model_assisted_and_undefined_sources(
        string persisted,
        string expected)
    {
        DecisionConfidenceSourceMapper.ToBuyerLabel(persisted).Should().Be(expected);
    }
}
