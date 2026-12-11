using ArchLucid.Application.ArchitectureIntelligence;

namespace ArchLucid.Application.Tests.ArchitectureIntelligence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ImmutableSourceExcerptReaderTests
{
    [Fact]
    public void Trim_returns_null_for_null_content()
    {
        Assert.Null(ImmutableSourceExcerptReader.Trim(null!, 3));
    }

    [Theory]
    [InlineData("  A😀B  ", 2, "A")]
    [InlineData("😀B", 1, "")]
    [InlineData("  A😀B  ", 3, "A😀")]
    [InlineData("  A😀  ", 3, "A😀")]
    [InlineData("  ABC  ", 2, "AB")]
    [InlineData("  ABC  ", 0, "")]
    [InlineData("   ", 3, null)]
    public void Trim_respects_the_code_unit_limit_without_splitting_a_pair(string content, int maxChars, string? expected)
    {
        Assert.Equal(expected, ImmutableSourceExcerptReader.Trim(content, maxChars));
    }
}
