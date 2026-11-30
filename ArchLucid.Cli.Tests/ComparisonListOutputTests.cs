using System.Text.Json;

using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ComparisonListOutputTests
{
    [Theory]
    [InlineData(false, null)]
    [InlineData(true, "next-page")]
    public void WriteListResult_json_is_one_complete_document(bool hasRecords, string? cursor)
    {
        ArchLucidApiClient.ComparisonHistoryResult result = new()
        {
            Records = hasRecords ? [new() { ComparisonRecordId = "comparison-1" }] : [],
            NextCursor = cursor,
        };
        using StringWriter output = new();

        int exit = ComparisonsCommand.WriteListResult(result, asJson: true, asTable: false, output);

        Assert.Equal(CliExitCode.Success, exit);
        using JsonDocument json = JsonDocument.Parse(output.ToString());
        Assert.Equal(hasRecords ? 1 : 0, json.RootElement.GetProperty("Records").GetArrayLength());
        Assert.Equal(cursor, json.RootElement.GetProperty("NextCursor").GetString());
    }

    [Fact]
    public void WriteListResult_preserves_human_empty_message()
    {
        using StringWriter output = new();

        int exit = ComparisonsCommand.WriteListResult(new(), asJson: false, asTable: false, output);

        Assert.Equal(CliExitCode.Success, exit);
        Assert.Equal("No comparison records matched the filters." + Environment.NewLine, output.ToString());
    }
}
