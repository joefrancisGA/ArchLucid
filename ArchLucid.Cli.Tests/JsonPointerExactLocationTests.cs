using ArchLucid.Cli;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class JsonPointerExactLocationTests
{
    private const string Manifest = """
        {
          "sections": {
            "0": "numeric property",
            "a.b": "literal dot",
            "a": { "b": "nested property" },
            "name[1]": "literal brackets",
            "": "empty property",
            "name ": "name ending in a space"
          }
        }
        """;

    [Theory]
    [InlineData("/sections/0", 3)]
    [InlineData("/sections/a.b", 4)]
    [InlineData("/sections/name[1]", 6)]
    [InlineData("/sections/", 7)]
    [InlineData("/sections/name ", 8)]
    public void A_pointer_segment_selects_a_literal_property_name(string pointer, int expectedLine)
    {
        JToken root = JToken.Parse(Manifest, new JsonLoadSettings { LineInfoHandling = LineInfoHandling.Load });

        Assert.True(JsonPointerLineLocator.TryGetNewtonsoftSourceLine(root, pointer, out int line, out int column));
        Assert.Equal(expectedLine, line);
        Assert.True(column > 0);
    }

    [Fact]
    public void Unresolvable_array_index_does_not_throw_or_invent_a_location()
    {
        JToken root = JToken.Parse("""{"services":["one"]}""");

        Assert.False(JsonPointerLineLocator.TryGetNewtonsoftSourceLine(
            root, "/services/2147483648", out int line, out int column));
        Assert.Equal(0, line);
        Assert.Equal(0, column);
    }
}
