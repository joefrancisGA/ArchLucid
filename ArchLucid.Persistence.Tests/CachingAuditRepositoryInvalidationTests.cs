using System.Data;

using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Audit;

using Moq;

namespace ArchLucid.Persistence.Tests;

/// <summary>
///     Ensures audit appends bump the scope revision stamp so first-page list caches refresh before TTL expiry
///     (TB-581).
/// </summary>
[Trait("Suite", "Core")]
public sealed class CachingAuditRepositoryInvalidationTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GetFilteredAsync_with_non_utc_date_bound_bypasses_cache(bool useLowerBound)
    {
        CountingAuditRepository inner = new(new InMemoryAuditRepository());
        CachingAuditRepository repo = new(inner, HybridHotPathCacheTestFactory.Create(new HotPathCacheOptions()));
        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();
        DateTime bound = new(2026, 3, 20, 12, 0, 0, DateTimeKind.Unspecified);
        AuditEventFilter filter = useLowerBound ? new() { FromUtc = bound } : new() { ToUtc = bound };

        await repo.GetFilteredAsync(tenantId, workspaceId, projectId, filter, CancellationToken.None);
        await repo.GetFilteredAsync(tenantId, workspaceId, projectId, filter, CancellationToken.None);

        inner.GetFilteredAsyncCallCount.Should().Be(2);
    }

    [Fact]
    public async Task AppendAsync_invalidates_after_standalone_write_even_if_caller_cancels()
    {
        using CancellationTokenSource cancellation = new();
        AuditEvent entry = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        ScopeContext scope = new() { TenantId = entry.TenantId, WorkspaceId = entry.WorkspaceId, ProjectId = entry.ProjectId };
        string revisionKey = HotPathCacheKeys.AuditListScopeRevision(scope);
        TaskCompletionSource committed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<IAuditRepository> inner = new();
        inner.Setup(repository => repository.AppendAsync(entry, cancellation.Token, null, null))
            .Returns(committed.Task);
        Mock<IHotPathReadCache> cache = new();
        cache.Setup(store => store.GetOrCreateAsync(
                revisionKey, It.IsAny<Func<CancellationToken, Task<RunListScopeRevisionState?>>>(),
                It.IsAny<CancellationToken>(), It.IsAny<int?>()))
            .Returns((string _, Func<CancellationToken, Task<RunListScopeRevisionState?>> factory, CancellationToken ct, int? _) =>
                ct.IsCancellationRequested ? Task.FromCanceled<RunListScopeRevisionState?>(ct) : factory(ct));
        cache.Setup(store => store.RemoveAsync(revisionKey, CancellationToken.None))
            .Returns(Task.CompletedTask);
        CachingAuditRepository repository = new(inner.Object, cache.Object);

        Task pending = repository.AppendAsync(entry, cancellation.Token);
        try
        {
            cache.VerifyNoOtherCalls();
            pending.IsCompleted.Should().BeFalse();
        }
        finally
        {
            cancellation.Cancel();
            committed.TrySetResult();
        }
        await pending;

        cache.Verify(store => store.RemoveAsync(revisionKey, CancellationToken.None), Times.Once);
        cache.Verify(store => store.GetOrCreateAsync(
            revisionKey, It.IsAny<Func<CancellationToken, Task<RunListScopeRevisionState?>>>(),
            CancellationToken.None, It.IsAny<int?>()), Times.Exactly(2));
    }

    [Fact]
    public async Task AppendAsync_keeps_committed_write_successful_when_cache_eviction_fails()
    {
        AuditEvent entry = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Mock<IAuditRepository> inner = new();
        inner.Setup(repository => repository.AppendAsync(entry, CancellationToken.None, null, null))
            .Returns(Task.CompletedTask);
        Mock<IHotPathReadCache> cache = new();
        cache.Setup(store => store.GetOrCreateAsync(
                It.IsAny<string>(), It.IsAny<Func<CancellationToken, Task<RunListScopeRevisionState?>>>(),
                CancellationToken.None, It.IsAny<int?>()))
            .ReturnsAsync(new RunListScopeRevisionState { Revision = 0 });
        cache.Setup(store => store.RemoveAsync(It.IsAny<string>(), CancellationToken.None))
            .ThrowsAsync(new InvalidOperationException("Cache unavailable."));
        CachingAuditRepository repository = new(inner.Object, cache.Object);

        await repository.AppendAsync(entry, CancellationToken.None);

        inner.Verify(store => store.AppendAsync(entry, CancellationToken.None, null, null), Times.Once);
        cache.Verify(store => store.RemoveAsync(It.IsAny<string>(), CancellationToken.None), Times.Once);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AppendAsync_enlisted_run_started_preserves_sql_outcome_without_touching_cache(bool failSql)
    {
        AuditEvent entry = new()
        {
            EventType = AuditEventTypes.RunStarted,
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        IDbConnection connection = Mock.Of<IDbConnection>();
        IDbTransaction transaction = Mock.Of<IDbTransaction>();
        var sqlError = new InvalidOperationException("SQL append failed.");
        Mock<IAuditRepository> inner = new();
        inner.Setup(repository => repository.AppendAsync(entry, CancellationToken.None, connection, transaction))
            .Returns(() => failSql ? Task.FromException(sqlError) : Task.CompletedTask);
        Mock<IHotPathReadCache> cache = new(MockBehavior.Strict);
        CachingAuditRepository repository = new(inner.Object, cache.Object);

        if (failSql)
        {
            InvalidOperationException actual = await Assert.ThrowsAsync<InvalidOperationException>(
                () => repository.AppendAsync(entry, CancellationToken.None, connection, transaction));
            Assert.Same(sqlError, actual);
        }
        else
        {
            await repository.AppendAsync(entry, CancellationToken.None, connection, transaction);
        }

        inner.Verify(store => store.AppendAsync(entry, CancellationToken.None, connection, transaction), Times.Once);
        cache.VerifyNoOtherCalls();
    }

    [SkippableFact]
    public async Task AppendAsync_refreshes_cached_GetFilteredAsync_first_page()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryAuditRepository inner = new();
        CachingAuditRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();
        DateTime now = TimeProvider.System.UtcNowDateTime();

        AuditEvent first = new()
        {
            EventId = Guid.NewGuid(),
            EventType = AuditEventTypes.RunStarted,
            ActorUserId = "user-1",
            ActorUserName = "User One",
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ProjectId = projectId,
            OccurredUtc = now.AddMinutes(-1),
        };

        await inner.AppendAsync(first, CancellationToken.None);

        AuditEventFilter filter = new() { Take = 10 };

        IReadOnlyList<AuditEvent> beforeSecondAppend =
            await repo.GetFilteredAsync(tenantId, workspaceId, projectId, filter, CancellationToken.None);

        beforeSecondAppend.Select(e => e.EventId).Should().Equal(first.EventId);

        AuditEvent second = new()
        {
            EventId = Guid.NewGuid(),
            EventType = AuditEventTypes.RunStarted,
            ActorUserId = "user-2",
            ActorUserName = "User Two",
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ProjectId = projectId,
            OccurredUtc = now,
        };

        await repo.AppendAsync(second, CancellationToken.None);

        IReadOnlyList<AuditEvent> afterSecondAppend =
            await repo.GetFilteredAsync(tenantId, workspaceId, projectId, filter, CancellationToken.None);

        afterSecondAppend.Select(e => e.EventId).Should().Equal(second.EventId, first.EventId);
    }

    [SkippableFact]
    public async Task AppendAsync_write_churn_reuses_first_page_cache_within_coalesce_window()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryAuditRepository inner = new();
        CountingAuditRepository counting = new(inner);
        CachingAuditRepository repo = new(counting, hotPath);

        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();
        DateTime now = TimeProvider.System.UtcNowDateTime();

        AuditEvent seed = new()
        {
            EventId = Guid.NewGuid(),
            EventType = AuditEventTypes.RunStarted,
            ActorUserId = "user-0",
            ActorUserName = "User Zero",
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ProjectId = projectId,
            OccurredUtc = now.AddMinutes(-5),
        };

        await inner.AppendAsync(seed, CancellationToken.None);

        AuditEventFilter filter = new() { Take = 10 };

        AuditEvent firstAppend = new()
        {
            EventId = Guid.NewGuid(),
            EventType = AuditEventTypes.RunStarted,
            ActorUserId = "user-1",
            ActorUserName = "User One",
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ProjectId = projectId,
            OccurredUtc = now.AddMinutes(-4),
        };

        await repo.AppendAsync(firstAppend, CancellationToken.None);

        await repo.GetFilteredAsync(tenantId, workspaceId, projectId, filter, CancellationToken.None);

        counting.GetFilteredAsyncCallCount.Should().Be(1);

        for (int i = 0; i < 5; i++)
        {
            AuditEvent churn = new()
            {
                EventId = Guid.NewGuid(),
                EventType = AuditEventTypes.RunStarted,
                ActorUserId = $"user-{i + 2}",
                ActorUserName = $"User {i + 2}",
                TenantId = tenantId,
                WorkspaceId = workspaceId,
                ProjectId = projectId,
                OccurredUtc = now.AddMinutes(-i),
            };

            await repo.AppendAsync(churn, CancellationToken.None);
        }

        for (int i = 0; i < 3; i++)
            await repo.GetFilteredAsync(tenantId, workspaceId, projectId, filter, CancellationToken.None);

        counting.GetFilteredAsyncCallCount.Should().Be(1);
    }

    [SkippableFact]
    public async Task GetFilteredAsync_with_keyset_cursor_bypasses_cache()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryAuditRepository inner = new();
        CachingAuditRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();
        DateTime now = TimeProvider.System.UtcNowDateTime();

        AuditEvent older = new()
        {
            EventId = Guid.NewGuid(),
            EventType = AuditEventTypes.RunStarted,
            ActorUserId = "user-1",
            ActorUserName = "User One",
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ProjectId = projectId,
            OccurredUtc = now.AddMinutes(-2),
        };

        AuditEvent newer = new()
        {
            EventId = Guid.NewGuid(),
            EventType = AuditEventTypes.RunStarted,
            ActorUserId = "user-2",
            ActorUserName = "User Two",
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ProjectId = projectId,
            OccurredUtc = now,
        };

        await inner.AppendAsync(older, CancellationToken.None);
        await inner.AppendAsync(newer, CancellationToken.None);

        AuditEventFilter firstPage = new() { Take = 1 };

        IReadOnlyList<AuditEvent> pageOne =
            await repo.GetFilteredAsync(tenantId, workspaceId, projectId, firstPage, CancellationToken.None);

        pageOne.Single().EventId.Should().Be(newer.EventId);

        AuditEventFilter secondPage = new()
        {
            Take = 1,
            BeforeUtc = newer.OccurredUtc,
            BeforeEventId = newer.EventId,
        };

        IReadOnlyList<AuditEvent> pageTwo =
            await repo.GetFilteredAsync(tenantId, workspaceId, projectId, secondPage, CancellationToken.None);

        pageTwo.Single().EventId.Should().Be(older.EventId);
    }

    private sealed class CountingAuditRepository(IAuditRepository inner) : IAuditRepository
    {
        private readonly IAuditRepository _inner = inner ?? throw new ArgumentNullException(nameof(inner));

        public int GetFilteredAsyncCallCount { get; private set; }

        public Task AppendAsync(
            AuditEvent auditEvent,
            CancellationToken ct,
            IDbConnection? connection = null,
            IDbTransaction? transaction = null)
            => _inner.AppendAsync(auditEvent, ct, connection, transaction);

        public Task<IReadOnlyList<AuditEvent>> GetByScopeAsync(
            Guid tenantId,
            Guid workspaceId,
            Guid projectId,
            int take,
            CancellationToken ct)
            => _inner.GetByScopeAsync(tenantId, workspaceId, projectId, take, ct);

        public async Task<IReadOnlyList<AuditEvent>> GetFilteredAsync(
            Guid tenantId,
            Guid workspaceId,
            Guid projectId,
            AuditEventFilter filter,
            CancellationToken ct)
        {
            GetFilteredAsyncCallCount++;

            return await _inner.GetFilteredAsync(tenantId, workspaceId, projectId, filter, ct);
        }

        public Task<int> CountFilteredAsync(
            Guid tenantId,
            Guid workspaceId,
            Guid projectId,
            AuditEventFilter filter,
            CancellationToken ct)
            => _inner.CountFilteredAsync(tenantId, workspaceId, projectId, filter, ct);

        public Task<IReadOnlyList<AuditEvent>> GetExportAsync(
            Guid tenantId,
            Guid workspaceId,
            Guid projectId,
            DateTime fromUtc,
            DateTime toUtc,
            int maxRows,
            CancellationToken ct)
            => _inner.GetExportAsync(tenantId, workspaceId, projectId, fromUtc, toUtc, maxRows, ct);

        public Task<IReadOnlyList<AuditEvent>> GetFilteredExportAsync(
            Guid tenantId,
            Guid workspaceId,
            Guid projectId,
            AuditEventFilter filter,
            CancellationToken ct)
            => _inner.GetFilteredExportAsync(tenantId, workspaceId, projectId, filter, ct);

        public IAsyncEnumerable<AuditEvent> StreamFilteredExportAsync(
            Guid tenantId,
            Guid workspaceId,
            Guid projectId,
            AuditEventFilter filter,
            CancellationToken ct)
            => _inner.StreamFilteredExportAsync(tenantId, workspaceId, projectId, filter, ct);
    }
}
