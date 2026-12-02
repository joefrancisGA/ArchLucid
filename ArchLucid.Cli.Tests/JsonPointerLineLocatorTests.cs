using ArchLucid.Cli;

using FluentAssertions;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class JsonPointerLineLocatorTests
{
    [Theory]
    [InlineData("", 1)]
    [InlineData("#", 1)]
    [InlineData("(root)", 1)]
    [InlineData("#/metadata/manifestVersion", 2)]
    [InlineData("/services/0/name", 4)]
    [InlineData("#/services/1", 5)]
    [InlineData("#/a~1b~0c", 7)]
    public void TryGetNewtonsoftSourceLine_resolves_root_children_array_indices_and_escapes(string pointer, int expectedLine)
    {
        const string json = """
            {
              "metadata": {"manifestVersion":"1"},
              "services": [
                {"name":"compute"},
                {"name":"storage"}
              ],
              "a/b~c": "literal"
            }
            """;
        JToken root = JToken.Parse(json, new JsonLoadSettings { LineInfoHandling = LineInfoHandling.Load });

        JsonPointerLineLocator.TryGetNewtonsoftSourceLine(root, pointer, out int line, out int column)
            .Should().BeTrue();
        line.Should().Be(expectedLine);
        column.Should().BeGreaterThan(0);
    }

    [Fact]
    public void TryGetNewtonsoftSourceLine_resolves_line_and_column_for_token()
    {
        JsonLoadSettings settings = new() { LineInfoHandling = LineInfoHandling.Load };
        JToken root = JToken.Parse("""{"metadata": {"manifestVersion": "1"}}""", settings);

        bool found = JsonPointerLineLocator.TryGetNewtonsoftSourceLine(
            root,
            "#/metadata/manifestVersion",
            out int lineNumber,
            out int column);

        found.Should().BeTrue();
        lineNumber.Should().BeGreaterThan(0);
        column.Should().BeGreaterThan(0);
    }

    [Fact]
    public void TryGetNewtonsoftSourceLine_returns_false_for_missing_path()
    {
        JToken root = JToken.Parse("""{"metadata": {}}""");

        bool found = JsonPointerLineLocator.TryGetNewtonsoftSourceLine(
            root,
            "#/missing/path",
            out int lineNumber,
            out int column);

        found.Should().BeFalse();
        lineNumber.Should().Be(0);
        column.Should().Be(0);
    }
}
