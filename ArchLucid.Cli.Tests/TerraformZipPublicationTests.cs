using System.IO.Compression;

using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class TerraformZipPublicationTests
{
    [Fact]
    public async Task Failed_preparation_preserves_prior_archive()
    {
        DirectoryInfo work = Directory.CreateTempSubdirectory();
        try
        {
            DirectoryInfo source = work.CreateSubdirectory("source");
            string output = Path.Combine(work.FullName, "export.zip");
            File.WriteAllText(Path.Combine(source.FullName, "main.tf"), "# initial");
            await TerraformExportZipWriter.ZipDirectoryAsync(source.FullName, output);
            byte[] original = File.ReadAllBytes(output);

            File.Delete(Path.Combine(source.FullName, "ADVISORY.md"));
            source.CreateSubdirectory("ADVISORY.md");
            Exception? error = await Record.ExceptionAsync(
                () => TerraformExportZipWriter.ZipDirectoryAsync(source.FullName, output));

            Assert.True(error is IOException or UnauthorizedAccessException, error?.ToString());
            Assert.Equal(original, File.ReadAllBytes(output));
            Assert.Single(work.GetFiles());
        }
        finally
        {
            work.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task Successful_replacement_contains_updated_artifacts_and_advisory()
    {
        DirectoryInfo work = Directory.CreateTempSubdirectory();
        try
        {
            DirectoryInfo source = work.CreateSubdirectory("source");
            string module = Path.Combine(source.CreateSubdirectory("modules").FullName, "main.tf");
            string output = Path.Combine(work.FullName, "export.zip");
            File.WriteAllText(module, "# initial");
            await TerraformExportZipWriter.ZipDirectoryAsync(source.FullName, output);

            File.WriteAllText(module, "# updated");
            await TerraformExportZipWriter.ZipDirectoryAsync(source.FullName, output);

            using ZipArchive zip = ZipFile.OpenRead(output);
            using StreamReader moduleReader = new(Assert.Single(zip.Entries, e => e.FullName == "modules/main.tf").Open());
            using StreamReader advisoryReader = new(Assert.Single(zip.Entries, e => e.FullName == "ADVISORY.md").Open());
            Assert.Equal("# updated", moduleReader.ReadToEnd());
            Assert.Contains("Review before applying", advisoryReader.ReadToEnd(), StringComparison.Ordinal);
            Assert.Single(work.GetFiles());
        }
        finally
        {
            work.Delete(recursive: true);
        }
    }
}
