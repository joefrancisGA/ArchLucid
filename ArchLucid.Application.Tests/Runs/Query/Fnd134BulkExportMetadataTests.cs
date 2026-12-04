using System.Text.Json;

using ArchLucid.Application.Runs.Query;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Sql;

namespace ArchLucid.Application.Tests.Runs.Query;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd134BulkExportMetadataTests
{
    [Fact]
    public void Keyset_page_carries_held_and_unmarked_rows_with_their_snapshot_and_cursor()
    {
        Guid snapshot = Guid.NewGuid();
        Guid recordId = Guid.NewGuid();
        var held = new Finding { FindingId = "held" };
        held.Properties[FindingTemporalConclusionHold.PropertyKey] = "unexpected-marker";
        var unmarked = new Finding { FindingId = "ordinary" };
        var page = FindingsSnapshotRepositoryCore.BuildKeysetPage(
            [new FindingKeysetEnvelope(1, Guid.NewGuid(), held, null), new FindingKeysetEnvelope(2, recordId, unmarked, null),
                new FindingKeysetEnvelope(3, Guid.NewGuid(), new Finding(), null)],
            false, null, null, null, 2);
        var body = RunFindingsListResponseBuilder.Build("run", false, page, new Dictionary<string, RunFindingExternalTrackingProjection>(), snapshot);
        Assert.Equal(snapshot, body.FindingsSnapshotId);
        Assert.Equal(recordId, body.NextCursorFindingRecordId);
        Assert.Equal("unknown", body.Items[0].TemporalConclusionHold);
        var wire = JsonSerializer.SerializeToElement(body.Items[1], new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        });
        Assert.Equal(JsonValueKind.Null, wire.GetProperty("temporalConclusionHold").ValueKind);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Both_keysets_read_exact_scoped_temporal_marker_in_the_existing_page_query(bool priority)
    {
        var scope = new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        var sql = FindingRecordKeysetListSql.BuildKeysetPage(scope, priority);
        foreach (string predicate in new[] { "fr.TenantId = @ScopeTenantId", "fr.WorkspaceId = @ScopeWorkspaceId",
            "fr.ProjectId = @ScopeProjectId", "FindingsSnapshotId = @FsId", "fp.FindingRecordId = fr.FindingRecordId",
            "fp.TenantId = fr.TenantId", "fp.WorkspaceId = fr.WorkspaceId", "fp.ProjectId = fr.ProjectId",
            "@TemporalHoldKey", "AS TemporalConclusionHold", "TOP (@Limit)", "@CurFrid" })
            Assert.Contains(predicate, sql);
    }
}
