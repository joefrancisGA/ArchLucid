using System.Data;
using System.Data.Common;
using System.Globalization;

using ArchLucid.Contracts.Governance;
using ArchLucid.Contracts.Governance.PolicyPacks;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Governance;
using ArchLucid.Persistence.Tests.Support;

using Dapper;

using Microsoft.Data.SqlClient;

using Moq;
using Moq.Protected;

namespace ArchLucid.Persistence.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class GovernanceScopedQueryCommandTests
{
    [Fact]
    public async Task DecisionRegister_BindsInclusiveDateBoundsAsDateTime2()
    {
        DateTimeOffset after = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.FromHours(-5)).AddTicks(3);
        DateTimeOffset before = after.AddTicks(4);
        DynamicParameters parameters = new();
        string filter = ArchitectureDecisionRegisterReader.AppendFilterParameters(
            new ArchitectureDecisionRegisterQueryOptions { RecordedAfterUtc = after, RecordedBeforeUtc = before },
            parameters);
        using CancellationTokenSource cancellation = new();

        await CaptureCommandAsync(
            new CommandDefinition("SELECT 1 FROM dbo.GoldenManifests AS m WHERE 1 = 1" + filter,
                parameters, cancellationToken: cancellation.Token),
            command =>
            {
                Assert.Contains("m.CreatedUtc >= @RecordedAfterUtc", command.CommandText, StringComparison.Ordinal);
                Assert.Contains("m.CreatedUtc <= @RecordedBeforeUtc", command.CommandText, StringComparison.Ordinal);
                Assert.Equal(DbType.DateTime2, command.Parameters["RecordedAfterUtc"].DbType);
                Assert.Equal(DbType.DateTime2, command.Parameters["RecordedBeforeUtc"].DbType);
                Assert.Equal(after.UtcDateTime, command.Parameters["RecordedAfterUtc"].Value);
                Assert.Equal(before.UtcDateTime, command.Parameters["RecordedBeforeUtc"].Value);
            });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RiskRegister_WaiverProjectionMatchesTheFindingsProject(bool filterToProject)
    {
        Guid tenant = Guid.NewGuid();
        Guid workspace = Guid.NewGuid();
        Guid? project = filterToProject ? Guid.NewGuid() : null;
        using CancellationTokenSource cancellation = new();
        CommandDefinition definition = ArchitectureRiskRegisterReader.BuildListCommand(
            tenant, workspace, project, 20, null, cancellation.Token);

        await CaptureCommandAsync(definition, command =>
        {
            Assert.Equal(tenant, command.Parameters["TenantId"].Value);
            Assert.Equal(workspace, command.Parameters["WorkspaceId"].Value);
            Assert.Equal(20, command.Parameters["MaxRows"].Value);
            Assert.Equal(filterToProject, command.CommandText.Contains("fr.ProjectId = @ProjectId", StringComparison.Ordinal));

            int from = command.CommandText.IndexOf("FROM dbo.RiskExceptions AS re", StringComparison.Ordinal);
            int end = command.CommandText.IndexOf("AS WaiverExpiresAtUtc", StringComparison.Ordinal);
            Assert.True(from >= 0 && end > from);
            string waiver = command.CommandText[from..end];
            Assert.Contains("re.TenantId = fr.TenantId", waiver, StringComparison.Ordinal);
            Assert.Contains("re.WorkspaceId = fr.WorkspaceId", waiver, StringComparison.Ordinal);
            Assert.Contains("re.ProjectId = fr.ProjectId", waiver, StringComparison.Ordinal);
            Assert.Contains("re.FindingId = fr.FindingId", waiver, StringComparison.Ordinal);
            Assert.Contains("re.Status = N'Active'", waiver, StringComparison.Ordinal);
        });
    }

    [Fact]
    public async Task PolicyAssignments_GovernanceScopeQueryDoesNotDropOlderRows()
    {
        Guid tenant = Guid.NewGuid();
        Guid workspace = Guid.NewGuid();
        Guid project = Guid.NewGuid();
        using CancellationTokenSource cancellation = new();

        await CaptureCommandAsync(
            DapperPolicyPackAssignmentRepository.BuildListByScopeCommand(tenant, workspace, project, cancellation.Token),
            command =>
            {
                Assert.DoesNotContain("SELECT TOP", command.CommandText, StringComparison.OrdinalIgnoreCase);
                Assert.Contains("ORDER BY AssignedUtc DESC, AssignmentId DESC", command.CommandText, StringComparison.Ordinal);
                Assert.Contains("ArchivedUtc IS NULL", command.CommandText, StringComparison.Ordinal);
                Assert.Contains("ScopeLevel = N'Tenant'", command.CommandText, StringComparison.Ordinal);
                Assert.Contains("ScopeLevel = N'Workspace' AND WorkspaceId = @WorkspaceId",
                    command.CommandText, StringComparison.Ordinal);
                Assert.Contains("ScopeLevel = N'Project' AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId",
                    command.CommandText, StringComparison.Ordinal);
                Assert.Equal(tenant, command.Parameters["TenantId"].Value);
                Assert.Equal(workspace, command.Parameters["WorkspaceId"].Value);
                Assert.Equal(project, command.Parameters["ProjectId"].Value);
            });
    }

    [Fact]
    public async Task PolicyPackMetadata_LoadByIds_applies_ambient_triple_scope_when_set()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        Guid packId = Guid.NewGuid();
        using CancellationTokenSource cancellation = new();

        Mock<DbConnection> connection = new();
        connection.SetupGet(c => c.State).Returns(ConnectionState.Open);
        connection.Protected().Setup<DbCommand>("CreateDbCommand").Returns(() =>
        {
            SqlCommand parameterFactory = new();
            Mock<DbCommand> command = new();
            command.SetupProperty(c => c.CommandText);
            command.Protected().SetupGet<DbParameterCollection>("DbParameterCollection").Returns(parameterFactory.Parameters);
            command.Protected().Setup<DbParameter>("CreateDbParameter").Returns(() => new SqlParameter());
            command.Protected().Setup<Task<DbDataReader>>(
                "ExecuteDbDataReaderAsync", ItExpr.IsAny<CommandBehavior>(),
                ItExpr.Is<CancellationToken>(token => token == cancellation.Token)).Returns(() =>
            {
                command.Object.CommandText.Should().Contain("TenantId = @ScopeTenantId");
                command.Object.CommandText.Should().Contain("WorkspaceId = @ScopeWorkspaceId");
                command.Object.CommandText.Should().Contain("ProjectId = @ScopeProjectId");

                using DataTable rows = new() { Locale = CultureInfo.InvariantCulture };
                rows.Columns.Add("PolicyPackId", typeof(Guid));
                rows.Rows.Add(packId);
                return Task.FromResult<DbDataReader>(rows.CreateDataReader());
            });
            return command.Object;
        });

        IReadOnlyList<PolicyPack> loaded = await DapperPolicyPackRepository.LoadByIdsAsync(
            connection.Object,
            [packId],
            scope,
            cancellation.Token);

        loaded.Should().ContainSingle(row => row.PolicyPackId == packId);
    }

    [Fact]
    public async Task PolicyPackMetadata_BindsBoundedDistinctIdsWithoutDroppingRows()
    {
        Guid[] ids = Enumerable.Range(0, 2101).Select(_ => Guid.NewGuid()).ToArray();
        Guid[] requested = [.. ids, ids[0]];
        List<Guid> observed = [];
        int queries = 0;
        using CancellationTokenSource cancellation = new();
        List<SqlCommand> parameterFactories = [];
        try
        {
            Mock<DbConnection> connection = new();
            connection.SetupGet(c => c.State).Returns(ConnectionState.Open);
            connection.Protected().Setup<DbCommand>("CreateDbCommand").Returns(() =>
            {
                SqlCommand parameterFactory = new();
                parameterFactories.Add(parameterFactory);
                Mock<DbCommand> command = new();
                command.SetupProperty(c => c.CommandText);
                command.Protected().SetupGet<DbParameterCollection>("DbParameterCollection").Returns(parameterFactory.Parameters);
                command.Protected().Setup<DbParameter>("CreateDbParameter").Returns(() => new SqlParameter());
                command.Protected().Setup<Task<DbDataReader>>(
                    "ExecuteDbDataReaderAsync", ItExpr.IsAny<CommandBehavior>(),
                    ItExpr.Is<CancellationToken>(token => token == cancellation.Token)).Returns(() =>
                {
                    queries++;
                    Assert.InRange(command.Object.Parameters.Count, 1, 500);
                    Assert.Contains("IsDeleted = 0", command.Object.CommandText, StringComparison.Ordinal);

                    using DataTable rows = new() { Locale = CultureInfo.InvariantCulture };
                    rows.Columns.Add("PolicyPackId", typeof(Guid));
                    foreach (DbParameter parameter in command.Object.Parameters)
                    {
                        Guid id = Assert.IsType<Guid>(parameter.Value);
                        observed.Add(id);
                        rows.Rows.Add(id);
                    }

                    return Task.FromResult<DbDataReader>(rows.CreateDataReader());
                });
                return command.Object;
            });

            var loaded = await DapperPolicyPackRepository.LoadByIdsAsync(
                connection.Object,
                requested,
                PersistenceIntegrationTestScope.Empty.GetCurrentScope(),
                cancellation.Token);
            Assert.Equal(5, queries);
            Assert.Equal(ids, observed);
            Assert.Equal(ids, loaded.Select(static row => row.PolicyPackId));
        }
        finally
        {
            foreach (SqlCommand parameterFactory in parameterFactories)
                parameterFactory.Dispose();
        }
    }

    private static async Task CaptureCommandAsync(CommandDefinition definition, Action<DbCommand> inspect)
    {
        using SqlCommand parameterFactory = new();
        Mock<DbCommand> command = new();
        command.SetupProperty(c => c.CommandText);
        command.Protected().SetupGet<DbParameterCollection>("DbParameterCollection").Returns(parameterFactory.Parameters);
        command.Protected().Setup<DbParameter>("CreateDbParameter").Returns(() => new SqlParameter());
        command.Setup(c => c.ExecuteNonQueryAsync(definition.CancellationToken)).Returns(() =>
        {
            inspect(command.Object);
            return Task.FromResult(1);
        });
        Mock<DbConnection> connection = new();
        connection.SetupGet(c => c.State).Returns(ConnectionState.Open);
        connection.Protected().Setup<DbCommand>("CreateDbCommand").Returns(command.Object);
        Assert.Equal(1, await connection.Object.ExecuteAsync(definition));
    }
}
