using System.Text;

using ArchLucid.Retrieval.Chunking;

namespace ArchLucid.Retrieval.Tests;

[Trait("Category", "Unit")]
public sealed class UnicodeChunkerBoundaryTests
{
    [Theory]
    [InlineData("🧪")]
    [InlineData("𠀀")]
    [InlineData("e\u0301")]
    [InlineData("👩‍💻")]
    [InlineData("🇺🇸")]
    public void Simple_windows_keep_complete_text_elements_at_a_cap(string element)
    {
        string input = "xxxxxxx" + element + "tail";

        IReadOnlyList<string> chunks = new SimpleTextChunker().Chunk(input, maxChars: 8, overlap: 0);

        Assert.Equal("xxxxxxx", chunks[0]);
        Assert.StartsWith(element, chunks[1], StringComparison.Ordinal);
        Assert.Equal(input, string.Concat(chunks));
        AssertWellFormedAndBounded(chunks, 8);
    }

    [Fact]
    public void Simple_overlap_cannot_start_at_the_low_surrogate_of_an_intact_pair()
    {
        const string input = "xxxxxxx🧪zzzzzzzzzz";

        IReadOnlyList<string> chunks = new SimpleTextChunker().Chunk(input, maxChars: 12, overlap: 4);

        Assert.StartsWith("🧪", chunks[1], StringComparison.Ordinal);
        AssertWellFormedAndBounded(chunks, 12);
        Assert.EndsWith("zzz", chunks[^1], StringComparison.Ordinal);
    }

    [Fact]
    public void Policy_sentence_windows_keep_valid_characters_and_repeat_header()
    {
        const string header = "Rule: ";
        const int cap = 16;
        string input = header + "xxxxxxxxx🧪" + new string('z', 26);

        IReadOnlyList<string> chunks = new PolicyPackChunker().Chunk(input, maxChars: cap, overlap: 0);

        Assert.All(chunks, chunk => Assert.StartsWith(header, chunk, StringComparison.Ordinal));
        Assert.Equal(input[header.Length..], string.Concat(chunks.Select(chunk => chunk[header.Length..])));
        AssertWellFormedAndBounded(chunks, cap);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Oversized_structure_and_prior_manifest_chunks_keep_pairs_intact(bool priorManifest)
    {
        ITextChunker chunker = priorManifest ? new PriorManifestChunker() : new StructureAwareTextChunker();

        IReadOnlyList<string> chunks = chunker.Chunk("xxxxxxx🧪tail", maxChars: 8, overlap: 0);

        AssertWellFormedAndBounded(chunks, 8);
        Assert.Equal("xxxxxxx🧪tail", string.Concat(chunks));
    }

    [Fact]
    public void Tiny_window_preserves_integrity_or_reports_an_impossible_budget()
    {
        SimpleTextChunker chunker = new();

        Assert.Equal(new[] { "a", "b" }, chunker.Chunk("ab", maxChars: 1, overlap: 0));
        Assert.Throws<ArgumentOutOfRangeException>("maxChars", () => chunker.Chunk("🧪", maxChars: 1));
        AssertWellFormedAndBounded(chunker.Chunk("👩‍💻", maxChars: 2, overlap: 1), 2);
    }

    private static void AssertWellFormedAndBounded(IEnumerable<string> chunks, int cap)
    {
        UTF8Encoding strict = new(false, true);
        Assert.All(chunks, chunk =>
        {
            Assert.InRange(chunk.Length, 1, cap);
            Assert.True(strict.GetByteCount(chunk) > 0);
        });
    }
}
