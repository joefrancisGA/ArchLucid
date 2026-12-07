using FluentAssertions;

namespace ArchLucid.Application.Tests.Authority;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class AuthorityCommitPersistenceStageRequiredAuditWiringTests
{
    [Fact]
    public void AuthorityCommitPersistenceStage_uses_LogRequiredAsync_not_TryLogAsync()
    {
        string repoRoot = FindRepoRoot();
        string path = Path.Combine(
            repoRoot,
            "ArchLucid.Application",
            "Runs",
            "Orchestration",
            "Commit",
            "AuthorityCommitPersistenceStage.cs");
        string text = File.ReadAllText(path);

        text.Should().Contain("AuthorityCommittedChainDurableAudit.LogRequiredAsync(");
        text.Should().NotContain("AuthorityCommittedChainDurableAudit.TryLogAsync(");
    }

    private static string FindRepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);

        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "ArchLucid.sln")))
                return dir.FullName;

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate ArchLucid.sln from test base directory.");
    }
}
