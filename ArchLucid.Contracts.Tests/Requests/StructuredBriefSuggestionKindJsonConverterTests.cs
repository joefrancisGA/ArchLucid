using System.Text.Json;

using ArchLucid.Contracts.Requests;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Requests;

[Trait("Category", "Unit")]
public sealed class StructuredBriefSuggestionKindJsonConverterTests
{
    [Theory]
    [InlineData("\"Constraint\"", StructuredBriefSuggestionKind.Constraint)]
    [InlineData("0", StructuredBriefSuggestionKind.Constraint)]
    [InlineData("0.0", StructuredBriefSuggestionKind.Constraint)]
    [InlineData("\"RequiredCapability\"", StructuredBriefSuggestionKind.RequiredCapability)]
    [InlineData("2", StructuredBriefSuggestionKind.RequiredCapability)]
    public void Read_maps_defined_values(string json, StructuredBriefSuggestionKind expected)
    {
        StructuredBriefSuggestionKind value = JsonSerializer.Deserialize<StructuredBriefSuggestionKind>(json, JsonSerializerOptions.Default);

        value.Should().Be(expected);
    }

    [Fact]
    public void Explain_input_rejects_an_omitted_suggestion_kind()
    {
        const string json = """
            {"sourceText":"A reporting service stores daily summaries.","suggestionText":"Retain daily summaries."}
            """;

        Action deserialize = () => JsonSerializer.Deserialize<ExplainStructuredBriefSuggestionInput>(json, JsonSerializerOptions.Web);

        deserialize.Should().Throw<JsonException>().WithMessage("*suggestionKind*");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("\"Constraint\"")]
    public void Explain_input_accepts_an_explicit_constraint_kind(string kindJson)
    {
        string json = $$"""
            {"sourceText":"A reporting service stores daily summaries.","suggestionText":"Retain daily summaries.","suggestionKind":{{kindJson}}}
            """;

        ExplainStructuredBriefSuggestionInput? result =
            JsonSerializer.Deserialize<ExplainStructuredBriefSuggestionInput>(json, JsonSerializerOptions.Web);

        result.Should().NotBeNull();
        result!.SuggestionKind.Should().Be(StructuredBriefSuggestionKind.Constraint);
    }

    [Fact]
    public void Read_string_numeric_out_of_range_throws()
    {
        Action act = () => JsonSerializer.Deserialize<StructuredBriefSuggestionKind>("\"99\"", JsonSerializerOptions.Default);

        act.Should().Throw<JsonException>()
            .WithMessage("*Unknown structured brief suggestion kind value*");
    }

    [Fact]
    public void Read_integer_out_of_range_throws()
    {
        Action act = () => JsonSerializer.Deserialize<StructuredBriefSuggestionKind>("99", JsonSerializerOptions.Default);

        act.Should().Throw<JsonException>()
            .WithMessage("*Unknown structured brief suggestion kind value*");
    }
}
