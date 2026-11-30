using ArchLucid.Cli.Commands;
using ArchLucid.Cli.Stack.Doctor;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class StackDoctorAnswersErrorTests
{
    [Theory]
    [InlineData("answers.yaml", "azure: [", false)]
    [InlineData("answers.json", """{"azure":null}""", false)]
    [InlineData("answers.json", """{"azure":{"environment":null}}""", false)]
    [InlineData("missing.yaml", null, false)]
    [InlineData("archlucid.stack.yaml", "azure: [", true)]
    public async Task Unusable_answers_return_a_cli_usage_error(string name, string? contents, bool useDefaultName)
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory();
        try
        {
            DirectoryInfo markerDir = root.CreateSubdirectory(Path.Combine("docs", "go-to-market"));
            File.WriteAllText(Path.Combine(markerDir.FullName, "AZURE_MARKETPLACE_SAAS_OFFER.md"), "fixture marker");
            string path = Path.Combine(root.FullName, name);
            if (contents is not null)
                File.WriteAllText(path, contents);

            Assert.False(StackDoctorProfileResolver.TryResolveFromAnswersFile(path, out string profile, out string? error));
            Assert.Empty(profile);
            Assert.False(string.IsNullOrWhiteSpace(error));

            string[] args = useDefaultName
                ? ["--repo-root", root.FullName]
                : ["--repo-root", root.FullName, "--answers", path];
            int exitCode = await StackDoctorCommand.RunAsync(args);
            Assert.Equal(CliExitCode.UsageError, exitCode);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
