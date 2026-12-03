using FluentAssertions;

namespace ArchLucid.KnowledgeGraph.Tests;

[Trait("Suite", "KnowledgeGraph")]
public sealed class SecureNowInventoryEdgeArchitectureTests
{
    [Fact]
    public void InfraEvidence_materializer_sources_do_not_add_management_azure_com_inventory_clients()
    {
        string repoRoot = FindRepoRoot();
        string[] searchRoots =
        [
            Path.Combine(repoRoot, "ArchLucid.Application", "InfraEvidence"),
            Path.Combine(repoRoot, "ArchLucid.Core", "InfraEvidence"),
            Path.Combine(repoRoot, "ArchLucid.Persistence", "InfraEvidence"),
        ];

        foreach (string root in searchRoots)
        {
            Directory.Exists(root).Should().BeTrue(because: $"the SA-02 source root {root} must be present");
            string[] files = Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories);
            files.Should().NotBeEmpty(because: $"SA-02 must inspect C# source in {root}");

            foreach (string file in files)
            {
                string contents = File.ReadAllText(file);
                contents.Should().NotContain(
                    "management.azure.com",
                    because: $"SA-02 requires one collector family — no new ARM inventory clients in {file}");
            }
        }
    }

    private static string FindRepoRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ArchLucid.sln")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("Could not locate the ArchLucid source checkout (ArchLucid.sln).");
    }
}
