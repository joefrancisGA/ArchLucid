using System.Text.Json;

using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using Dapper;

namespace ArchLucid.Persistence.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SnapshotWriteAndAssociationQueryTests
{
    [Fact]
    public void InsertHeader_preserves_supplied_completeness_warnings()
    {
        const string warnings = """["inventory:collection-incomplete"]""";
        using CancellationTokenSource cancellation = new();

        CommandDefinition command = SqlAzureInventorySnapshotRepository.BuildInsertHeaderCommand(
            new AzureInventorySnapshotRecord { CompletenessWarningsJson = warnings },
            cancellation.Token);

        Assert.Contains("WarningCount, CompletenessWarningsJson, ErrorCount", command.CommandText, StringComparison.Ordinal);
        Assert.Contains("@WarningCount, @CompletenessWarningsJson, @ErrorCount", command.CommandText, StringComparison.Ordinal);
        Assert.Equal(warnings, ReadParameter(command, "CompletenessWarningsJson"));
        Assert.Equal(cancellation.Token, command.CancellationToken);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(12003L)]
    [InlineData(20007L)]
    public void InsertHeader_preserves_nullable_capture_parameter(long? ticks)
    {
        DateTime? captured = ticks.HasValue
            ? new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc).AddTicks(ticks.Value)
            : null;
        CommandDefinition command = SqlAzureInventorySnapshotRepository.BuildInsertHeaderCommand(
            new AzureInventorySnapshotRecord { CapturedUtc = captured }, CancellationToken.None);
        var parameters = Assert.IsType<DynamicParameters>(command.Parameters);
        Assert.Equal(captured, parameters.Get<DateTime?>("CapturedUtc"));
    }

    [Fact]
    public void Association_query_uses_one_typed_parameter_for_all_snapshot_ids()
    {
        Guid[] snapshots = Enumerable.Range(0, 2_150).Select(_ => Guid.NewGuid()).ToArray();
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid controlId = Guid.NewGuid();
        using CancellationTokenSource cancellation = new();

        CommandDefinition command = SqlVerifiedRemediationControlAssociationRepository.BuildListBySnapshotsCommand(
            scope, controlId, snapshots, cancellation.Token);

        Assert.Contains("OPENJSON(@VerificationSnapshotIdsJson) WITH (Id uniqueidentifier '$')", command.CommandText, StringComparison.Ordinal);
        string json = Assert.IsType<string>(ReadParameter(command, "VerificationSnapshotIdsJson"));
        Assert.Equal(snapshots, JsonSerializer.Deserialize<Guid[]>(json));
        Assert.Contains("TenantId = @TenantId", command.CommandText, StringComparison.Ordinal);
        Assert.Contains("WorkspaceId = @WorkspaceId", command.CommandText, StringComparison.Ordinal);
        Assert.Contains("ProjectId = @ProjectId", command.CommandText, StringComparison.Ordinal);
        Assert.Contains("ControlId = @ControlId", command.CommandText, StringComparison.Ordinal);
        Assert.Contains("ORDER BY UpdatedUtc DESC, AssociationId", command.CommandText, StringComparison.Ordinal);
        Assert.Equal(scope.TenantId, ReadParameter(command, "TenantId"));
        Assert.Equal(scope.WorkspaceId, ReadParameter(command, "WorkspaceId"));
        Assert.Equal(scope.ProjectId, ReadParameter(command, "ProjectId"));
        Assert.Equal(controlId, ReadParameter(command, "ControlId"));
        Assert.Equal(cancellation.Token, command.CancellationToken);
    }

    private static object? ReadParameter(CommandDefinition command, string name) =>
        command.Parameters is DynamicParameters parameters
            ? parameters.Get<object?>(name)
            : command.Parameters?.GetType().GetProperty(name)?.GetValue(command.Parameters);
}
