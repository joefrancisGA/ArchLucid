using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class RealLlmMalformedEvidenceTests
{
    [Theory]
    [InlineData("[")]
    [InlineData("[]")]
    [InlineData("{\"simulatorOnlyRelease\":\"true\"}")]
    [InlineData("{\"inputTokens\":2147483648}")]
    [InlineData("{\"rawPromptIncludedInExport\":null}")]
    public void Summarize_returns_incomplete_instead_of_throwing_on_an_invalid_payload(string payload)
    {
        (int code, string markdown) = RealLlmEvidenceSummarizeCommand.Summarize(payload);

        Assert.Equal(CliExitCode.OperationFailed, code);
        Assert.Contains("INCOMPLETE", markdown, StringComparison.Ordinal);
        Assert.Contains("invalid evidence JSON", markdown, StringComparison.OrdinalIgnoreCase);
    }
}
