using System.Text.Json;

using ArchLucid.Core.Explanation;

namespace ArchLucid.Core.Tests.Explanation;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class RunExplanationAggregateExactIntegerTests
{
    [Theory]
    [InlineData("1.00000000000000001", false)]
    [InlineData("1.00000000000000001", true)]
    [InlineData("1e-400", false)]
    [InlineData("1e-400", true)]
    [InlineData("2147483646.9999999999999999", false)]
    public void Whole_number_callouts_do_not_round_or_underflow_fractions(string raw, bool quoted)
    {
        string token = quoted ? JsonSerializer.Serialize(raw) : raw;
        using JsonDocument document = JsonDocument.Parse(
            $$"""
              {
                "complianceGapCount": {{token}},
                "decisionCount": {{token}},
                "unresolvedIssueCount": {{token}}
              }
              """);

        Assert.Null(RunExplanationComplianceCalloutBuilder.TryParseComplianceGapCount(document.RootElement));
        Assert.Null(RunExplanationCostCalloutBuilder.TryParseDecisionCount(document.RootElement));
        Assert.Null(RunExplanationRiskCalloutBuilder.TryParseUnresolvedIssueCount(document.RootElement));
    }

    [Theory]
    [InlineData("1.000", 1)]
    [InlineData("\"100e-2\"", 1)]
    [InlineData("0.0001e4", 1)]
    [InlineData("0e-400", 0)]
    [InlineData("2147483647.000", int.MaxValue)]
    [InlineData("true", 1)]
    [InlineData("false", 0)]
    public void Whole_number_callouts_keep_integral_and_existing_compatible_encodings(string token, int expected)
    {
        using JsonDocument document = JsonDocument.Parse($$"""{"complianceGapCount": {{token}}}""");

        Assert.Equal(expected,
            RunExplanationComplianceCalloutBuilder.TryParseComplianceGapCount(document.RootElement));
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("\"-1\"")]
    [InlineData("2147483648")]
    [InlineData("\"2147483648\"")]
    public void Whole_number_counts_keep_nonnegative_int32_bounds(string raw)
    {
        using JsonDocument document = JsonDocument.Parse(raw);

        Assert.False(RunExplanationAggregateJsonReader.TryReadWholeNumber(document.RootElement, out _));
    }

    [Fact]
    public void Text_reader_preserves_fractional_strings_without_treating_fractional_numbers_as_whole()
    {
        const string fraction = "1.00000000000000001";
        using JsonDocument rawNumber = JsonDocument.Parse(fraction);
        using JsonDocument rawText = JsonDocument.Parse(JsonSerializer.Serialize(fraction));
        using JsonDocument largeInteger = JsonDocument.Parse("2147483648");

        Assert.False(RunExplanationAggregateJsonReader.TryReadNonEmptyTextToken(rawNumber.RootElement, out _));
        Assert.True(RunExplanationAggregateJsonReader.TryReadNonEmptyTextToken(rawText.RootElement, out string? text));
        Assert.Equal(fraction, text);
        Assert.True(RunExplanationAggregateJsonReader.TryReadNonEmptyTextToken(largeInteger.RootElement, out string? largeText));
        Assert.Equal("2147483648", largeText);
    }

    [Theory]
    [InlineData("0.99999999999999999")]
    [InlineData("\"0.99999999999999999\"")]
    public void Whole_number_boolean_alias_does_not_round_fractional_values(string raw)
    {
        using JsonDocument document = JsonDocument.Parse(raw);

        Assert.False(RunExplanationAggregateJsonReader.TryReadAggregateBooleanToken(document.RootElement, out _));
    }
}
