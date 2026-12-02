using System.Text;

using ArchLucid.Cli.SecondRun;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SecondRunNullableListTests
{
    [Fact]
    public void Ignore_null_items_and_keep_the_nonblank_items_in_order()
    {
        const string json = """
            {
              "name": "Example",
              "description": "An architecture review example",
              "components": [null, "  API  ", "   ", " worker "],
              "data_stores": [null, " ledger "],
              "constraints": [null],
              "assumptions": null
            }
            """;

        SecondRunParseOutcome outcome = SecondRunInputParser.ParseFromUtf8(Encoding.UTF8.GetBytes(json), "input.json");

        Assert.True(outcome.IsSuccess, outcome.Message);
        Assert.NotNull(outcome.Request);
        Assert.Equal(new[] { "API", "worker" }, outcome.Request.RequiredCapabilities);
        Assert.Equal(new[] { "Datastore: ledger" }, outcome.Request.InlineRequirements);
        Assert.Empty(outcome.Request.Constraints);
        Assert.Empty(outcome.Request.Assumptions);
    }
}
