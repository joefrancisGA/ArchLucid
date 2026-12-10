using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.ArtifactSynthesis.Packaging;
using ArchLucid.ArtifactSynthesis.Services;

using FluentAssertions;

namespace ArchLucid.ArtifactSynthesis.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ArtifactPackagingServiceTests
{
    private sealed class FixedContentTypeResolver : IArtifactContentTypeResolver
    {
        public string Resolve(SynthesizedArtifact artifact)
        {
            _ = artifact;

            return "text/plain";
        }
    }

    [Fact]
    public void BuildSingleFileExport_sanitizes_name_and_encodes_utf8()
    {
        ArtifactPackagingService sut = new(new FixedContentTypeResolver());
        SynthesizedArtifact artifact = new()
        {
            Name = "bad|name?.txt",
            Content = "hello",
            Format = "text",
            ContentHash = "x",
            ArtifactType = "t",
        };

        ArtifactFileExport export = sut.BuildSingleFileExport(artifact);

        export.FileName.Should().NotContain("|").And.NotContain("?");
        Encoding.UTF8.GetString(export.Content).Should().Be("hello");
        export.ContentType.Should().Be("text/plain");
    }

    [Fact]
    public void BuildBundlePackage_writes_zip_with_index_and_metadata()
    {
        ArtifactPackagingService sut = new(new FixedContentTypeResolver());
        Guid manifestId = Guid.NewGuid();
        List<SynthesizedArtifact> artifacts =
        [
            new()
            {
                Name = "a.txt",
                Content = "a",
                Format = "text",
                ContentHash = "ha",
                ArtifactType = "A",
                ArtifactId = Guid.NewGuid(),
            },
            new()
            {
                Name = "b.txt",
                Content = "b",
                Format = "text",
                ContentHash = "hb",
                ArtifactType = "B",
                ArtifactId = Guid.NewGuid(),
            },
        ];

        ArtifactPackage package = sut.BuildBundlePackage(manifestId, artifacts);

        package.PackageFileName.Should().Contain(manifestId.ToString("N"));
        using MemoryStream stream = new(package.Content);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);
        archive.GetEntry("bundle-index.json").Should().NotBeNull();
        archive.GetEntry("package-metadata.json").Should().NotBeNull();
        archive.GetEntry("a.txt").Should().NotBeNull();
        archive.GetEntry("b.txt").Should().NotBeNull();
    }

    [Fact]
    public void BuildBundlePackage_entry_bytes_match_single_file_and_published_hash()
    {
        ArtifactPackagingService sut = new(new FixedContentTypeResolver());
        const string content = "storage — café";
        SynthesizedArtifact artifact = new()
        {
            Name = "evidence.txt",
            Content = content,
            Format = "text",
            ContentHash = ArtifactHashing.ComputeHash(content),
            ArtifactType = "Evidence",
        };

        ArtifactPackage package = sut.BuildBundlePackage(Guid.NewGuid(), [artifact]);
        using MemoryStream stream = new(package.Content);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);
        using Stream entryStream = archive.GetEntry("evidence.txt")!.Open();
        using MemoryStream bytes = new();
        entryStream.CopyTo(bytes);
        using Stream indexStream = archive.GetEntry("bundle-index.json")!.Open();
        using StreamReader indexReader = new(indexStream, Encoding.UTF8);
        using JsonDocument index = JsonDocument.Parse(indexReader.ReadToEnd());

        byte[] payload = bytes.ToArray();
        payload.Should().Equal(sut.BuildSingleFileExport(artifact).Content);
        Convert.ToHexString(SHA256.HashData(payload)).Should().Be(
            index.RootElement[0].GetProperty("ContentHash").GetString());
    }

    [Fact]
    public void BuildRunExportPackage_readme_includes_optional_manifest_context()
    {
        ArtifactPackagingService sut = new(new FixedContentTypeResolver());
        Guid runId = Guid.NewGuid();
        Guid manifestId = Guid.NewGuid();
        const string manifestJson = """{"manifestId":"00000000-0000-0000-0000-000000000001"}""";
        RunExportReadmeContext readme = new()
        {
            ManifestDisplayName = "Staging rollout",
            ManifestHash = "sha-example",
            RuleSetLabel = "default-rules 2.0",
            OperatorShellReviewRelativePath = "/reviews/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
        };

        ArtifactPackage package = sut.BuildRunExportPackage(
            runId,
            manifestId,
            [],
            manifestJson,
            traceJson: null,
            readme);

        using MemoryStream stream = new(package.Content);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);
        ZipArchiveEntry? readmeEntry = archive.GetEntry("README.txt");
        readmeEntry.Should().NotBeNull();
        using StreamReader reader = new(readmeEntry.Open(), Encoding.UTF8);
        string text = reader.ReadToEnd();
        text.Should().Contain(runId.ToString());
        text.Should().Contain(manifestId.ToString());
        text.Should().Contain("Staging rollout");
        text.Should().Contain("sha-example");
        text.Should().Contain("default-rules 2.0");
        text.Should().Contain("Review continuity");
        text.Should().Contain("/reviews/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        text.Should().Contain("manifest.json");
    }

    [Fact]
    public void BuildRunExportPackage_readme_always_lists_optional_entries()
    {
        ArtifactPackagingService sut = new(new FixedContentTypeResolver());
        Guid runId = Guid.NewGuid();
        Guid manifestId = Guid.NewGuid();
        const string manifestJson = """{"manifestId":"00000000-0000-0000-0000-000000000001"}""";

        ArtifactPackage package = sut.BuildRunExportPackage(
            runId,
            manifestId,
            [],
            manifestJson,
            traceJson: null,
            readmeContext: null);

        using MemoryStream stream = new(package.Content);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);
        using StreamReader reader = new(archive.GetEntry("README.txt")!.Open(), Encoding.UTF8);
        string text = reader.ReadToEnd();

        text.Should().Contain("decision-trace.json       — authority decision trace when the API included one");
        text.Should().Contain("artifacts/architecture-graph.png — optional raster");
    }

    [Fact]
    public void BuildRunExportPackage_embeds_optional_architecture_png_beside_artifact_text_entries()
    {
        ArtifactPackagingService sut = new(new FixedContentTypeResolver());
        Guid runId = Guid.NewGuid();
        Guid manifestId = Guid.NewGuid();
        const string manifestJson = "{}";
        byte[] fakePng = [0x89, (byte)'P', (byte)'N', (byte)'G'];

        ArtifactPackage package = sut.BuildRunExportPackage(
            runId,
            manifestId,
            [],
            manifestJson,
            traceJson: null,
            readmeContext: null,
            renderedArchitectureDiagramPng: fakePng);

        using MemoryStream stream = new(package.Content);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);

        ZipArchiveEntry? png = archive.GetEntry("artifacts/architecture-graph.png");

        png.Should().NotBeNull();

        using MemoryStream pngStream = new();

        png!.Open().CopyTo(pngStream);
        pngStream.ToArray().Should().Equal(fakePng);
    }

    [Fact]
    public void BuildRunExportPackage_embeds_optional_fnd147_second_order_offline_export_annex()
    {
        ArtifactPackagingService sut = new(new FixedContentTypeResolver());
        Guid runId = Guid.NewGuid();
        Guid manifestId = Guid.NewGuid();
        const string manifestJson = "{}";
        const string annexJson = """{"scope":"fnd147-second-order-architecture-run-export"}""";

        ArtifactPackage package = sut.BuildRunExportPackage(
            runId,
            manifestId,
            [],
            manifestJson,
            fnd147SecondOrderOfflineExportJson: annexJson);

        using MemoryStream stream = new(package.Content);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);
        ZipArchiveEntry? annex = archive.GetEntry("assurance/fnd147-second-order-architecture-run-export.json");
        annex.Should().NotBeNull();
        using StreamReader reader = new(annex!.Open(), Encoding.UTF8);
        reader.ReadToEnd().Should().Be(annexJson);
    }

    [Fact]
    public void BuildRunExportPackage_embeds_optional_fnd149_portfolio_compare_offline_export_annex()
    {
        ArtifactPackagingService sut = new(new FixedContentTypeResolver());
        Guid runId = Guid.NewGuid();
        Guid manifestId = Guid.NewGuid();
        const string manifestJson = "{}";
        const string annexJson = """{"scope":"fnd149-portfolio-compare-per-option-export"}""";

        ArtifactPackage package = sut.BuildRunExportPackage(
            runId,
            manifestId,
            [],
            manifestJson,
            fnd149PortfolioCompareOfflineExportJson: annexJson);

        using MemoryStream stream = new(package.Content);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);
        ZipArchiveEntry? annex = archive.GetEntry("assurance/fnd149-portfolio-compare-per-option-export.json");
        annex.Should().NotBeNull();
        using StreamReader reader = new(annex!.Open(), Encoding.UTF8);
        reader.ReadToEnd().Should().Be(annexJson);
    }

    [Fact]
    public void BuildTerraformAdvisoryPlaceholderExport_writes_zip_with_disclaimer_and_stub()
    {
        ArtifactPackagingService sut = new(new FixedContentTypeResolver());
        Guid runId = Guid.NewGuid();

        ArtifactPackage package = sut.BuildTerraformAdvisoryPlaceholderExport(runId);

        package.PackageFileName.Should().Be($"archlucid-terraform-advisory-{runId:N}.zip");
        using MemoryStream stream = new(package.Content);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);
        ZipArchiveEntry? readmeEntry = archive.GetEntry("README.txt");
        readmeEntry.Should().NotBeNull();
        using (StreamReader reader = new(readmeEntry!.Open(), Encoding.UTF8))
        {
            string text = reader.ReadToEnd();
            text.Should().StartWith("ArchLucid Terraform advisory export (placeholder)");
            text.Should().Contain(runId.ToString("D"));
        }

        archive.GetEntry("advisory-placeholder.tf").Should().NotBeNull();
        ZipArchiveEntry? advisory = archive.GetEntry("ADVISORY.md");
        advisory.Should().NotBeNull();
        using (StreamReader advReader = new(advisory!.Open(), Encoding.UTF8))
        {
            string advisoryText = advReader.ReadToEnd();
            advisoryText.Should().Contain("never applies or destroys");
            advisoryText.Should().Contain("terraform apply");
        }

        archive.GetEntry("package-metadata.json").Should().NotBeNull();
    }
}
