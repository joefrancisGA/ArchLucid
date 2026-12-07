using FluentAssertions;

namespace ArchLucid.Host.Core.Tests.DataConsistency;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class DataConsistencyOrphanGraphAutoRemediationAuditTests
{
    [Fact]
    public void Graph_auto_remediation_couples_soft_delete_to_durable_audit_unit_of_work()
    {
        string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        string path = Path.Combine(
            repoRoot,
            "ArchLucid.Host.Core",
            "DataConsistency",
            "DataConsistencyOrphanProbeExecutor.Remediation.cs");
        string source = File.ReadAllText(path);

        source.Should().Contain("BeginTransactionAsync");
        source.Should().Contain("DapperArchLucidUnitOfWork");
        source.Should().Contain("LogAsync");
        source.Should().Contain("unitOfWork");
        source.Should().Contain("RollbackAsync");
        source.Should().Contain("CommitAsync");
    }
}