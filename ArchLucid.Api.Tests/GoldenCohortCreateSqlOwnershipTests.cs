using System.Net;

using ArchLucid.Api.Tests.TestDtos;
using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Core.GoldenCorpus;
using ArchLucid.Persistence.ArchitectureIntelligence;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Repositories;
using ArchLucid.TestSupport;

using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Integration")]
[Trait("Suite", "GoldenCohort")]
[Collection("ArchLucidEnvMutation")]
public sealed class GoldenCohortCreateSqlOwnershipTests
{
    [SkippableFact]
    public async Task Sql_authority_create_seals_its_model_and_rejects_a_stale_writer()
    {
        Skip.If(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable))
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable))
            && !OperatingSystem.IsWindows(), "Requires disposable SQL Server integration infrastructure.");

        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(2));
        CancellationToken ct = budget.Token;
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);
        // The SQL client bootstrap pins Guided mode. Use the nightly input without comparing
        // or regenerating historical hashes; this lane tests admission and SQL writer ownership.
        string cohortPath = Path.Combine(AppContext.BaseDirectory, "golden-cohort", "cohort.json");
        GoldenCohortDocument cohort = GoldenCohortDocument.Load(cohortPath);
        GoldenCohortItem item = Assert.Single(cohort.Items, candidate => candidate.Id == "gc-001");

        using HttpResponseMessage response = await client.PostArchitectureRequestForTestAsync(
            GoldenCohortArchitectureRequestFactory.FromCohortItem(item), ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        CreateRunResponseDto created = await response.ReadJsonForTestAsync<CreateRunResponseDto>(
            IntegrationTestBase.CreateApiJsonOptions(), ct);

        using IServiceScope services = factory.Services.CreateScope();
        IRunRepository configuredRepository = services.ServiceProvider.GetRequiredService<IRunRepository>();
        // Use the SQL store directly for the writer race, even if the host wraps it in a read cache.
        SqlRunRepository repository = configuredRepository as SqlRunRepository
            ?? services.ServiceProvider.GetRequiredService<SqlRunRepository>();
        Assert.IsType<DapperArchitectureIntelligencePersistence>(
            services.ServiceProvider.GetRequiredService<IArchitectureIntelligencePersistence>());
        ScopeContext scope = new()
        {
            TenantId = ScopeIds.DefaultTenant,
            WorkspaceId = ScopeIds.DefaultWorkspace,
            ProjectId = ScopeIds.DefaultProject,
        };
        Guid runId = Guid.Parse(created.Run.RunId);
        RunRecord winner = Assert.IsType<RunRecord>(await repository.GetByIdAsync(scope, runId, ct));
        Assert.Equal(runId, winner.RunId);
        Assert.NotNull(winner.ArtifactBundleId);
        Assert.NotNull(winner.CompletedUtc);
        RunRecord stale = Assert.IsType<RunRecord>(await repository.GetByIdAsync(scope, runId, ct));
        Assert.NotNull(winner.GoldenManifestId);
        Assert.NotNull(winner.GraphSnapshotId);
        Assert.NotNull(winner.FindingsSnapshotId);
        Assert.Equal(32, winner.PinnedKnowledgeModelContentHashSha256?.Length);

        var models = services.ServiceProvider.GetRequiredService<IArchitectureKnowledgeModelAccess>();
        var model = await models.GetForLoadedRunAsync(scope, winner, ct);
        Assert.NotNull(model);
        Assert.Equal(winner.KnowledgeModelId, model.ModelId);

        // Description is editable metadata, outside the immutable evidence anchors.
        Assert.Equal(8, stale.RowVersion?.Length);
        Assert.Equal(stale.RowVersion, winner.RowVersion);
        winner.Description = "SQL fixture: first writer updated the display description.";
        await repository.UpdateAsync(winner, ct);
        Assert.False(stale.RowVersion!.SequenceEqual(winner.RowVersion!));

        stale.Description = "SQL fixture: stale writer attempted to overwrite the display description.";
        await Assert.ThrowsAsync<RunConcurrencyConflictException>(() => repository.UpdateAsync(stale, ct));
        RunRecord final = Assert.IsType<RunRecord>(await repository.GetByIdAsync(scope, runId, ct));
        Assert.Equal(winner.Description, final.Description);
        Assert.Equal(winner.RowVersion, final.RowVersion);
        Assert.Equal(winner.PinnedKnowledgeModelContentHashSha256, final.PinnedKnowledgeModelContentHashSha256);
    }
}
