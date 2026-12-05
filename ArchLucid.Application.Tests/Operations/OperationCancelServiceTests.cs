using ArchLucid.Application.Common;
using ArchLucid.Application.Jobs;
using ArchLucid.Application.Operations;
using ArchLucid.Application.Planning.AdvisoryDraft;
using ArchLucid.Contracts.Operations;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Orchestration;
using ArchLucid.TestSupport;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Operations;

[Trait("Category", "Unit")]
public sealed class OperationCancelServiceTests
{
    private static readonly ScopeContext DefaultScope = new()
    {
        TenantId = ScopeIds.DefaultTenant,
        WorkspaceId = ScopeIds.DefaultWorkspace,
        ProjectId = ScopeIds.DefaultProject
    };

    [Fact]
    public async Task RequestCancelAsync_unknown_operation_throws_not_found()
    {
        Mock<IOperationQueryService> query = new();
        query
            .Setup(q => q.GetAsync("run:missing", DefaultScope, It.IsAny<CancellationToken>()))
            .ReturnsAsync((OperationDetail?)null);
        OperationCancelService sut = CreateSut(query: query);

        Func<Task> act = () => sut.RequestCancelAsync("run:missing", DefaultScope, CancellationToken.None);

        await act.Should().ThrowAsync<RunNotFoundException>();
    }

    [Fact]
    public async Task RequestCancelAsync_terminal_operation_throws_conflict()
    {
        OperationDetail succeeded = new(
            OperationIdCodec.ForRun(Guid.NewGuid()),
            OperationState.Succeeded,
            "Done",
            null,
            null,
            TimeProvider.System.GetUtcNow(),
            null);
        Mock<IOperationQueryService> query = new();
        query
            .Setup(q => q.GetAsync(succeeded.OperationId, DefaultScope, It.IsAny<CancellationToken>()))
            .ReturnsAsync(succeeded);
        OperationCancelService sut = CreateSut(query: query);

        Func<Task> act = () => sut.RequestCancelAsync(succeeded.OperationId, DefaultScope, CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task RequestCancelAsync_running_operation_returns_cancel_requested()
    {
        Guid runId = Guid.NewGuid();
        string operationId = OperationIdCodec.ForRun(runId);
        OperationDetail running = new(
            operationId,
            OperationState.Running,
            "Running agents",
            1,
            3,
            TimeProvider.System.GetUtcNow(),
            new OperationResultRef(runId, null, null));
        OperationDetail cancelRequested = running with { State = OperationState.CancelRequested, StepLabel = "Cancel requested" };

        Mock<IOperationQueryService> query = new();
        query
            .SetupSequence(q => q.GetAsync(operationId, DefaultScope, It.IsAny<CancellationToken>()))
            .ReturnsAsync(running)
            .ReturnsAsync(cancelRequested);

        OperationCancelService sut = CreateSut(query: query);

        OperationDetail result = await sut.RequestCancelAsync(operationId, DefaultScope, CancellationToken.None);

        result.State.Should().Be(OperationState.CancelRequested);
    }

    [Theory]
    [InlineData(AuthorityManualRetryCancellation.Canceled)]
    [InlineData(AuthorityManualRetryCancellation.AlreadyTerminal)]
    public async Task Durable_authority_cancel_never_signals_the_agent_registry(AuthorityManualRetryCancellation result)
    {
        Guid runId = Guid.NewGuid();
        string id = OperationIdCodec.ForRun(runId);
        OperationDetail running = new(id, OperationState.Running, "Running", null, null, TimeProvider.System.GetUtcNow(), null);
        Mock<IOperationQueryService> query = new();
        query.SetupSequence(q => q.GetAsync(id, DefaultScope, CancellationToken.None)).ReturnsAsync(running)
            .ReturnsAsync(running with { State = OperationState.Canceled });
        Mock<IAuthorityPipelineWorkRepository> authority = new(MockBehavior.Strict);
        authority.Setup(r => r.TryCancelManualRetryAsync(ProjectScopeKey.From(DefaultScope), runId,
            It.Is<string>(s => s.Contains("user_requested", StringComparison.Ordinal)), It.IsAny<DateTime>(), CancellationToken.None))
            .ReturnsAsync(result);
        Mock<IOperationCancellationRegistry> registry = new(MockBehavior.Strict);
        OperationCancelService sut = CreateSut(query, registry.Object, authority.Object);

        if (result == AuthorityManualRetryCancellation.Canceled)
            Assert.Equal(OperationState.Canceled, (await sut.RequestCancelAsync(id, DefaultScope)).State);
        else
            await Assert.ThrowsAsync<ConflictException>(() => sut.RequestCancelAsync(id, DefaultScope));

        registry.VerifyNoOtherCalls();
    }

    private static OperationCancelService CreateSut(
        Mock<IOperationQueryService>? query = null,
        IOperationCancellationRegistry? registry = null,
        IAuthorityPipelineWorkRepository? authority = null)
    {
        Mock<IOperationQueryService> operationQuery = query ?? new Mock<IOperationQueryService>();
        IOperationCancellationRegistry cancellationRegistry = registry ?? new OperationCancellationRegistry();
        Mock<IRunRepository> runs = new();
        Mock<IBackgroundJobInfoReader> jobs = new();
        Mock<IBackgroundJobCancellationWriter> cancelWriter = new();
        Mock<IBackgroundJobTenantAccessVerifier> access = new();

        return new OperationCancelService(
            operationQuery.Object,
            cancellationRegistry,
            new OperationRunCancellationMarker(runs.Object, authority),
            jobs.Object,
            cancelWriter.Object,
            access.Object,
            new InMemoryAdvisoryDraftOperationStore());
    }
}
