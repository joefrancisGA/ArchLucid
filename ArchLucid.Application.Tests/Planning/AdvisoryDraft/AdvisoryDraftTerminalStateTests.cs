using ArchLucid.Application.Operations;
using ArchLucid.Application.Planning.AdvisoryDraft;
using ArchLucid.Contracts.Operations;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Planning;

namespace ArchLucid.Application.Tests.Planning.AdvisoryDraft;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class AdvisoryDraftTerminalStateTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.NewGuid(),
        WorkspaceId = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
    };

    [Theory]
    [InlineData(false, OperationState.Canceled)]
    [InlineData(false, OperationState.Succeeded)]
    [InlineData(false, OperationState.Failed)]
    [InlineData(true, OperationState.Canceled)]
    [InlineData(true, OperationState.Succeeded)]
    [InlineData(true, OperationState.Failed)]
    public async Task Terminal_operation_does_not_change_when_late_updates_arrive(bool persisted, OperationState terminal)
    {
        IAdvisoryDraftOperationStore store = persisted
            ? new SqlAdvisoryDraftOperationStore(new InMemoryAdvisoryDraftOperationRepository())
            : new InMemoryAdvisoryDraftOperationStore();
        string id = OperationIdCodec.ForDraft((await store.CreatePendingAsync(Scope)).Record.OperationId);
        await store.MarkRunningAsync(Scope, id);

        switch (terminal)
        {
            case OperationState.Canceled:
                await store.MarkCanceledAsync(Scope, id);
                break;
            case OperationState.Succeeded:
                await store.MarkSucceededAsync(Scope, id, new DraftArchitectureRequestResponse
                {
                    SuggestedConstraints = ["Review receipts"],
                });
                break;
            case OperationState.Failed:
                await store.MarkFailedAsync(Scope, id, "Original failure");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(terminal));
        }

        AdvisoryDraftOperationRecord first = Assert.IsType<AdvisoryDraftOperationRecord>(await store.GetAsync(id, Scope));
        var expected = (first.State, first.StepLabel, first.CurrentStep, first.CompletedUtc, first.HeartbeatUtc, first.ErrorMessage);
        string[]? resultConstraints = first.Result?.SuggestedConstraints.ToArray();
        Assert.Equal(terminal, expected.State);

        await store.MarkRunningAsync(Scope, id);
        await store.UpdateProgressAsync(Scope, id, "Late progress", 2);
        await store.MarkFailedAsync(Scope, id, "Late failure");
        await store.MarkSucceededAsync(Scope, id, new DraftArchitectureRequestResponse());
        await store.MarkCanceledAsync(Scope, id);

        AdvisoryDraftOperationRecord final = Assert.IsType<AdvisoryDraftOperationRecord>(await store.GetAsync(id, Scope));
        Assert.Equal(expected, (final.State, final.StepLabel, final.CurrentStep, final.CompletedUtc, final.HeartbeatUtc, final.ErrorMessage));
        Assert.Equal(resultConstraints, final.Result?.SuggestedConstraints);
    }

    [Fact]
    public async Task Repository_rejects_a_running_snapshot_read_before_a_terminal_write()
    {
        InMemoryAdvisoryDraftOperationRepository repository = new();
        SqlAdvisoryDraftOperationStore store = new(repository);
        Guid operationId = (await store.CreatePendingAsync(Scope)).Record.OperationId;
        string id = OperationIdCodec.ForDraft(operationId);
        await store.MarkRunningAsync(Scope, id);
        AdvisoryDraftOperationRow stale = Assert.IsType<AdvisoryDraftOperationRow>(await repository.GetAsync(
            Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId, operationId, CancellationToken.None));
        await store.MarkCanceledAsync(Scope, id);

        stale.State = OperationState.Succeeded;
        stale.StepLabel = "Late result";
        await repository.UpdateAsync(stale, CancellationToken.None);

        AdvisoryDraftOperationRecord final = Assert.IsType<AdvisoryDraftOperationRecord>(await store.GetAsync(id, Scope));
        Assert.Equal(OperationState.Canceled, final.State);
        Assert.Equal(AdvisoryDraftOperationSteps.Canceled, final.StepLabel);
        Assert.NotNull(final.CompletedUtc);
    }
}
