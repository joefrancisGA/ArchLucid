using System.Text;
using System.Text.Json;
using System.Text.Json.Schema;

using ArchLucid.Application.Exports;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Exports;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class TransparencyTrailMarkdownFormatterHonestyTests
{
    [Fact]
    public void AppendMarkdownSection_labels_blank_inferred_confidence_and_skipped_questions()
    {
        StringBuilder sb = new();
        TransparencyTrail trail = new()
        {
            Asserted = [new AssertedTrailEntry { Key = "outcome", Value = "Ship" }],
            Inferred =
            [
                new InferredTrailEntry
                {
                    Key = string.Empty,
                    Value = string.Empty,
                    Confidence = 0,
                },
            ],
            Skipped = [],
        };

        TransparencyTrailMarkdownFormatter.AppendMarkdownSection(sb, trail);
        string markdown = sb.ToString();

        markdown.Should().Contain(InferredTrailEntry.ConfidenceNotStoredLabel);
        markdown.Should().Contain(InferredTrailEntry.ValueStoredEmptyLabel);
        markdown.Should().Contain(TransparencyTrailMarkdownFormatter.SkippedQuestionsNotRecordedCopy);
        markdown.Should().Contain("Skipped MUST questions were stored empty.");
    }

    [Fact]
    public void AppendMarkdownSection_discloses_unrecorded_skipped_entries_and_keeps_recorded_questions()
    {
        TransparencyTrail trail = new()
        {
            Skipped = [null!, new SkippedQuestionTrailEntry { QuestionKey = "q-one", Tier = ElicitationQuestionTier.Must }],
        };
        StringBuilder markdown = new();

        TransparencyTrailMarkdownFormatter.AppendMarkdownSection(markdown, trail);

        markdown.ToString().Should().Contain("Some skipped-question entries were not recorded.")
            .And.Contain("Skipped MUST questions (1)")
            .And.Contain("q-one")
            .And.Contain("No recorded skipped questions were classified as SHOULD.");
    }

    [Theory]
    [InlineData("""{"inferred":[{}]}""", InferredTrailEntry.KeyNotStoredLabel, InferredTrailEntry.ValueNotStoredLabel)]
    [InlineData("""{"inferred":[{"key":null,"value":null}]}""", InferredTrailEntry.KeyNotStoredLabel, InferredTrailEntry.ValueNotStoredLabel)]
    [InlineData("""{"inferred":[{"key":"","value":"  "}]}""", InferredTrailEntry.KeyStoredEmptyLabel, InferredTrailEntry.ValueStoredEmptyLabel)]
    [InlineData("""{"inferred":[{"key":"availability","value":"99.95%"}]}""", "`availability`", "`99.95%`")]
    public void AppendMarkdownSection_distinguishes_unstored_inference_text_from_empty_text(
        string json,
        string expectedKey,
        string expectedValue)
    {
        TransparencyTrail trail = JsonSerializer.Deserialize<TransparencyTrail>(json)!;
        StringBuilder markdown = new();

        TransparencyTrailMarkdownFormatter.AppendMarkdownSection(markdown, trail);

        markdown.ToString().Should().Contain($"- {expectedKey}: {expectedValue} (");
    }

    [Fact]
    public void Inferred_trail_round_trip_preserves_optional_string_wire_fields()
    {
        InferredTrailEntry missing = JsonSerializer.Deserialize<InferredTrailEntry>("{}")!;
        InferredTrailEntry blank = JsonSerializer.Deserialize<InferredTrailEntry>(
            """{"key":"","value":""}""")!;
        using JsonDocument missingJson = JsonDocument.Parse(JsonSerializer.Serialize(missing));
        using JsonDocument blankJson = JsonDocument.Parse(JsonSerializer.Serialize(blank));

        missingJson.RootElement.TryGetProperty("key", out _).Should().BeFalse();
        missingJson.RootElement.TryGetProperty("value", out _).Should().BeFalse();
        blankJson.RootElement.GetProperty("key").GetString().Should().BeEmpty();
        blankJson.RootElement.GetProperty("value").GetString().Should().BeEmpty();

        var schema = JsonSerializerOptions.Default.GetJsonSchemaAsNode(typeof(InferredTrailEntry));
        schema["properties"]!["key"]!["type"]!.GetValue<string>().Should().Be("string");
        schema["properties"]!["value"]!["type"]!.GetValue<string>().Should().Be("string");
        schema["required"].Should().BeNull();
    }

    [Fact]
    public void AppendMarkdownSection_includes_asserted_trail_metadata_suffixes()
    {
        StringBuilder sb = new();
        TransparencyTrail trail = new()
        {
            Asserted =
            [
                new AssertedTrailEntry
                {
                    Key = "businessOutcome",
                    Value = "Ship",
                    ResponderLabel = "Room",
                    QuestionId = "q-1",
                    RecordedUtc = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
                },
            ],
            Inferred = [],
            Skipped = [],
        };

        TransparencyTrailMarkdownFormatter.AppendMarkdownSection(sb, trail);
        string markdown = sb.ToString();

        markdown.Should().Contain(" — `Room`");
        markdown.Should().Contain(" — Question id: `q-1`");
        markdown.Should().Contain(" — Answer recorded time:");
    }

    [Fact]
    public void FormatAssertedTrailResponderSuffix_labels_stored_empty_responder()
    {
        TransparencyTrailMarkdownFormatter.FormatAssertedTrailResponderSuffix("   ")
            .Should()
            .Be(" — Responder was stored empty.");
    }

    [Fact]
    public void FormatAssertedTrailExportLine_appends_question_wording_honesty_for_answer_entries()
    {
        AssertedTrailEntry entry = new()
        {
            Key = "answer.businessOutcome",
            Value = "Ship",
            QuestionId = "q-1",
        };

        TransparencyTrailMarkdownFormatter.FormatAssertedTrailExportLine(entry)
            .Should()
            .Contain(TransparencyTrailMarkdownFormatter.QuestionWordingNotStoredOnAnswerSuffix);
    }

    [Fact]
    public void FormatAssertedTrailQuestionIdSuffix_labels_stored_empty_question_id()
    {
        TransparencyTrailMarkdownFormatter.FormatAssertedTrailQuestionIdSuffix("   ")
            .Should()
            .Be(" — Question id was stored empty.");
    }
}
