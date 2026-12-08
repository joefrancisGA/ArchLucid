using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Moq;

namespace ArchLucid.Persistence.Tests.Orchestration.AnalysisRecovery;

[Trait("Category", "Unit")]
public sealed class InMemoryAnalysisRecoveryRepositoryTests
{
    private const string Version = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";
    private const string OtherVersion = "BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB";

    [Fact]
    public async Task Claim_complete_and_read_round_trip_a_succeeded_checkpoint()
    {
        (InMemoryAnalysisRecoveryRepository sut, AnalysisRecoveryStageKey key, Guid owner) = CreateSut();

        AnalysisRecoveryClaim claimed = await sut.ClaimAsync(key, Version, owner, 30, 3, CancellationToken.None);
        Assert.Equal("running", claimed.State);
        Assert.True(await sut.CompleteAsync(key, owner, claimed.Fence, "result", unitOfWork: null, CancellationToken.None));

        AnalysisRecoveryClaim? stored = await sut.ReadAsync(key, CancellationToken.None);
        Assert.NotNull(stored);
        Assert.Equal("succeeded", stored.State);
        Assert.Equal("result", stored.ResultReference);
        Assert.Null(stored.Owner);
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(work => work.SupportsExternalTransaction).Returns(false);
        Assert.True(await sut.IsCurrentAsync(key, Version, "result", unitOfWork.Object, CancellationToken.None));
        Assert.Null(await sut.ReadImmediateAuthorityGraphPredecessorAsync(key.Scope, key.RunId, 2, CancellationToken.None));
    }

    [Fact]
    public async Task Claim_does_not_steal_a_live_or_succeeded_stage()
    {
        (InMemoryAnalysisRecoveryRepository sut, AnalysisRecoveryStageKey key, Guid owner) = CreateSut();
        AnalysisRecoveryClaim first = await sut.ClaimAsync(key, Version, owner, 30, 3, CancellationToken.None);
        AnalysisRecoveryClaim live = await sut.ClaimAsync(key, Version, Guid.NewGuid(), 30, 3, CancellationToken.None);
        Assert.Equal(first.Fence, live.Fence);
        Assert.Equal(owner, live.Owner);
        Assert.True(await sut.CompleteAsync(key, owner, first.Fence, "result", unitOfWork: null, CancellationToken.None));
        AnalysisRecoveryClaim afterSuccess = await sut.ClaimAsync(key, Version, Guid.NewGuid(), 30, 3, CancellationToken.None);
        Assert.Equal("succeeded", afterSuccess.State);
        Assert.Equal("result", afterSuccess.ResultReference);
    }

    [Fact]
    public async Task Release_retryable_then_reclaim_increments_the_fence()
    {
        (InMemoryAnalysisRecoveryRepository sut, AnalysisRecoveryStageKey key, Guid owner) = CreateSut();
        AnalysisRecoveryClaim first = await sut.ClaimAsync(key, Version, owner, 30, 3, CancellationToken.None);
        Assert.True(await sut.ReleaseAsync(key, owner, first.Fence, retryable: true, CancellationToken.None));
        Guid nextOwner = Guid.NewGuid();
        AnalysisRecoveryClaim reclaimed = await sut.ClaimAsync(key, Version, nextOwner, 30, 3, CancellationToken.None);
        Assert.Equal("running", reclaimed.State);
        Assert.True(reclaimed.Fence > first.Fence);
        Assert.Equal(nextOwner, reclaimed.Owner);
        Assert.False(await sut.CompleteAsync(key, owner, first.Fence, "stale", unitOfWork: null, CancellationToken.None));
        Assert.True(await sut.RenewAsync(key, nextOwner, reclaimed.Fence, 30, CancellationToken.None));
    }

    [Fact]
    public async Task Authority_input_replacement_clears_the_prior_result()
    {
        (InMemoryAnalysisRecoveryRepository sut, AnalysisRecoveryStageKey key, Guid owner) = CreateSut("authority");
        AnalysisRecoveryClaim first = await sut.ClaimForAuthorityInputsAsync(key, Version, owner, 30, 3, CancellationToken.None);
        Assert.True(await sut.CompleteAsync(key, owner, first.Fence, "old", unitOfWork: null, CancellationToken.None));
        AnalysisRecoveryClaim replaced = await sut.ClaimForAuthorityInputsAsync(
            key, OtherVersion, Guid.NewGuid(), 30, 3, CancellationToken.None);
        Assert.Equal(OtherVersion, replaced.InputVersion);
        Assert.Null(replaced.ResultReference);
        await Assert.ThrowsAsync<ArgumentException>(() => sut.ClaimForAuthorityInputsAsync(
            key with { Pipeline = "securenow" }, OtherVersion, owner, 30, 3, CancellationToken.None));
    }

    [Fact]
    public async Task Coverage_reason_must_be_allowlisted_and_foreign_scope_is_rejected()
    {
        (InMemoryAnalysisRecoveryRepository sut, AnalysisRecoveryStageKey key, Guid owner) = CreateSut();
        AnalysisRecoveryClaim claimed = await sut.ClaimAsync(key, Version, owner, 30, 3, CancellationToken.None);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            sut.ReleaseWithCoverageReasonAsync(key, owner, claimed.Fence, "not-a-reason", CancellationToken.None));
        Assert.True(await sut.ReleaseWithCoverageReasonAsync(
            key, owner, claimed.Fence, "incomplete_findings", CancellationToken.None));
        AnalysisRecoveryClaim? failed = await sut.ReadAsync(key, CancellationToken.None);
        Assert.Equal("failed", failed?.State);
        Assert.Equal("incomplete_findings", failed?.CoverageReason);
        AnalysisRecoveryStageKey foreign = key with
        {
            Scope = ProjectScopeKey.Create(Guid.NewGuid(), key.Scope.WorkspaceId, key.Scope.ProjectId)
        };
        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.ReadAsync(foreign, CancellationToken.None));
        CancellationToken canceled = new(canceled: true);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sut.ReadAsync(key, canceled));
    }

    private static (InMemoryAnalysisRecoveryRepository Sut, AnalysisRecoveryStageKey Key, Guid Owner) CreateSut(
        string pipeline = "securenow")
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };
        Mock<IScopeContextProvider> scopes = new();
        scopes.Setup(provider => provider.GetCurrentScope()).Returns(scope);
        AnalysisRecoveryStageKey key = new(ProjectScopeKey.From(scope), pipeline, Guid.NewGuid(), "job");

        return (new InMemoryAnalysisRecoveryRepository(scopes.Object), key, Guid.NewGuid());
    }
}
