using ArchLucid.Contracts.Drafts;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Repositories;

using FluentAssertions;

using Moq;

namespace ArchLucid.Persistence.Tests.Caching;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class CachingDraftRequestRepositoryTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Conditional_thread_binding_evicts_cache_after_success_or_stale_rejection(bool succeeds)
    {
        DraftRequestResponse expected = new()
        {
            DraftId = Guid.NewGuid(), TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(), Status = DraftRequestStatus.Drafting,
        };
        ScopeContext scope = new()
        {
            TenantId = expected.TenantId, WorkspaceId = expected.WorkspaceId, ProjectId = expected.ProjectId,
        };
        Guid thread = Guid.NewGuid();
        Mock<IDraftRequestRepository> inner = new(MockBehavior.Strict);
        inner.Setup(r => r.TryBindConversationThreadAsync(expected, thread, CancellationToken.None))
            .ReturnsAsync(succeeds ? expected : null);
        string key = HotPathCacheKeys.DraftRequest(scope, expected.DraftId);
        Mock<IHotPathReadCache> cache = new(MockBehavior.Strict);
        cache.Setup(c => c.RemoveAsync(key, CancellationToken.None)).Returns(Task.CompletedTask);
        CachingDraftRequestRepository repository = new(inner.Object, cache.Object);

        DraftRequestResponse? result = await repository.TryBindConversationThreadAsync(expected, thread, CancellationToken.None);

        result.Should().BeSameAs(succeeds ? expected : null);
        cache.Verify(c => c.RemoveAsync(key, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_evicts_the_draft_when_the_caller_cancels_after_a_successful_write()
    {
        using CancellationTokenSource request = new();
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Guid draftId = Guid.NewGuid();
        DraftRequestDocument document = new() { FreeTextIntent = "Updated draft" };
        DraftRequestResponse updated = new() { DraftId = draftId, Document = document };
        Mock<IDraftRequestRepository> inner = new(MockBehavior.Strict);
        inner.Setup(r => r.UpdateAsync(scope.TenantId, scope.WorkspaceId, scope.ProjectId,
                draftId, DraftRequestStatus.Drafting, document, null, null, request.Token, null, null))
            .Callback(request.Cancel).ReturnsAsync(updated);
        string cacheKey = HotPathCacheKeys.DraftRequest(scope, draftId);
        Mock<IHotPathReadCache> cache = new(MockBehavior.Strict);
        cache.Setup(c => c.RemoveAsync(cacheKey, It.IsAny<CancellationToken>()))
            .Returns((string _, CancellationToken token) =>
                token.IsCancellationRequested ? Task.FromCanceled(token) : Task.CompletedTask);
        CachingDraftRequestRepository repository = new(inner.Object, cache.Object);

        DraftRequestResponse? result = await repository.UpdateAsync(scope.TenantId, scope.WorkspaceId, scope.ProjectId,
            draftId, DraftRequestStatus.Drafting, document, null, null, request.Token);

        result.Should().BeSameAs(updated);
        cache.Verify(c => c.RemoveAsync(cacheKey, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task GetAsync_cache_miss_invokes_inner_and_returns_draft()
    {
        Guid tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Guid workspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        Guid projectId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        Guid draftId = Guid.Parse("cf9ddef7-3a8b-4e10-aebb-79302e7c691c");
        DraftRequestResponse expected = new() { DraftId = draftId, Status = DraftRequestStatus.Drafting };

        Mock<IDraftRequestRepository> inner = new();
        inner
            .Setup(r => r.GetAsync(
                tenantId,
                workspaceId,
                projectId,
                draftId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        CachingDraftRequestRepository sut = new(inner.Object, new FactoryInvokingHotPathReadCache());

        DraftRequestResponse? actual = await sut.GetAsync(
            tenantId,
            workspaceId,
            projectId,
            draftId,
            CancellationToken.None);

        actual.Should().BeSameAs(expected);
        inner.Verify(
            r => r.GetAsync(
                tenantId,
                workspaceId,
                projectId,
                draftId,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Access_bound_reads_bypass_a_warm_unversioned_draft_cache(bool revisionStillCurrent)
    {
        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();
        Guid draftId = Guid.NewGuid();
        DateTime authorizedRevision = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        DraftRequestResponse cached = new()
        {
            DraftId = draftId,
            UpdatedUtc = authorizedRevision.AddMinutes(-1),
            Document = new() { FreeTextIntent = "Previously cached draft" },
        };
        DraftRequestResponse exactRevision = new()
        {
            DraftId = draftId,
            UpdatedUtc = authorizedRevision,
            Document = new() { FreeTextIntent = "Authorization-bound draft" },
        };
        DraftRequestAccessMetadata metadata = new(
            draftId, tenantId, workspaceId, projectId, null, "operator", null, null, authorizedRevision);

        Mock<IDraftRequestRepository> inner = new(MockBehavior.Strict);
        inner.Setup(r => r.GetAsync(tenantId, workspaceId, projectId, draftId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cached);
        inner.Setup(r => r.GetAccessMetadataAsync(tenantId, workspaceId, projectId, draftId, CancellationToken.None))
            .ReturnsAsync(metadata);
        inner.Setup(r => r.GetAtAccessRevisionAsync(
                tenantId, workspaceId, projectId, draftId, authorizedRevision, CancellationToken.None))
            .ReturnsAsync(revisionStillCurrent ? exactRevision : null);
        HybridHotPathReadCache cache = HybridHotPathCacheTestFactory.Create(new HotPathCacheOptions());
        CachingDraftRequestRepository repository = new(inner.Object, cache);

        (await repository.GetAsync(tenantId, workspaceId, projectId, draftId, CancellationToken.None))
            .Should().NotBeNull();
        (await repository.GetAsync(tenantId, workspaceId, projectId, draftId, CancellationToken.None))!
            .UpdatedUtc.Should().Be(cached.UpdatedUtc);
        (await repository.GetAccessMetadataAsync(tenantId, workspaceId, projectId, draftId, CancellationToken.None))
            .Should().BeEquivalentTo(metadata);
        DraftRequestResponse? actual = await repository.GetAtAccessRevisionAsync(
            tenantId, workspaceId, projectId, draftId, authorizedRevision, CancellationToken.None);

        if (revisionStillCurrent)
        {
            actual.Should().NotBeNull();
            actual!.Should().BeEquivalentTo(exactRevision);
        }
        else
        {
            actual.Should().BeNull();
        }

        inner.Verify(r => r.GetAsync(tenantId, workspaceId, projectId, draftId, It.IsAny<CancellationToken>()), Times.Once);
        inner.Verify(r => r.GetAccessMetadataAsync(tenantId, workspaceId, projectId, draftId, CancellationToken.None), Times.Once);
        inner.Verify(r => r.GetAtAccessRevisionAsync(
            tenantId, workspaceId, projectId, draftId, authorizedRevision, CancellationToken.None), Times.Once);
        inner.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HardDeleteTerminalDraftsBatchAsync_evicts_deleted_draft_from_scoped_cache()
    {
        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();
        InMemoryDraftRequestRepository inner = new();
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(new HotPathCacheOptions());
        CachingDraftRequestRepository repo = new(inner, hotPath);
        DraftRequestDocument document = new() { FreeTextIntent = "Test draft" };

        DraftRequestResponse draft = await inner.CreateAsync(
            tenantId, workspaceId, projectId, "operator", document, CancellationToken.None);
        await inner.UpdateAsync(
            tenantId, workspaceId, projectId, draft.DraftId, DraftRequestStatus.Abandoned,
            document, null, null, CancellationToken.None);
        (await repo.GetAsync(tenantId, workspaceId, projectId, draft.DraftId, CancellationToken.None))
            .Should().NotBeNull();

        DraftIntakeReaperBatchResult batch = await repo.HardDeleteTerminalDraftsBatchAsync(
            DateTimeOffset.UtcNow.AddDays(1), 10, CancellationToken.None);

        batch.DeletedDraftIds.Should().Equal(draft.DraftId);
        (await repo.GetAsync(tenantId, workspaceId, projectId, draft.DraftId, CancellationToken.None))
            .Should().BeNull();
    }
}
