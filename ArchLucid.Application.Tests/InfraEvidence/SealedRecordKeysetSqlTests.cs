using ArchLucid.Contracts.Common;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Repositories;
using ArchLucid.Persistence.Sql;
using ArchLucid.TestSupport;

using Microsoft.Data.SqlClient;
using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Integration")]
public sealed class SealedRecordKeysetSqlTests
{
    [SkippableFact]
    public async Task Project_run_cursor_preserves_committed_rows_across_an_insert_ahead_of_the_cursor()
    {
        string? configured = Environment.GetEnvironmentVariable("ARCHLUCID_SEALED_PAGE_TEST_SQL");
        Skip.If(string.IsNullOrWhiteSpace(configured), "Run only on the disposable loopback SQL fixture.");
        var admin = new SqlConnectionStringBuilder(configured);
        Assert.Matches(@"^127\.0\.0\.1,[0-9]+$", admin.DataSource);
        Assert.Equal("master", admin.InitialCatalog);
        Assert.Empty(admin.AttachDBFilename);
        admin.Pooling = false;
        var db = new SqlConnectionStringBuilder(admin.ConnectionString)
        {
            InitialCatalog = "ArchLucidSealPage_" + Guid.NewGuid().ToString("N"),
        };
        using var budget = new CancellationTokenSource(TimeSpan.FromMinutes(4));
        var ct = budget.Token;
        await using (var connection = new SqlConnection(admin.ConnectionString))
        {
            await connection.OpenAsync(ct);
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = "DECLARE @sql nvarchar(256) = N'CREATE DATABASE ' + QUOTENAME(@name); EXEC sys.sp_executesql @sql;";
            cmd.Parameters.AddWithValue("@name", db.InitialCatalog);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        try
        {
            DatabaseMigrator.Run(db.ConnectionString);
            var factory = new SqlConnectionFactory(db.ConnectionString);
            await new SqlSchemaBootstrapper(factory,
                Path.Combine(AppContext.BaseDirectory, "Scripts", "PersistenceContractSupplement.sql")).EnsureSchemaAsync(ct);
            var list = new Mock<IAuthorityRunListConnectionFactory>(MockBehavior.Strict);
            list.Setup(connection => connection.CreateOpenConnectionAsync(It.IsAny<CancellationToken>()))
                .Returns((CancellationToken token) => factory.CreateOpenConnectionAsync(token));
            var repository = new SqlRunRepository(factory, list.Object, Mock.Of<ITenantRepository>());
            ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
            const string slug = "billing";
            var anchor = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
            var oldest = await Insert(scope, anchor);
            var lowTie = await Insert(scope, anchor.AddMinutes(1), Guid.Parse("00100000-0000-0000-0000-000000000001"));
            var highTie = await Insert(scope, anchor.AddMinutes(1), Guid.Parse("00100000-0000-0000-0000-000000000002"));
            var newest = await Insert(scope, anchor.AddMinutes(2));
            await Insert(new ScopeContext { TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = Guid.NewGuid() },
                anchor.AddMinutes(3));

            var page1 = await repository.ListByProjectKeysetAsync(scope, slug, null, null, 2, ct);
            Assert.Equal(new[] { newest, highTie }, page1.Items.Select(row => row.RunId));
            Assert.True(page1.HasMore);

            var inserted = await Insert(scope, anchor.AddMinutes(4));
            var cursor = page1.Items[^1];
            var page2 = await repository.ListByProjectKeysetAsync(scope, slug, cursor.CreatedUtc, cursor.RunId, 2, ct);
            Assert.Equal(new[] { lowTie, oldest }, page2.Items.Select(row => row.RunId));
            Assert.False(page2.HasMore);
            Assert.Empty(page1.Items.Select(row => row.RunId).Intersect(page2.Items.Select(row => row.RunId)));
            var refreshed = await repository.ListByProjectKeysetAsync(scope, slug, null, null, 2, ct);
            Assert.Equal(inserted, refreshed.Items[0].RunId);

            async Task<Guid> Insert(ScopeContext owner, DateTime created, Guid? fixedId = null)
            {
                Guid id = fixedId ?? Guid.NewGuid();
                await repository.SaveAsync(new RunRecord
                {
                    RunId = id, TenantId = owner.TenantId, WorkspaceId = owner.WorkspaceId, ScopeProjectId = owner.ProjectId,
                    ProjectId = slug, CreatedUtc = created, LegacyRunStatus = nameof(ArchitectureRunStatus.Committed),
                }, ct);
                return id;
            }
        }
        finally
        {
            SqlServerTestCatalogCommands.DropCatalogIfExists(db.ConnectionString);
        }
    }
}
