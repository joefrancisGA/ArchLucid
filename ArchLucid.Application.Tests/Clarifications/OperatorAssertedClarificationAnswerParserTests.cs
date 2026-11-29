using ArchLucid.Application.Clarifications;

namespace ArchLucid.Application.Tests.Clarifications;

[Trait("Category", "Unit")]
public sealed class OperatorAssertedClarificationAnswerParserTests
{
    private const string QuestionId = "0123456789abcdef";

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void Formatted_answer_round_trips_with_internal_line_breaks(string lineBreak)
    {
        string answer = "The service uses a private endpoint." + lineBreak + "The gateway remains public.";
        string assumption = OperatorAssertedClarificationAnswerFormatter.Format(QuestionId.ToUpperInvariant(), answer);

        Assert.True(OperatorAssertedClarificationAnswerParser.TryParse(assumption, out ParsedClarificationAnswer parsed));
        Assert.Equal(QuestionId, parsed.QuestionId);
        Assert.Equal(answer, parsed.Answer);
        Assert.Equal(new[] { QuestionId }, OperatorAssertedClarificationAnswerParser.ExtractQuestionIds([assumption, assumption]));
    }

    [Fact]
    public void Parses_existing_single_line_answers()
    {
        string assumption = OperatorAssertedClarificationAnswerFormatter.Format(QuestionId, "Single line.");

        Assert.True(OperatorAssertedClarificationAnswerParser.TryParse(assumption, out ParsedClarificationAnswer parsed));
        Assert.Equal(new ParsedClarificationAnswer(QuestionId, "Single line."), parsed);
    }

    [Theory]
    [InlineData("A plain note [q=0123456789abcdef]")]
    [InlineData("[finding-clarification] answer [q=not-a-valid-id]")]
    [InlineData("[finding-clarification]   [q=0123456789abcdef]")]
    [InlineData("[finding-clarification] answer [q=0123456789abcdef]\ntrailing text")]
    public void Rejects_invalid_assertions(string assumption)
    {
        Assert.False(OperatorAssertedClarificationAnswerParser.TryParse(assumption, out _));
    }
}
