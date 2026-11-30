using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class DoctorOutputDirectoryProbeTests
{
    [Fact]
    public void ProbeOutputDirectory_keeps_an_existing_file_unchanged()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory();
        try
        {
            string existing = Path.Combine(directory.FullName, ".archlucid-write-probe");
            File.WriteAllText(existing, "existing contents");

            DoctorCommand.ProbeOutputDirectory(directory.FullName);

            Assert.Equal("existing contents", File.ReadAllText(existing));
            Assert.Single(directory.GetFiles());
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void ProbeOutputDirectory_creates_a_missing_directory_and_leaves_no_file()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory();
        try
        {
            string output = Path.Combine(directory.FullName, "output");

            DoctorCommand.ProbeOutputDirectory(output);

            Assert.True(Directory.Exists(output));
            Assert.Empty(Directory.EnumerateFileSystemEntries(output));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
