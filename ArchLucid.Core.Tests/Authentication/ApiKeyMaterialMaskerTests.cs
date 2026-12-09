using ArchLucid.Core.Authentication;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Authentication;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ApiKeyMaterialMaskerTests
{
    [Fact]
    public void MaskCommaSeparatedSegments_returns_empty_when_unset()
    {
        ApiKeyMaterialMasker.MaskCommaSeparatedSegments(null).Should().BeEmpty();
        ApiKeyMaterialMasker.MaskCommaSeparatedSegments(" , ").Should().BeEmpty();
    }

    [Fact]
    public void MaskCommaSeparatedSegments_masks_each_segment()
    {
        IReadOnlyList<string> masked =
            ApiKeyMaterialMasker.MaskCommaSeparatedSegments("abcdefghijklmnop, short");

        masked.Should().Equal("****mnop", "****");
    }

    [Fact]
    public void MaskSegment_reveals_only_last_four_characters_when_segment_is_long_enough()
    {
        ApiKeyMaterialMasker.MaskSegment("abcdefghijklmnop").Should().Be("****mnop");
    }

    [Fact]
    public void MaskSegment_returns_asterisks_only_when_segment_is_too_short_to_reveal_suffix()
    {
        ApiKeyMaterialMasker.MaskSegment("short").Should().Be("****");
    }
}
