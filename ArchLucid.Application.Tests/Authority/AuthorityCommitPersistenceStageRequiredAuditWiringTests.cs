using FluentAssertions;

namespace ArchLucid.Application.Tests.Authority;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class AuthorityCommitPersistenceStageRequiredAuditWiringTests
{
    [Fact]
    public void AuthorityCommitPersistenceStage_requests_finalization_owned_Required_chain_audit()
    {
        string repoRoot = FindRepoRoot();
        string stagePath = Path.Combine(
            repoRoot,
            "ArchLucid.Application",
            "Runs",
            "Orchestration",
            "Commit",
            "AuthorityCommitPersistenceStage.cs");
        string stageText = File.ReadAllText(stagePath);

        stageText.Should().Contain(
            "EmitAuthorityCommittedChainRequiredAudit = emitAuthorityCommittedChainRequiredAudit");
        stageText.Should().NotContain("AuthorityCommittedChainDurableAudit.LogRequiredAsync(");
        stageText.Should().NotContain("AuthorityCommittedChainDurableAudit.TryLogAsync(");
        stageText.Should().NotContain("AuthorityCommittedChainDurableAudit.LogRequiredInUnitOfWorkAsync(");
    }

    [Fact]
    public void ManifestFinalizationService_enlists_Required_chain_audit_before_sql_commit()
    {
        string repoRoot = FindRepoRoot();
        string sqlPath = Path.Combine(
            repoRoot,
            "ArchLucid.Application",
            "Runs",
            "Finalization",
            "ManifestFinalizationService.Sql.cs");
        string legacyPath = Path.Combine(
            repoRoot,
            "ArchLucid.Application",
            "Runs",
            "Finalization",
            "ManifestFinalizationService.Legacy.cs");
        string helperPath = Path.Combine(
            repoRoot,
            "ArchLucid.Application",
            "Runs",
            "Finalization",
            "ManifestFinalizationService.AuthorityChainAudit.cs");

        string sqlText = File.ReadAllText(sqlPath);
        string legacyText = File.ReadAllText(legacyPath);
        string helperText = File.ReadAllText(helperPath);

        sqlText.Should().Contain("EmitAuthorityCommittedChainRequiredAuditAsync(");
        sqlText.Should().Contain("enlistInUnitOfWork: true");
        legacyText.Should().Contain("EmitAuthorityCommittedChainRequiredAuditAsync(");
        legacyText.Should().Contain("enlistInUnitOfWork: false");

        int supersedeIndex = legacyText.IndexOf(
            "SupersedeUnreferencedActiveGoldenManifestsAsync(",
            StringComparison.Ordinal);
        int emitIndex = legacyText.IndexOf(
            "EmitAuthorityCommittedChainRequiredAuditAsync(",
            StringComparison.Ordinal);
        supersedeIndex.Should().BeGreaterThanOrEqualTo(0);
        emitIndex.Should().BeGreaterThan(supersedeIndex);

        helperText.Should().Contain("AuthorityCommittedChainDurableAudit.LogRequiredInUnitOfWorkAsync(");
        helperText.Should().Contain("AuthorityCommittedChainDurableAudit.LogRequiredAsync(");
        helperText.Should().Contain("\"authority-career-commit\"");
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
