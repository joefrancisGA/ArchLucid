using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class TrialSmokeMissingOptionValueTests
{
    [Theory]
    [InlineData("--display-name")]
    [InlineData("--api-base-url")]
    [InlineData("--baseline-source")]
    public void Following_staging_flag_is_not_consumed_as_a_value(string flag)
    {
        TrialSmokeCommandOptions? options = TrialSmokeCommandOptions.Parse(
            ["--org", "Example", "--email", "operator@example.test", "--baseline-hours", "2", flag, "--staging"],
            out string? error);

        Assert.Null(options);
        Assert.Equal($"Missing value for {flag}.", error);
    }

    [Fact]
    public void Explicit_text_and_the_staging_flag_both_survive_parsing()
    {
        TrialSmokeCommandOptions? options = TrialSmokeCommandOptions.Parse(
            ["--org", "Example", "--email", "operator@example.test", "--display-name", "Smoke -- staging", "--staging"],
            out string? error);

        Assert.Null(error);
        Assert.NotNull(options);
        Assert.True(options.TargetStaging);
        Assert.Equal(TrialSmokeCommandOptions.StagingApiBaseUrl, options.ApiBaseUrl);
        Assert.Equal("Smoke -- staging", options.AdminDisplayName);
    }
}
