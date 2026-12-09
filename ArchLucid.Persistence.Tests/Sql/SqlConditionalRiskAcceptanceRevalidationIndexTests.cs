using System.Text.RegularExpressions;

using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.TestSupport;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests.Sql;

[Collection(nameof(SqlServerDisposablePersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
[Trait("Category", SqlServerDisposablePersistenceFixture.Category)]
[Trait("Category", "Integration")]
public sealed class SqlConditionalRiskAcceptanceRevalidationIndexTests(SqlServerDisposablePersistenceFixture fixture)
{
    [SkippableFact]
    public async Task Replace_and_touch_lookup_round_trip_bindings()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid riskExceptionId = Guid.NewGuid();
        Guid resourceId = Guid.NewGuid();

        await using SqlConnection connection = new(fixture.ConnectionString);
        await connection.OpenAsync();
        await ReplayMigration(connection, "450_RiskExceptionConditionalApprovalHistory.sql");
        await ReplayMigration(connection, "456_RiskExceptionConditionalRevalidationIndex.sql");

        await connection.ExecuteAsync(
            """
            INSERT INTO dbo.RiskExceptions
              (RiskExceptionId, TenantId, WorkspaceId, ProjectId, FindingId, OwnerUserId, CreatedByUserId,
               CreatedAtUtc, ExpiresAtUtc, EvidenceRef, Rationale, Status)
            VALUES
              (@RiskExceptionId, @TenantId, @WorkspaceId, @ProjectId, @FindingId, @Owner, @Owner,
               SYSUTCDATETIME(), DATEADD(day, 7, SYSUTCDATETIME()), @Evidence, @Rationale, 1);
            """,
            new
            {
                RiskExceptionId = riskExceptionId,
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                FindingId = "finding-a",
                Owner = "owner",
                Evidence = "evidence://1",
                Rationale = "rationale",
            });

        SqlConditionalRiskAcceptanceRevalidationIndexStore store =
            new(new TestSqlConnectionFactory(fixture.ConnectionString));

        ConditionalRiskAcceptanceRevalidationBindingRow row = new(
            riskExceptionId,
            "finding-a",
            "control-a",
            resourceId,
            ["edge-a"],
            DateTimeOffset.UtcNow.AddDays(3),
            "policy-rev");

        await store.ReplaceProjectScopeAsync(scope, [row]);

        IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow> all = await store.ListBindingsAsync(scope);
        Assert.Single(all);

        IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow> touched = await store.ListBindingsForTouchesAsync(
            scope,
            ["finding-a"],
            [],
            [],
            [],
            CancellationToken.None);

        Assert.Single(touched);
        Assert.Equal(riskExceptionId, touched[0].RiskExceptionId);

        IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow> controlTouched =
            await store.ListBindingsForTouchesAsync(scope, [], ["control-a"], [], [], CancellationToken.None);

        Assert.Single(controlTouched);
    }

    private static async Task ReplayMigration(SqlConnection connection, string migration)
    {
        System.Reflection.Assembly assembly = typeof(SqlRiskExceptionRepository).Assembly;
        string name = assembly.GetManifestResourceNames().Single(value =>
            value.EndsWith("." + migration, StringComparison.Ordinal));
        using StreamReader reader = new(assembly.GetManifestResourceStream(name)!);

        foreach (string batch in Regex.Split(await reader.ReadToEndAsync(), @"(?im)^[ \t]*GO[ \t]*\r?$"))
        {
            if (!string.IsNullOrWhiteSpace(batch))
                await connection.ExecuteAsync(batch);
        }
    }
}