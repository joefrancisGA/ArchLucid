using ArchLucid.Core.Text;

using Xunit;

namespace ArchLucid.Core.Tests.Text;

[Trait("Category", "Unit")]
public sealed class UnicodeTextBoundaryTests
{
    [Theory]
    [InlineData("🧪")]
    [InlineData("𠀀")]
    [InlineData("e\u0301")]
    [InlineData("👩‍💻")]
    [InlineData("🇺🇸")]
    [InlineData("\r\n")]
    public void Display_prefix_and_suffix_boundaries_keep_the_entire_text_element(string element)
    {
        string text = "a" + element + "z";

        for (int inside = 2; inside <= element.Length; inside++)
        {
            Assert.Equal("a", UnicodeTextBoundary.DisplayPrefix(text, inside));
            Assert.Equal(1 + element.Length, UnicodeTextBoundary.DisplayStartAtOrAfter(text, inside));
        }

        Assert.Equal("a" + element, UnicodeTextBoundary.DisplayPrefix(text, element.Length + 1));
        Assert.Equal(text, UnicodeTextBoundary.DisplayPrefix(text, text.Length));
    }

    [Fact]
    public void Scalar_prefix_respects_the_original_wire_budget()
    {
        Assert.Equal("a", UnicodeTextBoundary.ScalarPrefix("a🧪z", 2));
        Assert.Equal("a🧪", UnicodeTextBoundary.ScalarPrefix("a🧪z", 3));
        Assert.Equal("ae", UnicodeTextBoundary.ScalarPrefix("ae\u0301z", 2));
        Assert.Equal("ab", UnicodeTextBoundary.ScalarPrefix("abc", 2));
        Assert.Empty(UnicodeTextBoundary.ScalarPrefix("🧪a", 1));
    }

    [Fact]
    public void Display_starting_at_an_existing_boundary_keeps_the_next_text_element()
    {
        const string text = "a👩‍💻z";

        int start = UnicodeTextBoundary.DisplayStartAtOrAfter(text, 1);

        Assert.Equal(1, start);
        Assert.Equal("👩‍💻z", text[start..]);
    }
}
