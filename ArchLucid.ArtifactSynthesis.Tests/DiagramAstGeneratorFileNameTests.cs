using System.Text.Json;

using ArchLucid.ArtifactSynthesis.Generators;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Manifest.Sections;

namespace ArchLucid.ArtifactSynthesis.Tests;

[Trait("Suite", "ArtifactSynthesis")]
public sealed class DiagramAstGeneratorFileNameTests
{
    [Theory]
    [InlineData("CAFÉ / North", "café-north-diagram-ast.json")]
    [InlineData("\U00010400 / 東京", "\U00010428-東京-diagram-ast.json")]
    [InlineData("Review 🧩", "review-🧩-diagram-ast.json")]
    public async Task GenerateAsync_lowercases_the_stem_without_changing_the_diagram_title(
        string title,
        string expectedName)
    {
        var manifest = new ManifestDocument { Metadata = new ManifestMetadata { Name = title } };

        var artifact = await new DiagramAstGenerator().GenerateAsync(manifest, CancellationToken.None);

        Assert.Equal(expectedName, artifact.Name);
        using JsonDocument json = JsonDocument.Parse(artifact.Content);
        Assert.Equal(title, json.RootElement.GetProperty("Title").GetString());
    }
}
