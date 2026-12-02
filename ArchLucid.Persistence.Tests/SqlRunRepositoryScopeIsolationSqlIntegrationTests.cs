using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Repositories;
using ArchLucid.Persistence.Tests.Support;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests;

/// <summary>
///     SQL integration coverage for <see cref="SqlRunRepository.GetByIdAsync" /> scope isolation (TB-301).
/// </summary>
[Collection(nameof(SqlServerPersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
public sealed class SqlRunRepositoryScopeIsolationSqlIntegrationTests(SqlServerPersistenceFixture fixture)
{
    private static readonly ScopeContext ScopeA = new()
    {
        TenantId = Guid.Parse("a1a1a1a1-a1a1-a1a1-a1a1-a1a1a1a1a1a1"),
        WorkspaceId = Guid.Parse("a2a2a2a2-a2a2-a2a2-a2a2-a2a2a2a2a2a2"),
        ProjectId = Guid.Parse("a3a3a3a3-a3a3-a3a3-a3a3-a3a3a3a3a3a3"),
    };

    [SkippableFact]
    public async Task GetById_wrong_scope_returns_null_when_run_saved_under_other_tenant()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        TestSqlConnectionFactory sqlFactory = new(fixture.ConnectionString);
        TestAuthorityRunListConnectionFactory listFactory = new(sqlFactory);
        SqlRunRepository repository = SqlRunRepositoryTestFactory.Create(sqlFactory, listFactory);

        RunRecord run = new()
        {
            RunId = Guid.NewGuid(),
            TenantId = ScopeA.TenantId,
            WorkspaceId = ScopeA.WorkspaceId,
            ScopeProjectId = ScopeA.ProjectId,
            ProjectId = "scope-iso-run",
            Description = "scope-iso",
            CreatedUtc = TimeProvider.System.UtcNowDateTime(),
        };

        await repository.SaveAsync(run, CancellationToken.None);

        ScopeContext scopeB = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = ScopeA.WorkspaceId,
            ProjectId = ScopeA.ProjectId,
        };

        RunRecord? leaked = await repository.GetByIdAsync(scopeB, run.RunId, CancellationToken.None);

        leaked.Should().BeNull("orchestrator run reads must not resolve under a different tenant scope.");

        RunRecord? owned = await repository.GetByIdAsync(ScopeA, run.RunId, CancellationToken.None);

        owned.Should().NotBeNull();
    }

    [SkippableFact]
    public async Task Project_archive_preserves_runs_outside_the_exact_workspace_and_project()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        TestSqlConnectionFactory sqlFactory = new(fixture.ConnectionString);
        SqlRunRepository repository = SqlRunRepositoryTestFactory.Create(
            sqlFactory, new TestAuthorityRunListConnectionFactory(sqlFactory));
        CancellationToken ct = CancellationToken.None;
        ScopeContext otherWorkspace = new()
        {
            TenantId = ScopeA.TenantId, WorkspaceId = Guid.NewGuid(), ProjectId = ScopeA.ProjectId,
        };
        ScopeContext otherProject = new()
        {
            TenantId = ScopeA.TenantId, WorkspaceId = ScopeA.WorkspaceId, ProjectId = Guid.NewGuid(),
        };
        Guid owned = await SaveAsync(ScopeA);
        Guid workspaceNeighbor = await SaveAsync(otherWorkspace);
        Guid projectNeighbor = await SaveAsync(otherProject);

        Assert.Null(await repository.GetByIdAsync(otherWorkspace, owned, ct));
        Assert.Null(await repository.GetByIdAsync(otherProject, owned, ct));
        var archived = await repository.ArchiveRunsByIdsForScopeAsync(
            ScopeA, [workspaceNeighbor, owned, projectNeighbor], ct);

        Assert.Equal(owned, Assert.Single(archived.SucceededRunIds));
        RunRecord archivedOwned = Assert.IsType<RunRecord>(
            await repository.GetByIdIncludingArchivedAsync(ScopeA, owned, ct));
        Assert.NotNull(archivedOwned.ArchivedUtc);
        RunRecord workspaceRun = Assert.IsType<RunRecord>(await repository.GetByIdAsync(otherWorkspace, workspaceNeighbor, ct));
        RunRecord projectRun = Assert.IsType<RunRecord>(await repository.GetByIdAsync(otherProject, projectNeighbor, ct));
        Assert.Null(workspaceRun.ArchivedUtc);
        Assert.Null(projectRun.ArchivedUtc);
        await Assert.ThrowsAsync<ArgumentException>(() => repository.ArchiveRunsByIdsForScopeAsync(
            new ScopeContext { TenantId = ScopeA.TenantId, WorkspaceId = ScopeA.WorkspaceId }, [owned], ct));

        async Task<Guid> SaveAsync(ScopeContext scope)
        {
            Guid id = Guid.NewGuid();
            await repository.SaveAsync(new RunRecord
            {
                RunId = id, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
                ScopeProjectId = scope.ProjectId, ProjectId = "fnd068-scope",
                Description = "FND-068 disposable SQL fixture", CreatedUtc = TimeProvider.System.UtcNowDateTime(),
            }, ct);
            return id;
        }
    }
}
