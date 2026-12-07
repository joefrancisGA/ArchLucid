using ArchLucid.Host.Core.DataConsistency;

using FluentAssertions;

namespace ArchLucid.Host.Core.Tests.DataConsistency;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class DataConsistencyOrphanGraphRemediationSqlTests
{
    [Fact]
    public void SoftDeleteOrphanGraphSnapshots_sql_removes_edges_in_same_batch_as_snapshot_soft_delete()
    {
        string sql = DataConsistencyOrphanRemediationSql.SoftDeleteOrphanGraphSnapshotsWithOutput;

        sql.Should().Contain("DELETE e");
        sql.Should().Contain("dbo.GraphSnapshotEdges");
        sql.Should().Contain("SET g.IsDeleted = 1");
    }
}