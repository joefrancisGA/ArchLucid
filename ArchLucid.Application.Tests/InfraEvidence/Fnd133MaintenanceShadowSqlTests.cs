using ArchLucid.Application.Alerts;
using ArchLucid.Contracts.Alerts;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Host.Core.Auth.Services;
using ArchLucid.Persistence.Audit;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.Sql;
using ArchLucid.TestSupport;

using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;

using Moq;

using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowJournal;
using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowPolicy;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Application")]
[Trait("Category", "Integration")]
[Trait("Category", "SqlServerContainer")]
public sealed class Fnd133MaintenanceShadowSqlTests
{
    [SkippableFact]
    public async Task Concurrent_shadow_rehearsals_record_one_due_ticket_and_one_completion_across_restart()
    {
        string? configured = Environment.GetEnvironmentVariable("ARCHLUCID_FND133_REHEARSAL_SQL");
        Skip.If(string.IsNullOrWhiteSpace(configured), "This proof is only run against its disposable SQL host.");
        var admin = new SqlConnectionStringBuilder(configured);

        // Do not hard-code a single host:port here; allow alternative mappings (CI/container/dev machines).
        // Instead, validate invariants that indicate a safe disposable/admin connection.
        Assert.False(string.IsNullOrWhiteSpace(admin.DataSource));
        Assert.Equal("master", admin.InitialCatalog);
        Assert.True(string.IsNullOrEmpty(admin.AttachDBFilename));

        admin.Pooling = false;
        Assert.False(admin.Pooling);

        // If encryption is enabled, require TrustServerCertificate (common for disposable/local SQL containers).
        Assert.True(!admin.Encrypt || admin.TrustServerCertificate);

        var catalog = new SqlConnectionStringBuilder(admin.ConnectionString)
        {
            InitialCatalog = "ArchLucidFnd133Test_" + Guid.NewGuid().ToString("N"),
        };
        using var budget = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        CancellationToken ct = budget.Token;
        await using (var connection = new SqlConnection(admin.ConnectionString))
        {
            await connection.OpenAsync(ct);
            const string sql = "DECLARE @sql nvarchar(256) = N'CREATE DATABASE ' + QUOTENAME(@name); EXEC sys.sp_executesql @sql;";
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@name", catalog.InitialCatalog);
            await command.ExecuteNonQueryAsync(ct);
        }

        try
        {
            DatabaseMigrator.Run(catalog.ConnectionString);
            var connections = new SqlConnectionFactory(catalog.ConnectionString);
            await new SqlSchemaBootstrapper(connections,
                Path.Combine(AppContext.BaseDirectory, "Scripts", "PersistenceContractSupplement.sql")).EnsureSchemaAsync(ct);
            // Use the same disposable primary to avoid measuring replica lag in the restart fixture.
            var readFactory = new Mock<IReadOnlyDbConnectionFactory>(MockBehavior.Strict);
            readFactory.Setup(f => f.CreateOpenConnectionAsync(It.IsAny<CancellationToken>()))
                .Returns((CancellationToken token) => connections.CreateOpenConnectionAsync(token));
            var repository = new DapperAuditRepository(connections, readFactory.Object);
            var active = new Mock<IScopeContextProvider>(MockBehavior.Strict);
            var scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            active.Setup(s => s.GetCurrentScope()).Returns(new ScopeContext
                { TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId });
            var audit = new AuditService(repository, new HttpContextAccessor(), active.Object);
            var subject = new Subject(scope, Guid.NewGuid(), "synthetic-service", Guid.NewGuid(), Guid.NewGuid(),
                Guid.NewGuid(), AlertSeverity.Warning, FindingSeverity.Warning, false);
            DateTimeOffset now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
            var ticket = new Ticket(SubjectPin(subject), Guid.NewGuid(), Guid.NewGuid(), "sha256:" + new string('a', 64),
                Guid.NewGuid(), now, now.AddMinutes(3));

            var queued = await Task.WhenAll(NewJournal().RecordTicketAsync(subject, ticket, now, ct),
                NewJournal().RecordTicketAsync(subject, ticket with { RecheckUtc = now.AddMinutes(5) }, now, ct));
            Assert.Single(queued, status => status == WriteStatus.Recorded);
            Assert.Single(queued, status => status == WriteStatus.AlreadyRecorded);
            var persisted = Assert.IsType<Ticket>(await NewJournal().ReadTicketAsync(subject, ct));
            Assert.Contains(persisted.RecheckUtc, new[] { now.AddMinutes(3), now.AddMinutes(5) });
            Assert.Null(await NewJournal().ReadTicketAsync(subject with { Resource = Guid.NewGuid() }, ct));

            var done = new Completion(new(Disposition.Escalate, "persistent-or-window-overrun"), null, persisted.RecheckUtc);
            var completed = await Task.WhenAll(NewJournal().RecordCompletionAsync(subject, done, ct),
                NewJournal().RecordCompletionAsync(subject, done, ct));
            Assert.Single(completed, status => status == WriteStatus.Recorded);
            Assert.Single(completed, status => status == WriteStatus.AlreadyRecorded);
            Assert.Equal(done, await NewJournal().ReadCompletedAsync(subject, ct));
            Assert.Equal(persisted, await NewJournal().ReadTicketAsync(subject, ct));
            var rows = await repository.GetByScopeAsync(scope.TenantId, scope.WorkspaceId, scope.ProjectId, 10, ct);
            Assert.Equal(2, rows.Count);

            GovernedMaintenanceShadowJournal NewJournal() => new(repository, audit, active.Object);
        }
        finally
        {
            SqlServerTestCatalogCommands.DropCatalogIfExists(catalog.ConnectionString);
        }
    }
}
