using System.IO.Compression;

using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ProofPacketZipReplacementTests
{
    [Fact]
    public async Task Replacement_cannot_write_its_own_source_archive()
    {
        DirectoryInfo source = Directory.CreateTempSubdirectory();
        try
        {
            string output = Path.Combine(source.FullName, "proof.zip");
            await Assert.ThrowsAsync<ArgumentException>(() =>
                ProofPacketZipWriter.WriteDirectoryToZipAsync(source.FullName, output));

            Assert.Empty(source.GetFileSystemInfos());
        }
        finally
        {
            source.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task Canceled_replacement_preserves_the_preceding_archive()
    {
        DirectoryInfo work = Directory.CreateTempSubdirectory();
        try
        {
            string source = Directory.CreateDirectory(Path.Combine(work.FullName, "source")).FullName;
            string item = Path.Combine(source, "report.txt");
            string output = Path.Combine(work.FullName, "proof.zip");
            File.WriteAllText(item, "first version");
            await ProofPacketZipWriter.WriteDirectoryToZipAsync(source, output);
            byte[] original = File.ReadAllBytes(output);
            File.WriteAllText(item, "replacement");

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                ProofPacketZipWriter.WriteDirectoryToZipAsync(source, output, new CancellationToken(canceled: true)));

            Assert.Equal(original, File.ReadAllBytes(output));
            Assert.Single(work.GetFiles());
        }
        finally
        {
            work.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task Successful_replacement_contains_only_the_new_source_data()
    {
        DirectoryInfo work = Directory.CreateTempSubdirectory();
        try
        {
            string source = Directory.CreateDirectory(Path.Combine(work.FullName, "source")).FullName;
            string item = Path.Combine(source, "report.txt");
            string output = Path.Combine(work.FullName, "proof.zip");
            File.WriteAllText(item, "first version");
            await ProofPacketZipWriter.WriteDirectoryToZipAsync(source, output);
            File.WriteAllText(item, "replacement");
            await ProofPacketZipWriter.WriteDirectoryToZipAsync(source, output);

            using ZipArchive zip = ZipFile.OpenRead(output);
            ZipArchiveEntry entry = Assert.Single(zip.Entries);
            Assert.Equal("report.txt", entry.FullName);
            using StreamReader reader = new(entry.Open());
            Assert.Equal("replacement", reader.ReadToEnd());
            Assert.Single(work.GetFiles());
        }
        finally
        {
            work.Delete(recursive: true);
        }
    }
}
