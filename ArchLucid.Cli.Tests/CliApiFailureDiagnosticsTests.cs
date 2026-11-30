namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class CliApiFailureDiagnosticsTests
{
    [Theory]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("\"Service unavailable\"")]
    [InlineData("Service unavailable")]
    public void Write_keeps_correlation_id_when_body_has_no_problem_members(string body)
    {
        using StringWriter writer = new();

        CliApiFailureDiagnostics.Write(writer, " test-correlation ", body);

        Assert.Equal($"Correlation id: test-correlation{Environment.NewLine}", writer.ToString());
    }

    [Theory]
    [InlineData("""{"supportHint":"Retry later","errorCode":"NotReady"}""")]
    [InlineData("""{"extensions":{"supportHint":"Retry later","errorCode":"NotReady"}}""")]
    public void Write_preserves_problem_details_fields(string body)
    {
        using StringWriter writer = new();

        CliApiFailureDiagnostics.Write(writer, null, body);

        Assert.Contains("Support hint: Retry later", writer.ToString(), StringComparison.Ordinal);
        Assert.Contains("Error code: NotReady", writer.ToString(), StringComparison.Ordinal);
    }
}
