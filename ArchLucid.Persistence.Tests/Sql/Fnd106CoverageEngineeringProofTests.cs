using System.Text.Json;

using ArchLucid.Core.Analysis;
using ArchLucid.Core.Integration;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.IntegrationOutbox;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests.Sql;

[Collection(nameof(SqlServerDisposablePersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
[Trait("Category", SqlServerDisposablePersistenceFixture.Category)]
public sealed class Fnd106CoverageEngineeringProofTests(SqlServerDisposablePersistenceFixture fixture)
{
    private static readonly DateTime Start = new(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);
    private static readonly CancellationToken Ct = CancellationToken.None;
    private const string Owner = "jwt:fnd106-proof-owner";
    private const string Reviewer = "jwt:fnd106-proof-reviewer";
    private const string Dimension = "data-protection";

    [SkippableFact]
    public async Task Migration_442_same_gap_concurrency_and_scope_preserve_one_case_and_outbox_alert()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
        var (factory, repository) = CreateRepository();
        await using SqlConnection connection = await factory.CreateOpenConnectionAsync(Ct);

        // Only this fixture's randomly named catalog is used. Exercise the exact upgrade script
        // starting from the 442-before shape, without mutating the DbUp journal or other migrations.
        const string countTables = """
            SELECT COUNT(*) FROM sys.tables WHERE schema_id = SCHEMA_ID(N'dbo')
            AND name IN (N'CoverageEngineeringCases', N'CoverageEngineeringImpacts', N'CoverageEngineeringReviews');
            """;
        Assert.Equal(3, await connection.ExecuteScalarAsync<int>(new CommandDefinition(countTables, cancellationToken: Ct)));
        string workspace = Environment.GetEnvironmentVariable("GITHUB_WORKSPACE")
            ?? throw new InvalidOperationException("The isolated proof needs its pinned checkout.");
        string rollback = await File.ReadAllTextAsync(Path.Combine(workspace, "ArchLucid.Persistence", "Migrations", "Rollback",
            "R442_CoverageEngineering.sql"), Ct);
        string rollbackBatch = Assert.Single(SqlBatches(rollback));
        await connection.ExecuteAsync(new CommandDefinition(rollbackBatch, cancellationToken: Ct));
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>(new CommandDefinition(countTables, cancellationToken: Ct)));

        var assembly = typeof(DapperCoverageEngineeringRepository).Assembly;
        string migrationName = Assert.Single(assembly.GetManifestResourceNames(),
            name => name.EndsWith(".442_CoverageEngineering.sql", StringComparison.Ordinal));
        await using Stream script = assembly.GetManifestResourceStream(migrationName)
            ?? throw new InvalidOperationException("Migration 442 is not embedded.");
        using StreamReader reader = new(script);
        string migration = await reader.ReadToEndAsync(Ct);
        string[] batches = SqlBatches(migration);
        Assert.Equal(3, batches.Length);
        foreach (string batch in batches)
            await connection.ExecuteAsync(new CommandDefinition(batch, cancellationToken: Ct));
        Assert.Equal(3, await connection.ExecuteScalarAsync<int>(new CommandDefinition(countTables, cancellationToken: Ct)));

        ProjectScopeKey scope = NewScope();
        ProjectScopeKey otherProject = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, Guid.NewGuid());
        CoverageEngineeringSignal gap = Signal(new string('a', 64), CoverageEngineeringSignalPolicy.Unsupported, 3,
            Guid.NewGuid(), Guid.NewGuid(), Start);
        TaskCompletionSource start = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Task[] observations = Enumerable.Range(0, 6).Select(async _ =>
        {
            await start.Task.WaitAsync(Ct);
            await repository.ObserveAsync(scope, gap, Ct);
        }).ToArray();
        start.SetResult();
        await Task.WhenAll(observations);
        await repository.ObserveAsync(scope, gap, Ct);

        CoverageEngineeringCase item = Assert.Single(await repository.ListCasesAsync(scope, Ct));
        Assert.Equal("open", item.Status);
        Assert.Equal(gap.AssessmentId, Assert.Single(await repository.ListImpactsAsync(scope, item.CaseId, Ct)).AssessmentId);
        Assert.Equal(new CoverageEngineeringMetrics(1, 0, 1, 0), await repository.GetMetricsAsync(scope, Ct));

        const string readAlerts = """
            SELECT PayloadUtf8 FROM dbo.IntegrationEventOutbox
            WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId AND EventType = @EventType;
            """;
        byte[] alert = Assert.Single(await connection.QueryAsync<byte[]>(new CommandDefinition(readAlerts, new
        {
            scope.TenantId, scope.WorkspaceId, scope.ProjectId, EventType = IntegrationEventTypes.CoverageEngineeringEscalatedV1
        }, cancellationToken: Ct)));
        using JsonDocument notification = JsonDocument.Parse(alert);
        var payload = notification.RootElement;
        Assert.Equal(new[] { "caseId", "schemaVersion", "severity" },
            payload.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal).ToArray());
        Assert.Equal(1, payload.GetProperty("schemaVersion").GetInt32());
        Assert.Equal(item.CaseId, payload.GetProperty("caseId").GetGuid());
        Assert.Equal(item.Severity, payload.GetProperty("severity").GetInt32());

        Assert.Empty(await repository.ListCasesAsync(otherProject, Ct));
        Assert.Empty(await repository.ListImpactsAsync(otherProject, item.CaseId, Ct));
        Assert.Equal(new CoverageEngineeringMetrics(0, 0, 0, 0), await repository.GetMetricsAsync(otherProject, Ct));
        var assign = new CoverageEngineeringReview(Owner, "assign", null, null, "Synthetic assignment for closeout.");
        Assert.False(await repository.ReviewAsync(otherProject, item.CaseId, Owner, assign, Start.AddMinutes(1), Ct));
        Assert.True(await repository.ReviewAsync(scope, item.CaseId, Owner, assign, Start.AddMinutes(1), Ct));
        Assert.Equal(Owner, Assert.Single(await repository.ListCasesAsync(scope, Ct)).OwnerId);
    }

    [SkippableFact]
    public async Task Independent_support_review_and_original_evidence_revalidation_round_trip()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
        var (factory, repository) = CreateRepository();
        ProjectScopeKey scope = NewScope();
        const string assigned = "Synthetic owner claim.";
        const string rationale = "Independent review of a sanitized synthetic fixture.";
        string subject = new('b', 64);
        Guid original = Guid.NewGuid();
        var baseline = Signal(subject, CoverageEngineeringSignalPolicy.Evaluated, 3, Guid.NewGuid(), Guid.NewGuid(), Start);
        var gap = Signal(subject, CoverageEngineeringSignalPolicy.Degraded, 3, Guid.NewGuid(), original, Start.AddMinutes(1));
        await repository.ObserveAsync(scope, baseline, Ct);
        Assert.Empty(await repository.ListCasesAsync(scope, Ct));
        await repository.ObserveAsync(scope, gap, Ct);
        CoverageEngineeringCase item = Assert.Single(await repository.ListCasesAsync(scope, Ct));
        Assert.True(await repository.ReviewAsync(scope, item.CaseId, Owner,
            new CoverageEngineeringReview(Owner, "assign", null, null, assigned), Start.AddMinutes(2), Ct));

        var proof = Signal(subject, CoverageEngineeringSignalPolicy.Evaluated, 4, Guid.NewGuid(), Guid.NewGuid(), Start.AddMinutes(3));
        var review = new CoverageEngineeringReview(null, "support_verified", new string('c', 64), proof.AssessmentId, rationale);
        Assert.False(await repository.ReviewAsync(scope, item.CaseId, Reviewer, review, Start.AddMinutes(4), Ct));
        await repository.ObserveAsync(scope, proof, Ct);
        Assert.False(await repository.ReviewAsync(scope, item.CaseId, Owner, review, Start.AddMinutes(4), Ct));
        Assert.False(await repository.ReviewAsync(scope, item.CaseId, Reviewer,
            review with { FixtureDigest = "invalid" }, Start.AddMinutes(4), Ct));
        Assert.False(await repository.ReviewAsync(scope, item.CaseId, Reviewer,
            review with { ProofAssessmentId = gap.AssessmentId }, Start.AddMinutes(4), Ct));
        Assert.False(await repository.ReviewAsync(scope, item.CaseId, Reviewer,
            review with { Rationale = " " }, Start.AddMinutes(4), Ct));
        Assert.True(await repository.ReviewAsync(scope, item.CaseId, Reviewer, review, Start.AddMinutes(4), Ct));
        Assert.Equal(new CoverageEngineeringMetrics(0, 1, 1, 0), await repository.GetMetricsAsync(scope, Ct));

        // An otherwise eligible newer current capture is not the original evidence.
        await repository.ObserveAsync(scope, proof with
        {
            AssessmentId = Guid.NewGuid(), EvidenceArtifactId = Guid.NewGuid(), ObservedUtc = Start.AddMinutes(5)
        }, Ct);
        CoverageEngineeringImpact pending = Assert.Single(await repository.ListImpactsAsync(scope, item.CaseId, Ct));
        Assert.Null(pending.RevalidatedByAssessmentId);
        Assert.Equal(original, pending.EvidenceArtifactId);

        var pinnedRerun = proof with
        {
            AssessmentId = Guid.NewGuid(), EvidenceArtifactId = original, ObservedUtc = Start.AddMinutes(6)
        };
        await repository.ObserveAsync(scope, pinnedRerun, Ct);
        var revalidated = Assert.Single(await repository.ListImpactsAsync(scope, item.CaseId, Ct));
        Assert.Equal(gap.AssessmentId, revalidated.AssessmentId);
        Assert.Equal(original, revalidated.EvidenceArtifactId);
        Assert.Equal(gap.ObservedUtc, revalidated.ObservedUtc);
        Assert.Equal(pinnedRerun.AssessmentId, revalidated.RevalidatedByAssessmentId);
        Assert.Equal(new CoverageEngineeringMetrics(0, 1, 0, 1), await repository.GetMetricsAsync(scope, Ct));

        await repository.ObserveAsync(scope, gap with
        {
            AssessmentId = Guid.NewGuid(), EngineRevision = 4, ObservedUtc = Start.AddMinutes(7)
        }, Ct);
        Assert.Equal("open", Assert.Single(await repository.ListCasesAsync(scope, Ct)).Status);
        Assert.Equal(new CoverageEngineeringMetrics(1, 0, 1, 1), await repository.GetMetricsAsync(scope, Ct));

        await using SqlConnection connection = await factory.CreateOpenConnectionAsync(Ct);
        const string history = """
            SELECT Rationale FROM dbo.CoverageEngineeringReviews
            WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId AND CaseId = @CaseId
            ORDER BY RecordedUtc;
            """;
        var entries = await connection.QueryAsync<string>(new CommandDefinition(history,
            new { scope.TenantId, scope.WorkspaceId, scope.ProjectId, item.CaseId }, cancellationToken: Ct));
        Assert.Equal(new[] { assigned, rationale }, entries.ToArray());
    }

    // GO is a client-side delimiter, not a T-SQL command. Pad the script to support a final
    // standalone GO even if the checkout has no trailing newline.
    private static string[] SqlBatches(string script) =>
        ("\n" + script.Replace("\r\n", "\n", StringComparison.Ordinal) + "\n")
        .Split("\nGO\n", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    private (SqlConnectionFactory Factory, DapperCoverageEngineeringRepository Repository) CreateRepository()
    {
        SqlConnectionFactory factory = new(fixture.ConnectionString);
        return (factory, new DapperCoverageEngineeringRepository(factory, new DapperIntegrationEventOutboxRepository(factory)));
    }

    private static ProjectScopeKey NewScope() => ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    private static CoverageEngineeringSignal Signal(string subject, string observation, int revision, Guid assessment,
        Guid evidence, DateTime at) => new(subject, "authority", "microsoft.storage/storageaccounts", Dimension,
            observation == CoverageEngineeringSignalPolicy.Evaluated ? Dimension : null, observation, revision,
            "synthetic", assessment, evidence, at);
}
