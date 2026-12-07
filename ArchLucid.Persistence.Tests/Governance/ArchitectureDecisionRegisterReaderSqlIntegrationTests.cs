using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Manifest.Sections;
using ArchLucid.Decisioning.Models;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Governance;
using ArchLucid.Persistence.Serialization;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Tests.Support;

using Dapper;

using FluentAssertions;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests.Governance;

/// <summary>
///     SQL integration coverage for <see cref="ArchitectureDecisionRegisterReader.ListAsync" /> filter ordering.
/// </summary>
[Collection(nameof(SqlServerPersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
public sealed class ArchitectureDecisionRegisterReaderSqlIntegrationTests(SqlServerPersistenceFixture fixture)
{
    private readonly ScopeContext _testScope = IsolatedPersistenceTestScope.New();
    private Guid TenantId => _testScope.TenantId;
    private Guid WorkspaceId => _testScope.WorkspaceId;
    private Guid ProjectId => _testScope.ProjectId;

    [SkippableFact]
    public async Task ListAsync_applies_category_filter_before_top_limit()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        SqlConnectionFactory factory = new(fixture.ConnectionString);
        await using SqlConnection connection = await factory.CreateOpenConnectionAsync(CancellationToken.None);

        // A run can have only one active manifest. Seed separate valid authority
        // chains so the ordering/filtering assertion exercises three rows.
        await SeedManifestForDecisionAsync(
            connection,
            Guid.NewGuid(),
            new DateTime(2026, 8, 26, 12, 0, 0, DateTimeKind.Utc),
            "Cost",
            "cost-newest");

        await SeedManifestForDecisionAsync(
            connection,
            Guid.NewGuid(),
            new DateTime(2026, 8, 25, 12, 0, 0, DateTimeKind.Utc),
            "Cost",
            "cost-middle");

        await SeedManifestForDecisionAsync(
            connection,
            Guid.NewGuid(),
            new DateTime(2026, 8, 24, 12, 0, 0, DateTimeKind.Utc),
            "Security",
            "security-oldest");

        ArchitectureDecisionRegisterReader reader = new(factory);

        IReadOnlyList<ArchitectureDecisionRegisterEntry> decisions = await reader.ListAsync(
            TenantId,
            WorkspaceId,
            ProjectId,
            maxRows: 2,
            new ArchitectureDecisionRegisterQueryOptions { Category = "Security" },
            CancellationToken.None);

        decisions.Should().ContainSingle();
        decisions[0].DecisionId.Should().Be("security-oldest");
        decisions[0].Category.Should().Be("Security");
    }

    [SkippableFact]
    public async Task ListAsync_breaks_timestamp_and_sort_position_ties_at_the_limit()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        SqlConnectionFactory factory = new(fixture.ConnectionString);
        await using SqlConnection connection = await factory.CreateOpenConnectionAsync(CancellationToken.None);
        DateTime tiedUtc = new(2026, 8, 26, 12, 0, 0, DateTimeKind.Utc);
        byte[] manifestIdBytes = Guid.NewGuid().ToByteArray();
        manifestIdBytes[^1] = 1;
        Guid lowerManifestId = new(manifestIdBytes);
        manifestIdBytes[^1] = 2;
        Guid higherManifestId = new(manifestIdBytes);

        await SeedManifestForDecisionAsync(
            connection, lowerManifestId, tiedUtc, "Security", "tied-lower");
        await SeedManifestForDecisionAsync(
            connection, higherManifestId, tiedUtc, "Security", "tied-higher");
        await SeedManifestForDecisionAsync(
            connection, Guid.NewGuid(), tiedUtc.AddMinutes(1), "Security", "newest");

        ArchitectureDecisionRegisterReader reader = new(factory);
        IReadOnlyList<ArchitectureDecisionRegisterEntry> decisions = await reader.ListAsync(
            TenantId,
            WorkspaceId,
            ProjectId,
            maxRows: 2,
            new ArchitectureDecisionRegisterQueryOptions { Category = "Security" },
            CancellationToken.None);

        decisions.Select(decision => decision.DecisionId).Should().Equal("newest", "tied-higher");
    }

    private async Task SeedManifestForDecisionAsync(
        SqlConnection connection,
        Guid manifestId,
        DateTime createdUtc,
        string category,
        string decisionId)
    {
        Guid runId = Guid.NewGuid();
        Guid contextId = Guid.NewGuid();
        Guid graphId = Guid.NewGuid();
        Guid findingsId = Guid.NewGuid();
        Guid traceId = Guid.NewGuid();

        await AuthorityRunChainTestSeed.SeedFullChainAsync(
            connection,
            TenantId,
            WorkspaceId,
            ProjectId,
            runId,
            contextId,
            graphId,
            findingsId,
            traceId,
            "decision-register-filter-order",
            CancellationToken.None);

        await InsertManifestWithDecisionAsync(
            connection,
            runId,
            contextId,
            graphId,
            findingsId,
            traceId,
            manifestId,
            createdUtc,
            category,
            decisionId);
    }

    private async Task InsertManifestWithDecisionAsync(
        SqlConnection connection,
        Guid runId,
        Guid contextId,
        Guid graphId,
        Guid findingsId,
        Guid traceId,
        Guid manifestId,
        DateTime createdUtc,
        string category,
        string decisionId)
    {
        const string insertManifest = """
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
                                          @ManifestId, @RunId, @ContextSnapshotId, @GraphSnapshotId, @FindingsSnapshotId, @DecisionTraceId,
                                          @CreatedUtc, @ManifestHash, @RuleSetId, @RuleSetVersion, @RuleSetHash,
                                          @MetadataJson, @RequirementsJson, @TopologyJson, @SecurityJson, @ComplianceJson, @CostJson,
                                          @ConstraintsJson, @UnresolvedIssuesJson, @DecisionsJson, @AssumptionsJson,
                                          @WarningsJson, @ProvenanceJson
                                      );
                                      """;

        await connection.ExecuteAsync(
            new CommandDefinition(
                insertManifest,
                new
                {
                    TenantId,
                    WorkspaceId,
                    ProjectId,
                    ManifestId = manifestId,
                    RunId = runId,
                    ContextSnapshotId = contextId,
                    GraphSnapshotId = graphId,
                    FindingsSnapshotId = findingsId,
                    DecisionTraceId = traceId,
                    CreatedUtc = createdUtc,
                    ManifestHash = "h",
                    RuleSetId = "r",
                    RuleSetVersion = "1",
                    RuleSetHash = "rh",
                    MetadataJson = JsonEntitySerializer.Serialize(new ManifestMetadata()),
                    RequirementsJson = JsonEntitySerializer.Serialize(new RequirementsCoverageSection()),
                    TopologyJson = JsonEntitySerializer.Serialize(new TopologySection()),
                    SecurityJson = JsonEntitySerializer.Serialize(new SecuritySection()),
                    ComplianceJson = JsonEntitySerializer.Serialize(new ComplianceSection()),
                    CostJson = JsonEntitySerializer.Serialize(new CostSection()),
                    ConstraintsJson = JsonEntitySerializer.Serialize(new ConstraintSection()),
                    UnresolvedIssuesJson = JsonEntitySerializer.Serialize(new UnresolvedIssuesSection()),
                    DecisionsJson = JsonEntitySerializer.Serialize(Array.Empty<ResolvedArchitectureDecision>()),
                    AssumptionsJson = JsonEntitySerializer.Serialize(Array.Empty<string>()),
                    WarningsJson = JsonEntitySerializer.Serialize(Array.Empty<string>()),
                    ProvenanceJson = JsonEntitySerializer.Serialize(new ManifestProvenance()),
                },
                cancellationToken: CancellationToken.None));

        await connection.ExecuteAsync(
            new CommandDefinition(
                RelationalScopeChildInsertSql.GoldenManifestDecisionFromManifest,
                new
                {
                    ManifestId = manifestId,
                    SortOrder = 0,
                    DecisionId = decisionId,
                    Category = category,
                    Title = "title",
                    SelectedOption = "option",
                    Rationale = "rationale",
                    RawDecisionJson = (string?)null,
                },
                cancellationToken: CancellationToken.None));
    }
}
