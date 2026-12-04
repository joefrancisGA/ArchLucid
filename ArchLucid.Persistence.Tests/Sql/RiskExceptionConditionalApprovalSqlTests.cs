using System.Text.RegularExpressions;

using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.TestSupport;

using Dapper;

using Microsoft.Data.SqlClient;

using static ArchLucid.Persistence.Tests.Sql.ConditionalApprovalBasisCodecTests;

namespace ArchLucid.Persistence.Tests.Sql;

[Collection(nameof(SqlServerDisposablePersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
[Trait("Category", SqlServerDisposablePersistenceFixture.Category)]
[Trait("Category", "Integration")]
public sealed class RiskExceptionConditionalApprovalSqlTests(SqlServerDisposablePersistenceFixture fixture)
{
    private const string InsertBasis = """
        INSERT INTO dbo.RiskExceptionConditionalApprovals
          (RiskExceptionId, TenantId, WorkspaceId, ProjectId, FindingId, Revision, PreviousRevision, SchemaVersion, BasisJson, BasisHash)
        VALUES (@RiskExceptionId, @TenantId, @WorkspaceId, @ProjectId, @FindingId, @Revision, @PreviousRevision, @SchemaVersion, @BasisJson, @BasisHash);
        """;

    [SkippableFact]
    public async Task Legacy_create_renew_and_revoke_do_not_invent_a_conditional_approval()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
        var scope = NewScope();
        var basis = NewBasis(scope, Guid.NewGuid());
        var repo = new SqlRiskExceptionRepository(new TestSqlConnectionFactory(fixture.ConnectionString));
        await repo.CreateAsync(LegacyRow(basis));

        await using var connection = new SqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await ReplayMigration(connection);
        var prior = await repo.ReadLatestAsync(scope, basis.RiskExceptionId, basis.FindingId);
        Assert.Equal(new ConditionalApprovalHistoryRead(ConditionalApprovalHistoryStatus.LegacyWithoutConditionalBasis), prior);
        await repo.RenewAsync(scope.TenantId, basis.RiskExceptionId, basis.ExpiresUtc.AddDays(1), "legacy-renewer",
            "legacy renewal", "legacy renewal evidence");
        Assert.Equal("legacy renewal", (await repo.GetByIdAsync(scope.TenantId, basis.RiskExceptionId))!.Rationale);
        await repo.RevokeAsync(scope.TenantId, basis.RiskExceptionId, "legacy-revoker", basis.ApprovedUtc.AddDays(5));
        Assert.Equal(RiskExceptionStatus.Revoked, (await repo.GetByIdAsync(scope.TenantId, basis.RiskExceptionId))!.Status);
        Assert.Equal(prior, await repo.ReadLatestAsync(scope, basis.RiskExceptionId, basis.FindingId));
        Assert.Equal(ConditionalApprovalHistoryStatus.NotFound, (await repo.ReadLatestAsync(NewScope(),
            basis.RiskExceptionId, basis.FindingId)).Status);
    }

    [SkippableFact]
    public async Task Recorded_history_is_scoped_append_only_and_cannot_fall_back_to_an_older_basis()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
        var scope = NewScope();
        var first = NewBasis(scope, Guid.NewGuid());
        var repo = new SqlRiskExceptionRepository(new TestSqlConnectionFactory(fixture.ConnectionString));
        await repo.CreateAsync(LegacyRow(first));
        await using var connection = new SqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();

        await connection.ExecuteAsync(InsertBasis, Parameters(first));
        var second = first with { Revision = 2, PreviousRevision = 1, BusinessJustification = "Second approved baseline" };
        await Assert.ThrowsAsync<SqlException>(() => connection.ExecuteAsync(InsertBasis, Parameters(second with { ProjectId = Guid.NewGuid() })));
        await Assert.ThrowsAsync<SqlException>(() => connection.ExecuteAsync(InsertBasis,
            Parameters(second with { Revision = 4, PreviousRevision = 3 })));
        await connection.ExecuteAsync(InsertBasis, Parameters(second));
        await repo.RenewAsync(scope.TenantId, first.RiskExceptionId, first.ExpiresUtc.AddDays(1), "legacy-renewer", "new mutable rationale", null);
        var latest = await repo.ReadLatestAsync(scope, first.RiskExceptionId, first.FindingId);
        Assert.Equal(new ConditionalApprovalHistoryRead(ConditionalApprovalHistoryStatus.Recorded, second), latest);
        Assert.Equal(ConditionalApprovalHistoryStatus.NotFound, (await repo.ReadLatestAsync(scope, first.RiskExceptionId, "other")).Status);
        Assert.Equal(ConditionalApprovalHistoryStatus.NotFound, (await repo.ReadLatestAsync(
            ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, Guid.NewGuid()), first.RiskExceptionId, first.FindingId)).Status);
        var originallyStored = await connection.QuerySingleAsync<string>(
            "SELECT BasisJson FROM dbo.RiskExceptionConditionalApprovals WHERE RiskExceptionId = @id AND Revision = 1;",
            new { id = first.RiskExceptionId });
        Assert.Equal(Encode(first).Json, originallyStored);

        await connection.ExecuteAsync("""
            IF DATABASE_PRINCIPAL_ID(N'ArchLucidApp') IS NULL CREATE ROLE [ArchLucidApp];
            CREATE USER [Fnd136HistoryTest] WITHOUT LOGIN;
            ALTER ROLE [ArchLucidApp] ADD MEMBER [Fnd136HistoryTest];
            ALTER ROLE [db_datawriter] ADD MEMBER [Fnd136HistoryTest];
            GRANT SELECT ON dbo.RiskExceptionConditionalApprovals TO [Fnd136HistoryTest];
            """);
        await ReplayMigration(connection);
        var third = second with { Revision = 3, PreviousRevision = 2 };
        foreach (string dml in new[] { InsertBasis,
            "UPDATE dbo.RiskExceptionConditionalApprovals SET SchemaVersion = 2 WHERE RiskExceptionId = @RiskExceptionId;",
            "DELETE FROM dbo.RiskExceptionConditionalApprovals WHERE RiskExceptionId = @RiskExceptionId;" })
        {
            var denied = await connection.QuerySingleAsync<int>("""
                EXECUTE AS USER = N'Fnd136HistoryTest';
                BEGIN TRY
                """ + "\n" + dml + "\n" + """
                REVERT;
                SELECT 0;
                END TRY
                BEGIN CATCH
                    DECLARE @result int = ERROR_NUMBER();
                    REVERT;
                    SELECT @result;
                END CATCH
                """, Parameters(third));
            Assert.Equal(229, denied);
        }

        await connection.ExecuteAsync(InsertBasis, Parameters(third with { SchemaVersion = 2 }));
        Assert.Equal(new ConditionalApprovalHistoryRead(ConditionalApprovalHistoryStatus.Unverified),
            await repo.ReadLatestAsync(scope, first.RiskExceptionId, first.FindingId));

        // The existing explicitly authorized parent purge still removes dependent history.
        await connection.ExecuteAsync("DELETE FROM dbo.RiskExceptions WHERE RiskExceptionId = @id;", new { id = first.RiskExceptionId });
        Assert.Equal(0, await connection.QuerySingleAsync<int>(
            "SELECT COUNT(1) FROM dbo.RiskExceptionConditionalApprovals WHERE RiskExceptionId = @id;", new { id = first.RiskExceptionId }));
    }

    [SkippableFact]
    public Task Approval_history_is_read_only_when_the_runtime_role_precedes_migrations() =>
        AssertRuntimeRolePermissions(roleBeforeOriginalMigration: true, roleBeforeRepair: true);

    [SkippableFact]
    public Task Approval_history_is_read_only_when_the_runtime_role_is_provisioned_after_migrations() =>
        AssertRuntimeRolePermissions(roleBeforeOriginalMigration: false, roleBeforeRepair: false);

    [SkippableFact]
    public Task Approval_history_upgrade_repairs_the_late_provisioned_runtime_role() =>
        AssertRuntimeRolePermissions(roleBeforeOriginalMigration: false, roleBeforeRepair: true);

    private async Task AssertRuntimeRolePermissions(bool roleBeforeOriginalMigration, bool roleBeforeRepair)
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
        var owned = SqlServerDisposablePersistenceFixture.BuildOwnedCatalogConnection(fixture.ConnectionString);
        var admin = new SqlConnectionStringBuilder(owned.ConnectionString) { InitialCatalog = "master" };
        await using (var connection = new SqlConnection(admin.ConnectionString))
        {
            await connection.OpenAsync();
            await connection.ExecuteAsync("""
                DECLARE @sql nvarchar(256) = N'CREATE DATABASE ' + QUOTENAME(@catalog);
                EXEC sys.sp_executesql @sql;
                """, new { catalog = owned.InitialCatalog }, commandTimeout: 120);
        }

        try
        {
            await using var connection = new SqlConnection(owned.ConnectionString);
            await connection.OpenAsync();
            Assert.Equal(owned.InitialCatalog, connection.Database);
            await connection.ExecuteAsync("""
                CREATE TABLE dbo.RiskExceptions (RiskExceptionId uniqueidentifier NOT NULL PRIMARY KEY,
                    TenantId uniqueidentifier NOT NULL, WorkspaceId uniqueidentifier NOT NULL,
                    ProjectId uniqueidentifier NOT NULL, FindingId nvarchar(200) NOT NULL);
                CREATE TABLE dbo.Fnd136UnrelatedControl (Value int NOT NULL);
                """);
            const string provisionRole = """
                IF DATABASE_PRINCIPAL_ID(N'ArchLucidApp') IS NULL CREATE ROLE [ArchLucidApp] AUTHORIZATION [dbo];
                """;
            if (roleBeforeOriginalMigration)
                await connection.ExecuteAsync(provisionRole);
            await ReplayMigration(connection);
            if (!roleBeforeOriginalMigration && roleBeforeRepair)
                await connection.ExecuteAsync(provisionRole);

            const string repair = "451_RiskExceptionConditionalApprovalRuntimeRole.sql";
            await ReplayMigration(connection, repair);
            await ReplayMigration(connection, repair);

            await connection.ExecuteAsync(provisionRole + "\n" + """
                CREATE USER [Fnd136RuntimePrincipal] WITHOUT LOGIN;
                ALTER ROLE [ArchLucidApp] ADD MEMBER [Fnd136RuntimePrincipal];
                ALTER ROLE [db_datawriter] ADD MEMBER [Fnd136RuntimePrincipal];
                """);
            var permissions = await connection.QuerySingleAsync<(int SelectedRows, int Insert, int Update, int Delete, int OtherInsert)>(
                """
                EXECUTE AS USER = N'Fnd136RuntimePrincipal';
                SELECT (SELECT COUNT(*) FROM dbo.RiskExceptionConditionalApprovals),
                       HAS_PERMS_BY_NAME(N'dbo.RiskExceptionConditionalApprovals', N'OBJECT', N'INSERT'),
                       HAS_PERMS_BY_NAME(N'dbo.RiskExceptionConditionalApprovals', N'OBJECT', N'UPDATE'),
                       HAS_PERMS_BY_NAME(N'dbo.RiskExceptionConditionalApprovals', N'OBJECT', N'DELETE'),
                       HAS_PERMS_BY_NAME(N'dbo.Fnd136UnrelatedControl', N'OBJECT', N'INSERT');
                REVERT;
                """);
            Assert.Equal((0, 0, 0, 0, 1), permissions);
        }
        finally
        {
            SqlServerTestCatalogCommands.DropCatalogIfExists(owned.ConnectionString);
        }
    }

    private static RiskExceptionRecord LegacyRow(RiskExceptionConditionalApprovalBasis basis) => new()
    {
        RiskExceptionId = basis.RiskExceptionId, TenantId = basis.TenantId, WorkspaceId = basis.WorkspaceId,
        ProjectId = basis.ProjectId, FindingId = basis.FindingId, OwnerUserId = basis.OwnerUserId,
        CreatedByUserId = "legacy-creator", CreatedAtUtc = basis.ApprovedUtc.AddDays(-1),
        ExpiresAtUtc = basis.ExpiresUtc, EvidenceRef = "legacy-evidence", Rationale = "legacy rationale",
        Status = RiskExceptionStatus.Active,
    };

    private static object Parameters(RiskExceptionConditionalApprovalBasis basis)
    {
        var (json, hash) = Encode(basis);
        return new { basis.RiskExceptionId, basis.TenantId, basis.WorkspaceId, basis.ProjectId, basis.FindingId,
            basis.Revision, basis.PreviousRevision, basis.SchemaVersion, BasisJson = json, BasisHash = hash };
    }

    private static async Task ReplayMigration(SqlConnection connection,
        string migration = "450_RiskExceptionConditionalApprovalHistory.sql")
    {
        var assembly = typeof(SqlRiskExceptionRepository).Assembly;
        string name = assembly.GetManifestResourceNames().Single(value =>
            value.EndsWith("." + migration, StringComparison.Ordinal));
        using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
        foreach (string batch in Regex.Split(await reader.ReadToEndAsync(), @"(?im)^[ \t]*GO[ \t]*\r?$"))
            if (!string.IsNullOrWhiteSpace(batch))
                await connection.ExecuteAsync(batch);
    }
}
