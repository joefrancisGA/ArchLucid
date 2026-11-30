using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ComplianceReportOptionValueTests
{
    [Theory]
    [InlineData("--out", "--with-live-audit", "Missing value for --out.")]
    [InlineData("--repo", "--with-live-audit", "Missing value for --repo.")]
    [InlineData("--out", " ", "Missing value for --out.")]
    [InlineData("--repo", " ", "Missing value for --repo.")]
    public void Parse_rejects_blank_or_a_switch_where_a_path_is_required(string flag, string next, string expectedError)
    {
        Assert.Null(ComplianceReportOptions.Parse([flag, next], out string? error));
        Assert.Equal(expectedError, error);
    }
}
