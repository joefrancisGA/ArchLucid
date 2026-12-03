using System.Text.Json;
using System.Text.Json.Nodes;

using ArchLucid.Contracts.Analysis;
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
    [InlineData(true, false)]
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

        ResourceAnalysisCoverageDetail? expectedCoverage = storedFlag == true ? CreateUnsupportedCoverage() : null;
        if (expectedCoverage is not null)
            legacySnapshot["resourceCoverage"] = JsonSerializer.SerializeToNode(expectedCoverage, JsonSerializerOptions.Web);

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
        full.ResourceCoverage.Should().BeEquivalentTo(expectedCoverage);
        light.ResourceCoverage.Should().BeEquivalentTo(expectedCoverage);

        string afterReads = await connection.QuerySingleAsync<string>(new CommandDefinition(
            "SELECT FindingsJson FROM dbo.FindingsSnapshots WHERE FindingsSnapshotId = @findingsId;",
            new { findingsId }, cancellationToken: ct));
        afterReads.Should().Be(findingsJson, "neither read may rewrite the snapshot or backfill the legacy flag");
    }

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Save_round_trips_resource_coverage_flag_and_detail_through_both_projections(bool hasFindings)
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        CancellationToken ct = CancellationToken.None;
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        SqlConnectionFactory factory = new(fixture.ConnectionString);
        await using SqlConnection connection = await factory.CreateOpenConnectionAsync(ct);
        var coverage = CreateUnsupportedCoverage();
        FindingsSnapshot snapshot = new()
        {
            FindingsSnapshotId = Guid.NewGuid(),
            RunId = Guid.NewGuid(),
            ContextSnapshotId = Guid.NewGuid(),
            GraphSnapshotId = Guid.NewGuid(),
            CreatedUtc = TimeProvider.System.UtcNowDateTime(),
            SchemaVersion = 1,
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
            ResourceAnalysisCoverageIncomplete = true,
            ResourceCoverage = coverage,
            Findings = hasFindings
                ? [new Finding
                {
                    FindingId = "fnd105-round-trip",
                    FindingType = "InfoFinding",
                    Category = "Test",
                    EngineType = "Fnd105Proof",
                    Severity = FindingSeverity.Info,
                    Title = "A verified finding",
                    Rationale = "Exercises the relational projection"
                }]
                : []
        };

        await AuthorityRunChainTestSeed.SeedRunAndContextOnlyAsync(
            connection, scope.TenantId, scope.WorkspaceId, scope.ProjectId, snapshot.RunId,
            snapshot.ContextSnapshotId, "fnd105-round-trip", ct);
        await AuthorityRunChainTestSeed.InsertGraphSnapshotHeaderAsync(
            connection, scope.TenantId, scope.WorkspaceId, scope.ProjectId, snapshot.GraphSnapshotId,
            snapshot.ContextSnapshotId, snapshot.RunId, snapshot.CreatedUtc, "[]", "[]", "[]", ct);

        SqlFindingsSnapshotRepository repository =
            new(factory, new TestReadOnlyDbConnectionFactory(factory), new FixedPersistenceScopeContextProvider(scope));
        await repository.SaveAsync(snapshot, ct);

        const string readHeader = "SELECT FindingsJson FROM dbo.FindingsSnapshots WHERE FindingsSnapshotId = @FindingsSnapshotId;";
        string storedJson = await connection.QuerySingleAsync<string>(new CommandDefinition(
            readHeader, new { snapshot.FindingsSnapshotId }, cancellationToken: ct));
        int relationalRows = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM dbo.FindingRecords WHERE FindingsSnapshotId = @FindingsSnapshotId;",
            new { snapshot.FindingsSnapshotId }, cancellationToken: ct));
        relationalRows.Should().Be(hasFindings ? 1 : 0, "the test must exercise the intended read path");

        FindingsSnapshot? full = await repository.GetByIdAsync(scope, snapshot.FindingsSnapshotId, ct);
        FindingsSnapshot? light = await repository.GetCoverageProjectionByIdAsync(scope, snapshot.FindingsSnapshotId, ct);
        foreach (FindingsSnapshot? read in new[] { full, light })
        {
            read.Should().NotBeNull();
            read!.FindingsSnapshotId.Should().Be(snapshot.FindingsSnapshotId);
            read.Findings.Should().HaveCount(hasFindings ? 1 : 0);
            if (hasFindings)
                read.Findings[0].FindingId.Should().Be("fnd105-round-trip");
            read.ResourceAnalysisCoverageIncomplete.Should().BeTrue();
            read.ResourceCoverage.Should().BeEquivalentTo(coverage);
        }

        ScopeContext otherProject = new() { TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = Guid.NewGuid() };
        (await repository.GetByIdAsync(otherProject, snapshot.FindingsSnapshotId, ct)).Should().BeNull();
        (await repository.GetCoverageProjectionByIdAsync(otherProject, snapshot.FindingsSnapshotId, ct)).Should().BeNull();
        string afterReads = await connection.QuerySingleAsync<string>(new CommandDefinition(
            readHeader, new { snapshot.FindingsSnapshotId }, cancellationToken: ct));
        afterReads.Should().Be(storedJson, "the reads must not rewrite the persisted entity JSON");
    }

    private static ResourceAnalysisCoverageDetail CreateUnsupportedCoverage() =>
        new(1, "incomplete", Guid.NewGuid(), new Dictionary<string, int> { ["unsupported"] = 1 }, 0,
            [new("/proof/resource", "unknown", "Microsoft.New/preview", null, "unsupported",
                "capabilityUnsupported", null, null, null)]);
}
