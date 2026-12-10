using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;

using ArchLucid.Api.Tests.Billing;
using ArchLucid.Application.Common;
using ArchLucid.Application.Exports;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.TestSupport;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchLucid.Api.Tests.Security;

[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
[Collection("ArchLucidEnvMutation")]
public sealed class RevokedArchitectureShareExportSqlIntegrationTests
{
    private const string Version = "1.0";
    private static readonly GreenfieldIntegrationTenantScope.Scope Project = new(
        ScopeIds.DefaultTenant, ScopeIds.DefaultWorkspace, ScopeIds.DefaultProject);

    [SkippableFact]
    public async Task Previously_authorized_reader_cannot_reuse_run_export_after_persisted_revocation()
    {
        Skip.If(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable))
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable))
            && !OperatingSystem.IsWindows(), "Requires disposable SQL Server integration infrastructure.");

        using var budget = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        CancellationToken ct = budget.Token;
        await using var host = new ExportFactory();
        await host.InitializeAsync();
        await GreenfieldIntegrationTenantScope.EnsureScopeAsync(host.SqlConnectionString, Project, ct);

        Guid actor = Guid.NewGuid();
        Guid architecture = Guid.NewGuid();
        await SeedRestrictedArchitectureAsync(host, architecture, actor, ct);
        using var storage = host.Services.CreateScope();
        var shares = storage.ServiceProvider.GetRequiredService<IArchitectureShareRepository>();
        var scope = new ScopeContext { TenantId = Project.TenantId, WorkspaceId = Project.WorkspaceId, ProjectId = Project.ProjectId };
        string actorKey = ActorContextKeys.JwtActorKeyPrefix + actor.ToString("D");
        await shares.UpsertAsync(scope, new ArchitectureShareRecord
        {
            ArchitectureId = architecture,
            ActorOid = actorKey,
            Role = ArchitectureShareRoles.View,
            GrantedBy = "revocation-integration-fixture",
            GrantedUtc = TimeProvider.System.GetUtcNow().UtcDateTime,
        }, ct);

        Guid run = await AdvisoryIntegrationSeed.SeedDefaultScopeAuthorityRunAsync(host.Services, ct,
            pinTemporalSnapshotChain: true,
            configureGraph: (header, _) =>
            {
                header.ArchitectureId = architecture;
                header.LegacyRunStatus = nameof(ArchitectureRunStatus.Committed);
                header.CurrentManifestVersion = Version;
            },
            configureManifest: (manifest, hasher) =>
            {
                var verdict = new FeasibilityVerdict
                {
                    Kind = FeasibilityVerdictKind.Feasible,
                    Summary = "Synthetic committed export fixture.",
                };
                manifest.FeasibilityVerdict = verdict;
                manifest.CommittedDecisionReceiptHashSha256 = DecisionReceiptComposer.BuildForRun(
                    manifest.RunId, verdict, hasher.ComputeHash(manifest), Version).ReceiptHashSha256;
            });

        using HttpClient reader = host.CreateClient();
        GreenfieldIntegrationTenantScope.WireScope(reader, Project);
        reader.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            JwtLocalSigningIntegrationTestTokens.MintBearerJwt(File.ReadAllText(host.PrivatePemPath),
                JwtLocalSigningWebAppFactory.JwtLocalTestIssuer, JwtLocalSigningWebAppFactory.JwtLocalTestAudience,
                "Revocation fixture reader", [ArchLucidRoles.Reader], Project.TenantId,
                Project.WorkspaceId, Project.ProjectId, actor));
        string route = $"/v1/artifacts/reviews/{run:D}/export";

        using HttpResponseMessage initial = await reader.GetAsync(route, ct);
        await initial.EnsureSuccessForTestAsync();
        Assert.Equal("application/zip", initial.Content.Headers.ContentType?.MediaType);
        using (var zip = new ZipArchive(new MemoryStream(await initial.Content.ReadAsByteArrayAsync(ct))))
            Assert.NotEmpty(zip.Entries);
        Assert.Equal(1, host.BuildAttempts);
        Assert.Equal(1, await CountExportAuditAsync(host, run, ct));

        Assert.True(await shares.TryDeleteAsync(scope, architecture, actorKey, ct));
        Assert.Null(await shares.TryGetAsync(scope, architecture, actorKey, ct));

        using HttpResponseMessage revoked = await reader.GetAsync(route, ct);
        Assert.Equal(HttpStatusCode.NotFound, revoked.StatusCode);
        Assert.NotEqual("application/zip", revoked.Content.Headers.ContentType?.MediaType);
        Assert.Equal(1, host.BuildAttempts);
        Assert.Equal(1, await CountExportAuditAsync(host, run, ct));
    }

    private static async Task SeedRestrictedArchitectureAsync(ExportFactory host, Guid architecture, Guid actor, CancellationToken ct)
    {
        await using var connection = new SqlConnection(host.SqlConnectionString);
        await connection.OpenAsync(ct);
        await using var command = new SqlCommand("""
            INSERT INTO dbo.Architectures
                (ArchitectureId, TenantId, WorkspaceId, ScopeProjectId, DisplayName, RestrictToShares, CreatedUtc, UpdatedUtc)
            VALUES (@id, @tenant, @workspace, @project, N'Revocation fixture', 1, SYSUTCDATETIME(), SYSUTCDATETIME());
            INSERT INTO dbo.PlatformUsers (Id, PrimaryEmail, DisplayName, Status, CreatedUtc, UpdatedUtc)
            VALUES (@actor, N'revocation-reader@example.invalid', N'Revocation fixture reader', N'Active', SYSUTCDATETIME(), SYSUTCDATETIME());
            """, connection);
        command.Parameters.AddWithValue("@id", architecture);
        command.Parameters.AddWithValue("@actor", actor);
        BindProject(command);
        Assert.Equal(2, await command.ExecuteNonQueryAsync(ct));
    }

    private static async Task<int> CountExportAuditAsync(ExportFactory host, Guid run, CancellationToken ct)
    {
        await using var connection = new SqlConnection(host.SqlConnectionString);
        await connection.OpenAsync(ct);
        await using var command = new SqlCommand("""
            SELECT COUNT(*) FROM dbo.AuditEvents
            WHERE RunId=@run AND TenantId=@tenant AND WorkspaceId=@workspace AND ProjectId=@project AND EventType=@type;
            """, connection);
        command.Parameters.AddWithValue("@run", run);
        command.Parameters.AddWithValue("@type", AuditEventTypes.RunExported);
        BindProject(command);
        return (int)(await command.ExecuteScalarAsync(ct))!;
    }

    private static void BindProject(SqlCommand command)
    {
        command.Parameters.AddWithValue("@tenant", Project.TenantId);
        command.Parameters.AddWithValue("@workspace", Project.WorkspaceId);
        command.Parameters.AddWithValue("@project", Project.ProjectId);
    }

    private sealed class ExportFactory : BillingCheckoutEndToEndSqlJwtFactoryBase
    {
        private int _buildAttempts;
        internal int BuildAttempts => Volatile.Read(ref _buildAttempts);

        protected override IReadOnlyDictionary<string, string?> GetBillingConfiguration() =>
            new Dictionary<string, string?> { ["Hosting:Role"] = "Api", ["ArchLucid:MermaidCli:Enabled"] = "false" };

        protected override void ConfigureEndToEndServices(IServiceCollection services)
        {
            services.RemoveAll<IRunExportPackageBuilder>();
            services.AddScoped<IRunExportPackageBuilder>(sp =>
                new ObservedPackageBuilder(ActivatorUtilities.CreateInstance<RunExportPackageBuilder>(sp), this));
        }

        private sealed class ObservedPackageBuilder(RunExportPackageBuilder inner, ExportFactory host) : IRunExportPackageBuilder
        {
            public Task<RunExportPackageResult> BuildAsync(
                ScopeContext scope,
                Guid runId,
                byte[]? renderedDiagramPng,
                RunExportPackageBuildOptions? buildOptions = null,
                CancellationToken ct = default)
            {
                Interlocked.Increment(ref host._buildAttempts);
                return inner.BuildAsync(scope, runId, renderedDiagramPng, buildOptions, ct);
            }
        }
    }
}
