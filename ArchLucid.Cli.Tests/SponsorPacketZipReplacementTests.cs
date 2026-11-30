using System.IO.Compression;

using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SponsorPacketZipReplacementTests
{
    [Fact]
    public async Task Canceled_replacement_preserves_the_existing_zip()
    {
        DirectoryInfo source = Directory.CreateTempSubdirectory();
        try
        {
            string output = Path.Combine(source.FullName, "sponsor.zip");
            string report = Path.Combine(source.FullName, "report.txt");
            File.WriteAllText(report, "original");
            await SponsorPacketWriter.WriteZipAsync(source.FullName, output, CancellationToken.None);
            byte[] originalZip = File.ReadAllBytes(output);
            File.WriteAllText(report, "replacement");

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                SponsorPacketWriter.WriteZipAsync(source.FullName, output, new CancellationToken(canceled: true)));

            Assert.Equal(originalZip, File.ReadAllBytes(output));
            Assert.Equal(2, source.GetFiles().Length);
        }
        finally
        {
            source.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task Successful_replacement_in_source_includes_only_sorted_root_artifacts()
    {
        DirectoryInfo source = Directory.CreateTempSubdirectory();
        try
        {
            string output = Path.Combine(source.FullName, "sponsor.zip");
            File.WriteAllText(Path.Combine(source.FullName, "z.txt"), "z");
            File.WriteAllText(Path.Combine(source.FullName, "a.txt"), "original");
            File.WriteAllText(Path.Combine(source.CreateSubdirectory("nested").FullName, "ignore.txt"), "nested");
            await SponsorPacketWriter.WriteZipAsync(source.FullName, output, CancellationToken.None);
            File.WriteAllText(Path.Combine(source.FullName, "a.txt"), "replacement");

            Assert.Equal(CliExitCode.Success,
                await SponsorPacketWriter.WriteZipAsync(source.FullName, output, CancellationToken.None));

            using ZipArchive archive = ZipFile.OpenRead(output);
            Assert.Equal(new[] { "a.txt", "z.txt" }, archive.Entries.Select(entry => entry.FullName));
            using StreamReader reader = new(archive.Entries[0].Open());
            Assert.Equal("replacement", reader.ReadToEnd());
            Assert.Equal(3, source.GetFiles().Length);
        }
        finally
        {
            source.Delete(recursive: true);
        }
    }
}
