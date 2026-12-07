using FluentAssertions;

namespace ArchLucid.Application.Tests.Replay;

/// <summary>
///     Source wiring lock: replay commit must fail-closed on Required
///     <c>AuthorityCommittedChainPersisted</c> audit (INV-003), not soft-swallow like demo seed.
/// </summary>
[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ReplayRunCommitStageRequiredAuditWiringTests
{
    [Fact]
    public void ReplayRunCommitStage_uses_LogRequiredAsync_not_TryLogAsync_for_chain_persist_audit()
    {
        string repoRoot = FindRepoRoot();
        string path = Path.Combine(repoRoot, "ArchLucid.Application", "Replay", "ReplayRunCommitStage.cs");
        string text = File.ReadAllText(path);

        text.Should().Contain("AuthorityCommittedChainDurableAudit.LogRequiredInUnitOfWorkAsync(");
        text.Should().Contain("AuthorityCommittedChainDurableAudit.LogRequiredAsync(");
        text.Should().Contain("SupportsExternalTransaction");
        text.Should().NotContain("AuthorityCommittedChainDurableAudit.TryLogAsync(");
        text.Should().Contain("\"replay-commit\"");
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
