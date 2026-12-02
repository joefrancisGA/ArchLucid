using ArchLucid.Cli.Stack;
using ArchLucid.Cli.Stack.Doctor;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class StackFlagBoundaryTests
{
    [Theory]
    [InlineData("--json")]
    [InlineData("--help")]
    [InlineData("-h")]
    [InlineData("/?")]
    public void Doctor_does_not_consume_a_flag_as_a_missing_value(string followingFlag)
    {
        Assert.False(StackDoctorOptions.TryParse(["--api-base-url", followingFlag], out var options, out string? error));
        Assert.Null(options);
        Assert.Equal("Missing value after --api-base-url.", error);
    }

    [Theory]
    [InlineData("--force", "Missing value after --out.")]
    [InlineData("   ", "Empty value after --out.")]
    public void Init_rejects_missing_or_blank_output_path(string token, string expected)
    {
        Assert.False(StackInitOptions.TryParse(["--out", token], out var options, out string? error));
        Assert.Null(options);
        Assert.Equal(expected, error);
    }

    [Theory]
    [InlineData("--answers", "Missing value after --out.")]
    [InlineData("", "Empty value after --out.")]
    public void Diff_rejects_missing_or_blank_output_path(string token, string expected)
    {
        Assert.False(StackDiffOptions.TryParse(["--out", token], out var options, out string? error));
        Assert.Null(options);
        Assert.Equal(expected, error);
    }

    [Fact]
    public void An_absolute_path_with_spaces_is_an_option_value()
    {
        const string fixturePath = "/tmp/an answers file.yaml";
        Assert.True(StackDiffOptions.TryParse(["--answers", fixturePath], out var options, out string? error));
        Assert.Null(error);
        Assert.NotNull(options);
        Assert.Equal(fixturePath, options.AnswersPath);
    }
}
