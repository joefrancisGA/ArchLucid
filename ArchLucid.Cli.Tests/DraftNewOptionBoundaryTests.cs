using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class DraftNewOptionBoundaryTests
{
    [Theory]
    [InlineData("--text", "--no-auto-execute")]
    [InlineData("--system-name", "--no-auto-execute")]
    [InlineData("--business-outcome", "--skip-must-questions")]
    [InlineData("--api-base-url", "--text")]
    [InlineData("--text", " ")]
    [InlineData("--business-outcome", "--unknown")]
    public void Parse_does_not_consume_a_switch_or_blank_as_an_option_value(string option, string next)
    {
        DraftNewCommandOptions? result = DraftNewCommandOptions.Parse([option, next], out string? error);

        Assert.Null(result);
        Assert.Equal($"Missing value for {option}.", error);
    }

    [Fact]
    public void Parse_preserves_descriptive_text_starting_with_dashes_and_the_explicit_opt_out()
    {
        const string intent = "-- Review the sample architecture for maintainability.";
        DraftNewCommandOptions? result = DraftNewCommandOptions.Parse(["--text", intent, "--no-auto-execute"], out string? error);

        Assert.Null(error);
        Assert.NotNull(result);
        Assert.Equal(intent, result.IntentText);
        Assert.True(result.NoAutoExecute);
    }
}
