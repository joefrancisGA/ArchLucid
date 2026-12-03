using System.Text.Json.Nodes;

using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Models;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Repositories;
using ArchLucid.Persistence.Serialization;
using ArchLucid.Persistence.Tests.Support;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests.Findings;

[Collection(nameof(SqlServerDisposablePersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
[Trait("Category", SqlServerDisposablePersistenceFixture.Category)]
public sealed class FindingsSnapshotCoverageProjectionSqlIntegrationTests(SqlServerDisposablePersistenceFixture fixture)
{
    [SkippableTheory]
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(null, true)]
    [InlineData(null, false)]
    public async Task Reads_resource_coverage_flag_without_rewriting_snapshot(bool? storedFlag, bool hasRelationalFinding)
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        CancellationToken ct = CancellationToken.None;
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Guid runId = Guid.NewGuid();
        Guid contextId = Guid.NewGuid();
        Guid graphId = Guid.NewGuid();
        Guid findingsId = Guid.NewGuid();
        DateTime createdUtc = TimeProvider.System.UtcNowDateTime();
        SqlConnectionFactory factory = new(fixture.ConnectionString);
        await using SqlConnection connection = await factory.CreateOpenConnectionAsync(ct);

        await AuthorityRunChainTestSeed.SeedRunAndContextOnlyAsync(
            connection, scope.TenantId, scope.WorkspaceId, scope.ProjectId, runId, contextId, "fnd104-proof", ct);
        await AuthorityRunChainTestSeed.InsertGraphSnapshotHeaderAsync(
            connection, scope.TenantId, scope.WorkspaceId, scope.ProjectId, graphId, contextId, runId,
            createdUtc, "[]", "[]", "[]", ct);

        JsonObject legacySnapshot = JsonNode.Parse(JsonEntitySerializer.Serialize(new FindingsSnapshot
        {
            FindingsSnapshotId = findingsId,
            RunId = runId,
            ContextSnapshotId = contextId,
            GraphSnapshotId = graphId,
            CreatedUtc = createdUtc,
            SchemaVersion = 1,
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete
        }))!.AsObject();
        const string field = "resourceAnalysisCoverageIncomplete";
        if (storedFlag is bool value)
            legacySnapshot[field] = value;
        else
            legacySnapshot.Remove(field);

        string findingsJson = legacySnapshot.ToJsonString();
        const string insert = """
                              INSERT INTO dbo.FindingsSnapshots
                              (
                                  FindingsSnapshotId, RunId, ContextSnapshotId, GraphSnapshotId,
                                  TenantId, WorkspaceId, ProjectId, CreatedUtc,
                                  SchemaVersion, GenerationStatus, FindingsJson
                              )
                              VALUES
                              (
                                  @FindingsSnapshotId, @RunId, @ContextSnapshotId, @GraphSnapshotId,
                                  @TenantId, @WorkspaceId, @ProjectId, @CreatedUtc,
                                  1, N'Complete', @FindingsJson
                              );
                              """;
        await connection.ExecuteAsync(new CommandDefinition(insert, new
        {
            FindingsSnapshotId = findingsId,
            RunId = runId,
            ContextSnapshotId = contextId,
            GraphSnapshotId = graphId,
            scope.TenantId,
            scope.WorkspaceId,
            scope.ProjectId,
            CreatedUtc = createdUtc,
            FindingsJson = findingsJson
        }, cancellationToken: ct));

        if (hasRelationalFinding)
        {
            await connection.ExecuteAsync(new CommandDefinition(RelationalScopeChildInsertSql.FindingRecordFromSnapshot, new
            {
                FindingRecordId = Guid.NewGuid(),
                FindingsSnapshotId = findingsId,
                SortOrder = 0,
                FindingId = "fnd104-proof-finding",
                FindingSchemaVersion = 1,
                FindingType = "InfoFinding",
                Category = "Test",
                EngineType = "Fnd104Proof",
                Severity = nameof(FindingSeverity.Info),
                Title = "Coverage proof",
                Rationale = "Exercises the relational projection",
                PayloadType = (string?)null,
                PayloadJson = (string?)null
            }, cancellationToken: ct));
        }

        SqlFindingsSnapshotRepository repository =
            new(factory, new TestReadOnlyDbConnectionFactory(factory), new FixedPersistenceScopeContextProvider(scope));
        FindingsSnapshot? full = await repository.GetByIdAsync(scope, findingsId, ct);
        FindingsSnapshot? light = await repository.GetCoverageProjectionByIdAsync(scope, findingsId, ct);

        full.Should().NotBeNull();
        light.Should().NotBeNull();
        full!.FindingsSnapshotId.Should().Be(findingsId);
        light!.FindingsSnapshotId.Should().Be(findingsId);
        full.Findings.Should().HaveCount(hasRelationalFinding ? 1 : 0);
        light.Findings.Should().HaveCount(hasRelationalFinding ? 1 : 0);
        full.ResourceAnalysisCoverageIncomplete.Should().Be(storedFlag == true);
        light.ResourceAnalysisCoverageIncomplete.Should().Be(storedFlag == true);

        string afterReads = await connection.QuerySingleAsync<string>(new CommandDefinition(
            "SELECT FindingsJson FROM dbo.FindingsSnapshots WHERE FindingsSnapshotId = @findingsId;",
            new { findingsId }, cancellationToken: ct));
        afterReads.Should().Be(findingsJson, "neither read may rewrite the snapshot or backfill the legacy flag");
    }
}
