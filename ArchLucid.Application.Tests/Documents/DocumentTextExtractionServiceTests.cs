using ArchLucid.Application.Documents;

using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

using FluentAssertions;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Documents;

[Trait("Category", "Unit")]
public sealed class DocumentTextExtractionServiceTests
{
  [Fact]
  public async Task ExtractAsync_propagates_cancellation_during_upload_read()
  {
    using CancellationTokenSource source = new();
    Mock<IFormFile> file = new(MockBehavior.Strict);
    file.Setup(f => f.FileName).Returns("brief.docx");
    file.Setup(f => f.Length).Returns(100);
    file.Setup(f => f.CopyToAsync(It.IsAny<Stream>(), source.Token))
      .Returns((Stream _, CancellationToken token) =>
      {
        source.Cancel();
        return Task.FromCanceled(token);
      });
    DocumentTextExtractionService sut = new(NullLogger<DocumentTextExtractionService>.Instance);

    OperationCanceledException exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
      () => sut.ExtractAsync(file.Object, source.Token));

    Assert.Equal(source.Token, exception.CancellationToken);
  }

  [Theory]
  [InlineData(1, false)]
  [InlineData(2, true)]
  public async Task ExtractAsync_docx_retains_only_complete_characters_at_the_output_limit(int remainingCodeUnits, bool pairFits)
  {
    int limit = DocumentTextExtractionLimits.MaxOutputCharacters;
    string prefix = new('x', limit - remainingCodeUnits);
    const string supplementaryCharacter = "\U0001F680";
    byte[] bytes = CreateDocxBytes(prefix + supplementaryCharacter + "tail");
    IFormFile file = CreateFormFile("brief.docx", bytes, "application/vnd.openxmlformats-officedocument.wordprocessingml.document");
    DocumentTextExtractionService sut = new(NullLogger<DocumentTextExtractionService>.Instance);

    DocumentTextExtractionResult result = await sut.ExtractAsync(file, CancellationToken.None);

    Assert.True(result.Succeeded);
    Assert.True(result.Truncated);
    Assert.Equal(pairFits ? prefix + supplementaryCharacter : prefix, result.Text);
    Assert.Equal(result.Text.Length, result.CharacterCount);
  }

  [Fact]
  public async Task ExtractAsync_docx_returns_normalized_text()
  {
    byte[] docxBytes = CreateDocxBytes("Microsoft Azure with PCI-DSS scope and a $25,000 monthly budget.");
    DocumentTextExtractionService sut = new(NullLogger<DocumentTextExtractionService>.Instance);
    IFormFile file = CreateFormFile("architecture-brief.docx", docxBytes, "application/vnd.openxmlformats-officedocument.wordprocessingml.document");

    DocumentTextExtractionResult result = await sut.ExtractAsync(file, CancellationToken.None);

    result.Succeeded.Should().BeTrue();
    result.Text.Should().Contain("Microsoft Azure");
    result.Text.Should().Contain("PCI-DSS");
    result.CharacterCount.Should().Be(result.Text.Length);
  }

  [Fact]
  public async Task ExtractAsync_unsupported_extension_fails_validation()
  {
    DocumentTextExtractionService sut = new(NullLogger<DocumentTextExtractionService>.Instance);
    IFormFile file = CreateFormFile("notes.txt", "plain text"u8.ToArray(), "text/plain");

    DocumentTextExtractionResult result = await sut.ExtractAsync(file, CancellationToken.None);

    result.Succeeded.Should().BeFalse();
    result.FailureDetail.Should().Contain("Only PDF and DOCX");
  }

  private static IFormFile CreateFormFile(string fileName, byte[] content, string contentType)
  {
    Mock<IFormFile> file = new();
    MemoryStream stream = new(content);
    file.Setup(static f => f.FileName).Returns(fileName);
    file.Setup(static f => f.Length).Returns(content.LongLength);
    file.Setup(static f => f.ContentType).Returns(contentType);
    file.Setup(static f => f.CopyToAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
      .Returns<Stream, CancellationToken>((target, _) =>
      {
        stream.Position = 0;
        return stream.CopyToAsync(target);
      });

    return file.Object;
  }

  private static byte[] CreateDocxBytes(string bodyText)
  {
    using MemoryStream stream = new();
    using (WordprocessingDocument document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document, true))
    {
      MainDocumentPart mainPart = document.AddMainDocumentPart();
      mainPart.Document = new Document(new Body(new Paragraph(new Run(new Text(bodyText)))));
      mainPart.Document.Save();
    }

    return stream.ToArray();
  }
}
