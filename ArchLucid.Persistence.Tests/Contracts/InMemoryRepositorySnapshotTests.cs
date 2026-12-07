using ArchLucid.Contracts.Agents;
using ArchLucid.Core.Evidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Evidence;

namespace ArchLucid.Persistence.Tests.Contracts;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class InMemoryRepositorySnapshotTests
{
    [Fact]
    public async Task AgentTaskCreateManySnapshotsInputAndNestedCollections()
    {
        InMemoryAgentTaskRepository repository = new();
        AgentTask input = NewAgentTask();
        await repository.CreateManyAsync([input], CancellationToken.None);

        ChangeTask(input);

        AgentTask stored = Assert.Single(await repository.GetByRunIdAsync(
            new ScopeContext(), input.RunId, CancellationToken.None));
        AssertOriginalTask(stored);
    }

    [Fact]
    public async Task AgentTaskGetByRunIdReturnsDetachedTasksAndNestedCollections()
    {
        InMemoryAgentTaskRepository repository = new();
        AgentTask input = NewAgentTask();
        ScopeContext scope = new();
        await repository.CreateManyAsync([input], CancellationToken.None);

        ChangeTask(Assert.Single(await repository.GetByRunIdAsync(scope, input.RunId, CancellationToken.None)));

        AssertOriginalTask(Assert.Single(await repository.GetByRunIdAsync(scope, input.RunId, CancellationToken.None)));
    }

    [Fact]
    public async Task StoredEvidenceInsertSnapshotsInput()
    {
        InMemoryRunStoredEvidenceFileRepository repository = new();
        ScopeContext scope = NewScope();
        RunStoredEvidenceFileRecord input = NewEvidence(scope);
        await repository.InsertAsync(input, CancellationToken.None);

        input.OriginalFileName = "changed.txt";

        Assert.Equal("original.txt", Assert.Single(
            await repository.ListByRunAsync(scope, input.RunId, CancellationToken.None)).OriginalFileName);
    }

    [Fact]
    public async Task StoredEvidenceListReturnsDetachedMetadata()
    {
        InMemoryRunStoredEvidenceFileRepository repository = new();
        ScopeContext scope = NewScope();
        RunStoredEvidenceFileRecord input = NewEvidence(scope);
        await repository.InsertAsync(input, CancellationToken.None);
        RunStoredEvidenceFileRecord listed = Assert.Single(
            await repository.ListByRunAsync(scope, input.RunId, CancellationToken.None));

        listed.OriginalFileName = "changed.txt";

        RunStoredEvidenceFileRecord? stored = await repository.TryGetByEvidenceItemIdAsync(
            scope, input.RunId, input.EvidenceItemId, CancellationToken.None);
        Assert.NotNull(stored);
        Assert.Equal("original.txt", stored.OriginalFileName);
    }

    [Fact]
    public async Task StoredEvidenceGetReturnsDetachedMetadata()
    {
        InMemoryRunStoredEvidenceFileRepository repository = new();
        ScopeContext scope = NewScope();
        RunStoredEvidenceFileRecord input = NewEvidence(scope);
        await repository.InsertAsync(input, CancellationToken.None);
        RunStoredEvidenceFileRecord? retrieved = await repository.TryGetByEvidenceItemIdAsync(
            scope, input.RunId, input.EvidenceItemId, CancellationToken.None);
        Assert.NotNull(retrieved);

        retrieved.OriginalFileName = "changed.txt";

        Assert.Equal("original.txt", Assert.Single(
            await repository.ListByRunAsync(scope, input.RunId, CancellationToken.None)).OriginalFileName);
    }

    private static AgentTask NewAgentTask() => new()
    {
        RunId = Guid.NewGuid().ToString("N"),
        Objective = "original",
        AllowedTools = ["original-tool"],
        AllowedSources = ["original-source"],
    };

    private static void ChangeTask(AgentTask task)
    {
        task.Objective = "changed";
        task.AllowedTools.Add("changed-tool");
        task.AllowedSources.Clear();
    }

    private static void AssertOriginalTask(AgentTask task)
    {
        Assert.Equal("original", task.Objective);
        Assert.Equal("original-tool", Assert.Single(task.AllowedTools));
        Assert.Equal("original-source", Assert.Single(task.AllowedSources));
    }

    private static ScopeContext NewScope() => new()
    {
        TenantId = Guid.NewGuid(),
        WorkspaceId = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
    };

    private static RunStoredEvidenceFileRecord NewEvidence(ScopeContext scope) => new()
    {
        EvidenceItemId = Guid.NewGuid().ToString("N"),
        TenantId = scope.TenantId,
        WorkspaceId = scope.WorkspaceId,
        ScopeProjectId = scope.ProjectId,
        RunId = Guid.NewGuid(),
        OriginalFileName = "original.txt",
    };
}
