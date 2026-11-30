using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class BuyerProofPackOptionValueTests
{
    [Theory]
    [InlineData("--out", "--repo-root", "Missing value for --out.")]
    [InlineData("--repo-root", "--out", "Missing value for --repo-root.")]
    [InlineData("--out", " ", "Missing value for --out.")]
    [InlineData("--repo-root", " ", "Missing value for --repo-root.")]
    public void Parse_rejects_switch_or_blank_as_option_value(string option, string value, string expectedError)
    {
        BuyerProofPackCommandOptions? result = BuyerProofPackCommandArgParser.Parse(
            ["example-run", "--out", "valid.zip", option, value], out string? error);

        Assert.Null(result);
        Assert.Equal(expectedError, error);
    }

    [Fact]
    public void Parse_accepts_explicit_path_with_dash_prefixed_filename()
    {
        BuyerProofPackCommandOptions? result = BuyerProofPackCommandArgParser.Parse(
            ["example-run", "--OUT", "./--example.zip", "--repo-root", "project"], out string? error);

        Assert.Null(error);
        Assert.NotNull(result);
        Assert.Equal("./--example.zip", result.OutZip);
        Assert.Equal("project", result.RepoRootOverride);
    }
}
