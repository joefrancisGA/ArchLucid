using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Pilots;
using ArchLucid.Persistence.Tests.Support;

using Dapper;

using FluentAssertions;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests.Pilots;

[Collection(nameof(SqlServerPersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
public sealed class DapperPilotScorecardMetricsReaderSqlIntegrationTests(SqlServerPersistenceFixture fixture)
{
    [SkippableFact]
    public async Task GetAsync_averages_elapsed_minutes_without_counting_minute_boundaries()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        ScopeContext scope = IsolatedPersistenceTestScope.New();
        SqlConnectionFactory primary = new(fixture.ConnectionString);
        await using SqlConnection connection = await primary.CreateOpenConnectionAsync(CancellationToken.None);

        DateTime minute = new(2026, 8, 26, 12, 0, 0, DateTimeKind.Utc);
        await SeedManifestAsync(connection, scope, minute.AddSeconds(59), minute.AddSeconds(61));
        await SeedManifestAsync(connection, scope, minute.AddSeconds(5), minute.AddSeconds(35));

        DapperPilotScorecardMetricsReader reader = new(new TestReadOnlyDbConnectionFactory(primary));
        PilotScorecardTenantMetrics metrics = await reader.GetAsync(scope.TenantId, CancellationToken.None);

        metrics.TotalManifestsCreated.Should().Be(2);
        metrics.AverageTimeToManifestMinutes.Should().NotBeNull();
        metrics.AverageTimeToManifestMinutes!.Value.Should().BeApproximately(16.0 / 60, 0.000001);
    }

    private static async Task SeedManifestAsync(
        SqlConnection connection,
        ScopeContext scope,
        DateTime runCreatedUtc,
        DateTime manifestCreatedUtc)
    {
        Guid runId = Guid.NewGuid();
        Guid contextId = Guid.NewGuid();
        Guid graphId = Guid.NewGuid();
        Guid findingsId = Guid.NewGuid();
        Guid traceId = Guid.NewGuid();

        await AuthorityRunChainTestSeed.SeedFullChainAsync(
            connection,
            scope.TenantId,
            scope.WorkspaceId,
            scope.ProjectId,
            runId,
            contextId,
            graphId,
            findingsId,
            traceId,
            "pilot-scorecard-cycle-time",
            CancellationToken.None);

        const string sql = """
                           UPDATE dbo.Runs SET CreatedUtc = @RunCreatedUtc WHERE RunId = @RunId;

                           INSERT INTO dbo.GoldenManifests
                           (
                               TenantId, WorkspaceId, ProjectId,
                               ManifestId, RunId, ContextSnapshotId, GraphSnapshotId, FindingsSnapshotId, DecisionTraceId,
                               CreatedUtc, ManifestHash, RuleSetId, RuleSetVersion, RuleSetHash,
                               MetadataJson, RequirementsJson, TopologyJson, SecurityJson, ComplianceJson, CostJson,
                               ConstraintsJson, UnresolvedIssuesJson, DecisionsJson, AssumptionsJson,
                               WarningsJson, ProvenanceJson
                           )
                           VALUES
                           (
                               @TenantId, @WorkspaceId, @ProjectId,
                               @ManifestId, @RunId, @ContextId, @GraphId, @FindingsId, @TraceId,
                               @ManifestCreatedUtc, N'h', N'r', N'1', N'rh',
                               N'{}', N'{}', N'{}', N'{}', N'{}', N'{}',
                               N'{}', N'{}', N'[]', N'[]', N'[]', N'{}'
                           );
                           """;

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                ManifestId = Guid.NewGuid(),
                RunId = runId,
                ContextId = contextId,
                GraphId = graphId,
                FindingsId = findingsId,
                TraceId = traceId,
                RunCreatedUtc = runCreatedUtc,
                ManifestCreatedUtc = manifestCreatedUtc,
            },
            cancellationToken: CancellationToken.None));
    }
}
