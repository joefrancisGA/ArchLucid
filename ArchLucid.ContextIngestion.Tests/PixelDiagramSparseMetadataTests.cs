using ArchLucid.ContextIngestion.ConnectorStages;
using ArchLucid.ContextIngestion.Models;
using ArchLucid.ContextIngestion.Models.ConnectorPayloads;
using ArchLucid.ContextIngestion.Parsing;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class PixelDiagramSparseMetadataTests
{
    [Theory]
    [InlineData("""{"intakeStub":null}""")]
    [InlineData("""{"intakeStub":[]}""")]
    [InlineData("""{"intakeStub":{"kind":123}}""")]
    public void Non_stub_metadata_is_ignored_without_an_exception(string content)
    {
        Assert.False(PixelDiagramIntakeStubDetector.TryDetect(Document(content), out _));
    }

    [Fact]
    public void Malformed_optional_metadata_does_not_hide_a_recognized_stub()
    {
        const string content = """{"intakeStub":{"kind":"pixel-diagram-not-verifiable","sourceMimeType":17}}""";
        Assert.True(PixelDiagramIntakeStubDetector.TryDetect(Document(content), out var metadata));
        Assert.Equal(string.Empty, metadata.SourceMimeType);
    }

    [Fact]
    public async Task Bom_prefixed_stub_still_gets_the_not_verifiable_warning()
    {
        string content = "\uFEFF" +
            """{"nodes":[],"edges":[],"intakeStub":{"kind":"pixel-diagram-not-verifiable","sourceMimeType":"image/png"}}""";
        DocumentConnectorPayloadNormalizer normalizer = new([new ArchLucidDiagramJsonContextDocumentParser()]);
        NormalizedContextBatch batch = await normalizer.NormalizeAsync(
            new DocumentConnectorPayload { Documents = [Document(content)] }, CancellationToken.None);

        Assert.Empty(batch.CanonicalObjects);
        Assert.StartsWith(PixelDiagramNotVerifiableWarnings.Prefix, Assert.Single(batch.Warnings), StringComparison.Ordinal);
    }

    private static ContextDocumentReference Document(string content) =>
        new()
        {
            Name = "example.diagram.json",
            ContentType = SupportedContextDocumentContentTypes.StructuredDiagramJson,
            Content = content,
        };
}
