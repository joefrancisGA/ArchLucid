using ArchLucid.ContextIngestion.Mapping;

using FluentAssertions;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Suite", "Core")]
public sealed class ContextIngestionStableReferenceIdsTests
{
    [Fact]
    public void ForDocument_ignores_content_type_charset_parameters()
    {
        ContextIngestionStableReferenceIds.ForDocument("spec.txt", "text/plain")
            .Should()
            .Be(ContextIngestionStableReferenceIds.ForDocument("spec.txt", "text/plain; charset=utf-8"));
    }

    [Theory]
    [InlineData("text/plain", "TEXT/PLAIN")]
    [InlineData("text/markdown", "Text/Markdown")]
    public void ForDocument_ignores_content_type_casing(string lowerContentType, string upperContentType)
    {
        ContextIngestionStableReferenceIds.ForDocument("spec.txt", lowerContentType)
            .Should()
            .Be(ContextIngestionStableReferenceIds.ForDocument("spec.txt", upperContentType));
    }

    [Theory]
    [InlineData("json", "JSON")]
    [InlineData("terraform-show-json", "Terraform-Show-Json")]
    public void ForInfrastructureDeclaration_ignores_format_casing(string lowerFormat, string upperFormat)
    {
        ContextIngestionStableReferenceIds.ForInfrastructureDeclaration("env.json", lowerFormat)
            .Should()
            .Be(ContextIngestionStableReferenceIds.ForInfrastructureDeclaration("env.json", upperFormat));
    }

    [Theory]
    [InlineData("spec.txt", "SPEC.TXT")]
    [InlineData("Env.json", "env.JSON")]
    public void ForDocument_ignores_name_casing(string lowerName, string upperName)
    {
        ContextIngestionStableReferenceIds.ForDocument(lowerName, "text/plain")
            .Should()
            .Be(ContextIngestionStableReferenceIds.ForDocument(upperName, "text/plain"));
    }

    [Fact]
    public void ForDocument_distinguishes_supported_media_types_with_the_same_name()
    {
        string plainId1 = ContextIngestionStableReferenceIds.ForDocument("notes", "text/plain");
        string plainId2 = ContextIngestionStableReferenceIds.ForDocument("notes", "text/plain");

        plainId1.Should().NotBeNullOrWhiteSpace();
        plainId2.Should().Be(plainId1);

        string markdownId1 = ContextIngestionStableReferenceIds.ForDocument("notes", "text/markdown");
        string markdownId2 = ContextIngestionStableReferenceIds.ForDocument("notes", "text/markdown");

        markdownId1.Should().NotBeNullOrWhiteSpace();
        markdownId2.Should().Be(markdownId1);

        markdownId1.Should().NotBe(plainId1);
    }
}
