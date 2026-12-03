using System.Text.Json;

using ArchLucid.Retrieval.Indexing;
using ArchLucid.Retrieval.Models;

using Microsoft.Extensions.Options;

namespace ArchLucid.Retrieval.Tests;

[Trait("Category", "Unit")]
public sealed class PolicyPackCorpusContentHashTests
{
    [Theory]
    [InlineData("severity", "Warning")]
    [InlineData("controlName", "Updated control")]
    [InlineData("appliesToCategory", "Data")]
    public async Task BuildDocumentsAsync_reindexes_when_only_rendered_rule_metadata_changes(
        string field,
        string updatedValue)
    {
        string directory = Path.Combine(Path.GetTempPath(), $"archlucid-policy-hash-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);

        try
        {
            string file = Path.Combine(directory, "compliance-rules.json");
            Dictionary<string, string> rule = new(StringComparer.Ordinal)
            {
                ["ruleId"] = "rule-1",
                ["controlName"] = "Control",
                ["description"] = "Description remains unchanged.",
                ["severity"] = "Info",
                ["appliesToCategory"] = "Platform",
            };
            var fixture = new { rulePackId = "pack-test", version = "1", rules = new[] { rule } };
            PolicyPackCorpusIndexer indexer = new(new TestOptions(directory));

            await File.WriteAllTextAsync(file, JsonSerializer.Serialize(fixture));
            RetrievalDocument before = Assert.Single(await indexer.BuildDocumentsAsync(CancellationToken.None));

            rule[field] = updatedValue;
            await File.WriteAllTextAsync(file, JsonSerializer.Serialize(fixture));
            RetrievalDocument after = Assert.Single(await indexer.BuildDocumentsAsync(CancellationToken.None));
            RetrievalDocument unchanged = Assert.Single(await indexer.BuildDocumentsAsync(CancellationToken.None));

            Assert.Equal(before.DocumentId, after.DocumentId);
            Assert.Contains(updatedValue, after.Content, StringComparison.Ordinal);
            Assert.NotEqual(before.ContentHash, after.ContentHash);
            Assert.Equal(after.ContentHash, unchanged.ContentHash);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private sealed class TestOptions(string directory) : IOptionsMonitor<PolicyPackCorpusIndexerOptions>
    {
        public PolicyPackCorpusIndexerOptions CurrentValue { get; } = new() { PolicyPacksDirectory = directory };

        public PolicyPackCorpusIndexerOptions Get(string? name) => CurrentValue;

        public IDisposable? OnChange(Action<PolicyPackCorpusIndexerOptions, string?> listener) => null;
    }
}
