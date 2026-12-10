using FluentAssertions;

namespace ArchLucid.Persistence.Tests.Support;

[Trait("Category", "Unit")]
public sealed class RelationalScopeChildInsertSqlTests
{
    [Fact]
    public void Finding_record_insert_inherits_scope_from_parent_snapshot()
    {
        RelationalScopeChildInsertSql.FindingRecordFromSnapshot.Should().Contain("fs.TenantId");
        RelationalScopeChildInsertSql.FindingRecordFromSnapshot.Should().Contain("fs.WorkspaceId");
        RelationalScopeChildInsertSql.FindingRecordFromSnapshot.Should().Contain("fs.ProjectId");
        RelationalScopeChildInsertSql.FindingRecordFromSnapshot.Should().Contain("WHERE fs.FindingsSnapshotId = @FindingsSnapshotId");
    }

    [Fact]
    public void Golden_manifest_child_inserts_inherit_scope_from_parent_manifest()
    {
        RelationalScopeChildInsertSql.GoldenManifestDecisionFromManifest.Should().Contain("m.TenantId");
        RelationalScopeChildInsertSql.GoldenManifestProvenanceSourceFindingFromManifest.Should().Contain("m.ProjectId");
        RelationalScopeChildInsertSql.GoldenManifestProvenanceAppliedRuleFromManifest.Should().Contain("WHERE m.ManifestId = @ManifestId");
        RelationalScopeChildInsertSql.GoldenManifestWarningFromManifest.Should().Contain("m.WorkspaceId");
        RelationalScopeChildInsertSql.GoldenManifestDecisionEvidenceLinkFromManifest.Should().Contain("FROM dbo.GoldenManifests m");
        RelationalScopeChildInsertSql.GoldenManifestProvenanceSourceGraphNodeFromManifest.Should().Contain("@NodeId");
    }
}