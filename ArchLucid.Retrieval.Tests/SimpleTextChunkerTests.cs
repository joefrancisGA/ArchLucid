using ArchLucid.Retrieval.Chunking;

using FluentAssertions;

namespace ArchLucid.Retrieval.Tests;

[Trait("Category", "Unit")]
public sealed class SimpleTextChunkerTests
{
    [Fact]
    public void Chunk_returns_empty_for_blank_input()
    {
        SimpleTextChunker sut = new();

        IReadOnlyList<string> chunks = sut.Chunk("   ");

        chunks.Should().BeEmpty();
    }

    [Fact]
    public void Chunk_splits_long_text_with_overlap_stride()
    {
        SimpleTextChunker sut = new();
        const string text = "abcdefghijklmno";

        IReadOnlyList<string> chunks = sut.Chunk(text, maxChars: 6, overlap: 2);

        chunks.Should().Equal("abcdef", "efghij", "ijklmn", "mno");
    }
}
