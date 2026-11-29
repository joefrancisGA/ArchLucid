using System.Text;

using ArchLucid.Application.Agents;
using ArchLucid.Contracts.Agents;

namespace ArchLucid.Application.Tests.Agents;

[Trait("Category", "Unit")]
public sealed class AgentToolInvocationPreviewTests
{
    [Theory]
    [InlineData(158, true, false)]
    [InlineData(159, false, false)]
    [InlineData(160, false, false)]
    [InlineData(158, true, true)]
    [InlineData(159, false, true)]
    [InlineData(160, false, true)]
    public void Projection_and_trace_fallback_truncate_at_a_complete_unicode_character(
        int prefixLength,
        bool expectSupplementaryCharacter,
        bool useTraceFallback)
    {
        Guid runId = Guid.NewGuid();
        string prefix = new('a', prefixLength);
        const string SupplementaryCharacter = "\U0001F680";
        string raw = prefix + SupplementaryCharacter + "tail";
        string expected = prefix + (expectSupplementaryCharacter ? SupplementaryCharacter : string.Empty) + "…";
        AgentExecutionTrace trace = new()
        {
            RunId = runId.ToString("N"),
            UserPrompt = raw,
            ParsedResultJson = raw,
            ParseSucceeded = true,
        };

        string preview;
        if (useTraceFallback)
        {
            RunToolInvocationForensicRow fallback =
                Assert.Single(RunToolInvocationForensicsBuilder.Build(trace.RunId, [trace]).Rows);
            preview = fallback.ArgsPreview;
        }
        else
        {
            AgentToolInvocationRecord structured =
                AgentToolInvocationRecordProjector.Project(Guid.NewGuid(), runId, trace, 0, null);
            preview = structured.ArgsPreview;
            Assert.Equal(expected, structured.ResponseSummary);
        }

        Assert.Equal(expected, preview);
        UTF8Encoding strictUtf8 = new(false, true);
        Assert.Equal(expected, strictUtf8.GetString(strictUtf8.GetBytes(preview)));
    }

    [Theory]
    [InlineData("  a\r\nb  ", "a b")]
    [InlineData("", "User prompt was not stored.")]
    public void Projection_and_fallback_preserve_existing_preview_formatting(string raw, string expected)
    {
        Guid runId = Guid.NewGuid();
        AgentExecutionTrace trace = new() { RunId = runId.ToString("N"), UserPrompt = raw };

        AgentToolInvocationRecord structured =
            AgentToolInvocationRecordProjector.Project(Guid.NewGuid(), runId, trace, 0, null);
        RunToolInvocationForensicRow fallback =
            Assert.Single(RunToolInvocationForensicsBuilder.Build(trace.RunId, [trace]).Rows);

        Assert.Equal(expected, structured.ArgsPreview);
        Assert.Equal(expected, fallback.ArgsPreview);
        Assert.Null(structured.ResponseSummary);
    }
}
