using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class PackScaffoldDirectoryProtectionTests
{
    [Fact]
    public void Write_without_force_preserves_an_existing_scaffold_file()
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory();
        try
        {
            string target = Path.Combine(root.FullName, PackExportScaffoldWriter.PolicyPackFileName);
            File.WriteAllText(target, "existing contents");

            Assert.ThrowsAny<IOException>(() => PackExportScaffoldWriter.Write(root.FullName));

            Assert.Equal("existing contents", File.ReadAllText(target));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RunAsync_requires_force_for_a_directory_containing_a_subdirectory(bool force)
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory();
        try
        {
            string existingDirectory = Directory.CreateDirectory(Path.Combine(root.FullName, "existing")).FullName;
            string existingFile = Path.Combine(existingDirectory, "note.txt");
            File.WriteAllText(existingFile, "keep this");
            string[] args = force ? ["--output", root.FullName, "--force"] : ["--output", root.FullName];

            int result = await PackExportScaffoldCommand.RunAsync(args);

            Assert.Equal(force ? CliExitCode.Success : CliExitCode.OperationFailed, result);
            Assert.Equal(force, File.Exists(Path.Combine(root.FullName, PackExportScaffoldWriter.PolicyPackFileName)));
            Assert.Equal("keep this", File.ReadAllText(existingFile));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
