using System.Data;

using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scim;
using ArchLucid.Core.Scim.Models;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Authorization;
using ArchLucid.Persistence.Scim;
using ArchLucid.Persistence.Tenancy;

using FluentAssertions;

using Moq;

namespace ArchLucid.Persistence.Tests.Caching;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class CachingReferenceDataRepositoryTests
{
    [Fact]
    public async Task CustomRole_ListAssignmentsForUserAsync_hits_inner_once_across_reads()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryCustomRoleRepository inner = new();
        CachingCustomRoleRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();
        Guid userId = Guid.NewGuid();
        CustomRoleRecord role = await inner.CreateAsync(
            new CustomRoleRecord
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "Ops",
                Permissions = ["runs:read"],
                CreatedUtc = TimeProvider.System.GetUtcNow(),
                UpdatedUtc = TimeProvider.System.GetUtcNow(),
            },
            CancellationToken.None);

        await inner.AssignAsync(
            new UserCustomRoleAssignmentRecord
            {
                TenantId = tenantId,
                UserId = userId,
                CustomRoleId = role.Id,
                AssignedUtc = TimeProvider.System.GetUtcNow(),
            },
            CancellationToken.None);

        IReadOnlyList<CustomRoleAssignmentWithRole> first =
            await repo.ListAssignmentsForUserAsync(tenantId, userId, CancellationToken.None);
        IReadOnlyList<CustomRoleAssignmentWithRole> second =
            await repo.ListAssignmentsForUserAsync(tenantId, userId, CancellationToken.None);

        first.Should().HaveCount(1);
        second.Should().HaveCount(1);
        second[0].Role.Permissions.Should().Equal("runs:read");
    }

    [Fact]
    public async Task CustomRole_UpdateAsync_invalidates_assignment_cache()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryCustomRoleRepository inner = new();
        CachingCustomRoleRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();
        Guid userId = Guid.NewGuid();
        CustomRoleRecord role = await repo.CreateAsync(
            new CustomRoleRecord
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "Ops",
                Permissions = ["runs:read"],
                CreatedUtc = TimeProvider.System.GetUtcNow(),
                UpdatedUtc = TimeProvider.System.GetUtcNow(),
            },
            CancellationToken.None);

        await repo.AssignAsync(
            new UserCustomRoleAssignmentRecord
            {
                TenantId = tenantId,
                UserId = userId,
                CustomRoleId = role.Id,
                AssignedUtc = TimeProvider.System.GetUtcNow(),
            },
            CancellationToken.None);

        _ = await repo.ListAssignmentsForUserAsync(tenantId, userId, CancellationToken.None);

        await repo.UpdateAsync(
            new CustomRoleRecord
            {
                Id = role.Id,
                TenantId = tenantId,
                Name = "Ops",
                Permissions = ["runs:read", "runs:write"],
                IsSystem = role.IsSystem,
                CreatedUtc = role.CreatedUtc,
                UpdatedUtc = TimeProvider.System.GetUtcNow(),
            },
            CancellationToken.None);

        IReadOnlyList<CustomRoleAssignmentWithRole> after =
            await repo.ListAssignmentsForUserAsync(tenantId, userId, CancellationToken.None);

        after.Single().Role.Permissions.Should().BeEquivalentTo(["runs:read", "runs:write"]);
    }

    [Fact]
    public async Task CustomRole_UpdateAsync_bumps_tenant_revision_after_caller_cancels()
    {
        using CancellationTokenSource request = new();
        CustomRoleRecord role = new()
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            Name = "Updated role name",
        };
        Mock<ICustomRoleRepository> inner = new(MockBehavior.Strict);
        inner.Setup(repo => repo.UpdateAsync(role, request.Token))
            .Callback(request.Cancel)
            .ReturnsAsync(role);

        string revisionKey = HotPathCacheKeys.CustomRoleTenantRevision(role.TenantId);
        Mock<IHotPathReadCache> cache = new(MockBehavior.Strict);
        cache.Setup(value => value.RemoveAsync(revisionKey, It.IsAny<CancellationToken>()))
            .Returns((string _, CancellationToken token) =>
                token.IsCancellationRequested ? Task.FromCanceled(token) : Task.CompletedTask);
        cache.Setup(value => value.GetOrCreateAsync(
                revisionKey,
                It.IsAny<Func<CancellationToken, Task<RunListScopeRevisionState?>>>(),
                CancellationToken.None,
                null))
            .Returns((string _, Func<CancellationToken, Task<RunListScopeRevisionState?>> factory,
                CancellationToken token, int? _) => factory(token));
        CachingCustomRoleRepository repository = new(inner.Object, cache.Object);

        CustomRoleRecord result = await repository.UpdateAsync(role, request.Token);

        result.Should().BeSameAs(role);
        cache.Verify(value => value.RemoveAsync(revisionKey, CancellationToken.None), Times.Once);
        cache.Verify(value => value.GetOrCreateAsync(
            revisionKey,
            It.IsAny<Func<CancellationToken, Task<RunListScopeRevisionState?>>>(),
            CancellationToken.None,
            null), Times.Once);
    }

    [Fact]
    public async Task CustomRole_AssignAsync_invalidates_tenant_cache_when_enlisted()
    {
        Guid tenantId = Guid.NewGuid();
        UserCustomRoleAssignmentRecord assignment = new()
        {
            TenantId = tenantId,
            UserId = Guid.NewGuid(),
            CustomRoleId = Guid.NewGuid(),
            AssignedUtc = DateTimeOffset.UtcNow,
            AssignedByActorId = "test-actor",
        };

        Mock<IDbConnection> connection = new();
        Mock<IDbTransaction> transaction = new();
        transaction.SetupGet(t => t.Connection).Returns(connection.Object);

        Mock<ICustomRoleRepository> inner = new(MockBehavior.Strict);
        inner.Setup(repo => repo.AssignAsync(
                assignment,
                It.IsAny<CancellationToken>(),
                connection.Object,
                transaction.Object))
            .Returns(Task.CompletedTask);

        string revisionKey = HotPathCacheKeys.CustomRoleTenantRevision(tenantId);
        Mock<IHotPathReadCache> cache = new(MockBehavior.Strict);
        cache.Setup(value => value.RemoveAsync(revisionKey, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        cache.Setup(value => value.GetOrCreateAsync(
                revisionKey,
                It.IsAny<Func<CancellationToken, Task<RunListScopeRevisionState?>>>(),
                CancellationToken.None,
                null))
            .Returns((string _, Func<CancellationToken, Task<RunListScopeRevisionState?>> factory,
                CancellationToken token, int? _) => factory(token));

        CachingCustomRoleRepository repository = new(inner.Object, cache.Object);

        await repository.AssignAsync(assignment, CancellationToken.None, connection.Object, transaction.Object);

        cache.Verify(value => value.RemoveAsync(revisionKey, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task ScimUser_DeactivateAsync_invalidates_both_keys_after_caller_cancels()
    {
        using CancellationTokenSource request = new();
        Guid tenantId = Guid.NewGuid();
        const string externalId = "directory-user";
        InMemoryScimUserRepository backing = new();
        ScimUserRecord prior = await backing.InsertAsync(
            tenantId, externalId, "user@example.com", null, true, null,
            ScimResolvedRoleOrigin.Manual, CancellationToken.None);
        Guid userId = prior.Id;

        Mock<IScimUserRepository> inner = new(MockBehavior.Strict);
        inner.Setup(repo => repo.GetByIdAsync(tenantId, userId, request.Token)).ReturnsAsync(prior);
        inner.Setup(repo => repo.DeactivateAsync(tenantId, userId, request.Token)).Returns(async () =>
        {
            await backing.DeactivateAsync(tenantId, userId, request.Token);
            request.Cancel();
        });

        Mock<IHotPathReadCache> cache = new(MockBehavior.Strict);
        cache.Setup(value => value.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((string _, CancellationToken token) =>
                token.IsCancellationRequested ? Task.FromCanceled(token) : Task.CompletedTask);
        CachingScimUserRepository repo = new(inner.Object, cache.Object);

        await repo.DeactivateAsync(tenantId, userId, request.Token);

        cache.Verify(value => value.RemoveAsync(HotPathCacheKeys.ScimUserById(tenantId, userId), CancellationToken.None), Times.Once);
        cache.Verify(value => value.RemoveAsync(HotPathCacheKeys.ScimUserByExternalId(tenantId, externalId), CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task ScimUser_GetByExternalIdAsync_uses_cache_until_replace()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryScimUserRepository inner = new();
        CachingScimUserRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();
        ScimUserRecord created = await repo.InsertAsync(
            tenantId,
            "ext-1",
            "user@example.com",
            "User",
            active: true,
            resolvedRole: "Reader",
            ScimResolvedRoleOrigin.Manual,
            CancellationToken.None);

        ScimUserRecord? first = await repo.GetByExternalIdAsync(tenantId, "ext-1", CancellationToken.None);
        ScimUserRecord? second = await repo.GetByExternalIdAsync(tenantId, "ext-1", CancellationToken.None);

        first.Should().NotBeNull();
        second.Should().NotBeNull();
        second!.Id.Should().Be(created.Id);

        await repo.ReplaceAsync(
            tenantId,
            created.Id,
            "ext-2",
            "user@example.com",
            "User",
            active: true,
            resolvedRole: "Reader",
            ScimResolvedRoleOrigin.Manual,
            CancellationToken.None);

        ScimUserRecord? oldKey = await repo.GetByExternalIdAsync(tenantId, "ext-1", CancellationToken.None);
        ScimUserRecord? newKey = await repo.GetByExternalIdAsync(tenantId, "ext-2", CancellationToken.None);

        oldKey.Should().BeNull();
        newKey.Should().NotBeNull();
        newKey!.ExternalId.Should().Be("ext-2");
    }

    [Fact]
    public async Task Tenant_GetByIdUncachedAsync_bypasses_the_cache()
    {
        Guid tenantId = Guid.NewGuid();
        TenantRecord expected = new() { Id = tenantId };
        Mock<ITenantRepository> inner = new(MockBehavior.Strict);
        inner.Setup(repository => repository.GetByIdUncachedAsync(tenantId, CancellationToken.None))
            .ReturnsAsync(expected);
        Mock<IHotPathReadCache> cache = new(MockBehavior.Strict);
        CachingTenantRepository repository = new(inner.Object, cache.Object);

        (await repository.GetByIdUncachedAsync(tenantId, CancellationToken.None)).Should().BeSameAs(expected);
        cache.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Tenant_GetByIdAsync_invalidates_on_suspend()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryTenantRepository inner = new();
        CachingTenantRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();
        await inner.InsertTenantAsync(
            tenantId,
            "Acme",
            "acme",
            TenantTier.Standard,
            entraTenantId: null,
            dataRegion: "eastus",
            CancellationToken.None);

        TenantRecord? first = await repo.GetByIdAsync(tenantId, CancellationToken.None);
        first.Should().NotBeNull();
        first!.SuspendedUtc.Should().BeNull();

        await repo.SuspendTenantAsync(tenantId, CancellationToken.None);

        TenantRecord? after = await repo.GetByIdAsync(tenantId, CancellationToken.None);
        after.Should().NotBeNull();
        after!.SuspendedUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_refreshes_after_upsert()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().BeNull();

        await repo.UpsertAsync(tenantId, "feature.x", "on", CancellationToken.None);

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("on");
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("on");
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_refreshes_after_upsert_when_setting_key_casing_differs()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        (await repo.TryGetAsync(tenantId, "Feature.X", CancellationToken.None)).Should().BeNull();

        await repo.UpsertAsync(tenantId, "feature.x", "on", CancellationToken.None);

        (await repo.TryGetAsync(tenantId, "Feature.X", CancellationToken.None)).Should().Be("on");
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_returns_null_after_delete()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.x", "on", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("on");

        await repo.DeleteAsync(tenantId, "feature.x", CancellationToken.None);

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_returns_null_after_delete_when_setting_key_casing_differs()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.x", "on", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "Feature.X", CancellationToken.None)).Should().Be("on");

        await repo.DeleteAsync(tenantId, "Feature.X", CancellationToken.None);

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_returns_null_after_concurrent_delete_on_same_key()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.x", "on", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("on");

        Task firstDeleteTask = repo.DeleteAsync(tenantId, "feature.x", CancellationToken.None);
        Task secondDeleteTask = repo.DeleteAsync(tenantId, "feature.x", CancellationToken.None);

        await Task.WhenAll(firstDeleteTask, secondDeleteTask);

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_returns_null_after_second_delete_on_already_absent_key()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.x", "cached", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("cached");

        await repo.DeleteAsync(tenantId, "feature.x", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().BeNull();

        await repo.DeleteAsync(tenantId, "feature.x", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_returns_null_after_delete_on_absent_key_without_poisoning_other_cached_keys()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.a", "alpha", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.a", CancellationToken.None)).Should().Be("alpha");

        await repo.DeleteAsync(tenantId, "feature.b", CancellationToken.None);

        (await repo.TryGetAsync(tenantId, "feature.b", CancellationToken.None)).Should().BeNull();
        (await repo.TryGetAsync(tenantId, "feature.a", CancellationToken.None)).Should().Be("alpha");
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_reflects_upsert_when_read_started_before_write_completed()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        DelayedTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();
        inner.ArmDelayUntilReleased();

        Task<string?> readTask = repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None);

        await repo.UpsertAsync(tenantId, "feature.x", "on", CancellationToken.None);

        inner.Release();

        (await readTask).Should().Be("on");
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_reflects_upsert_after_cached_miss_before_generation_bump()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        DelayedUpsertTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().BeNull();

        inner.ArmUpsertDelayUntilReleased();
        Task upsertTask = repo.UpsertAsync(tenantId, "feature.x", "on", CancellationToken.None);

        await inner.WaitUntilUpsertPersistedAsync();

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("on");

        inner.ReleaseUpsert();

        await upsertTask;
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_reflects_upsert_after_cached_hit_before_generation_bump()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        DelayedUpsertTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.x", "on", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("on");

        inner.ArmSingleUpsertReleaseBlock();
        Task upsertTask = repo.UpsertAsync(tenantId, "feature.x", "off", CancellationToken.None);

        await inner.WaitUntilUpsertPersistedAsync();

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("off");

        inner.ReleaseUpsert();

        await upsertTask;
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_reflects_delete_when_read_started_before_delete_completed()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        DelayedTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.x", "on", CancellationToken.None);
        inner.ArmDelayUntilReleased();

        Task<string?> readTask = repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None);

        await repo.DeleteAsync(tenantId, "feature.x", CancellationToken.None);

        inner.Release();

        (await readTask).Should().BeNull();
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_reflects_second_upsert_while_first_upsert_wrapper_still_in_flight()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        DelayedUpsertTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.x", "initial", CancellationToken.None);

        inner.ArmSingleUpsertReleaseBlock();
        Task firstUpsertTask = repo.UpsertAsync(tenantId, "feature.x", "first", CancellationToken.None);

        await inner.WaitUntilUpsertPersistedAsync();

        Task secondUpsertTask = repo.UpsertAsync(tenantId, "feature.x", "second", CancellationToken.None);
        await secondUpsertTask;

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("second");

        inner.ReleaseUpsert();

        await firstUpsertTask;

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("second");
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_reflects_second_upsert_after_first_upsert_loses_write_in_flight_flag()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        DelayedUpsertTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.x", "initial", CancellationToken.None);

        inner.ArmSingleUpsertReleaseBlock();
        Task firstUpsertTask = repo.UpsertAsync(tenantId, "feature.x", "first", CancellationToken.None);

        await inner.WaitUntilUpsertPersistedAsync();

        await repo.UpsertAsync(tenantId, "feature.x", "second", CancellationToken.None);

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("second");

        inner.ReleaseUpsert();

        await firstUpsertTask;

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("second");
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_reflects_upsert_after_delete_loses_write_in_flight_flag()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        DelayedDeleteTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.x", "on", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("on");

        inner.ArmDeleteDelayUntilReleased();
        Task deleteTask = repo.DeleteAsync(tenantId, "feature.x", CancellationToken.None);

        inner.ReleaseBeforeDelete();

        await inner.WaitUntilDeletePersistedAsync();

        await repo.UpsertAsync(tenantId, "feature.x", "replacement", CancellationToken.None);

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("replacement");

        inner.ReleaseAfterDelete();

        await deleteTask;

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("replacement");
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_reflects_delete_after_cached_hit_before_generation_bump()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        DelayedDeleteTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.x", "on", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("on");

        inner.ArmDeleteDelayUntilReleased();
        Task deleteTask = repo.DeleteAsync(tenantId, "feature.x", CancellationToken.None);

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("on");

        inner.ReleaseBeforeDelete();

        await inner.WaitUntilDeletePersistedAsync();

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().BeNull();

        inner.ReleaseAfterDelete();

        await deleteTask;
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_reflects_reupsert_after_delete_without_cache_generation_reset()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.x", "on", CancellationToken.None);
        await repo.DeleteAsync(tenantId, "feature.x", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().BeNull();

        await repo.UpsertAsync(tenantId, "feature.x", "restored", CancellationToken.None);

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("restored");
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_returns_last_committed_value_when_upsert_fails_after_generation_bump()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        ThrowingUpsertTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.x", "committed", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("committed");

        inner.ThrowOnNextUpsert = true;

        Func<Task> act = () => repo.UpsertAsync(tenantId, "feature.x", "rejected", CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("committed");
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_returns_last_committed_value_when_delete_fails_after_generation_bump()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        ThrowingDeleteTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.x", "committed", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("committed");

        inner.ThrowOnNextDelete = true;

        Func<Task> act = () => repo.DeleteAsync(tenantId, "feature.x", CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("committed");
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_still_reads_committed_value_after_upsert_rejects_empty_tenant_id()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.x", "committed", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("committed");

        Func<Task> act = () => repo.UpsertAsync(Guid.Empty, "feature.x", "rejected", CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>();

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("committed");
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_still_reads_committed_value_after_delete_rejects_empty_tenant_id()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.x", "committed", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("committed");

        Func<Task> act = () => repo.DeleteAsync(Guid.Empty, "feature.x", CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>();

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("committed");
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_throws_when_setting_key_whitespace_only_without_poisoning_cache()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.x", "committed", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("committed");

        Func<Task> act = () => repo.TryGetAsync(tenantId, "   ", CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>();

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("committed");
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_throws_when_tenant_id_empty_without_poisoning_cached_tenant()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.x", "committed", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("committed");

        Func<Task> act = () => repo.TryGetAsync(Guid.Empty, "feature.x", CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>();

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("committed");
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_does_not_leak_cached_values_across_tenants()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantA = Guid.NewGuid();
        Guid tenantB = Guid.NewGuid();

        await repo.UpsertAsync(tenantA, "feature.x", "tenant-a", CancellationToken.None);
        (await repo.TryGetAsync(tenantA, "feature.x", CancellationToken.None)).Should().Be("tenant-a");
        (await repo.TryGetAsync(tenantB, "feature.x", CancellationToken.None)).Should().BeNull();

        await repo.UpsertAsync(tenantB, "feature.x", "tenant-b", CancellationToken.None);
        (await repo.TryGetAsync(tenantB, "feature.x", CancellationToken.None)).Should().Be("tenant-b");
        (await repo.TryGetAsync(tenantA, "feature.x", CancellationToken.None)).Should().Be("tenant-a");
    }

    [Fact]
    public async Task TenantSettings_RemoveTenantSettingAsync_does_not_evict_generation_stamped_cache_until_wrapper_write()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        InMemoryTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.x", "cached", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("cached");

        await HotPathCacheEviction.RemoveTenantSettingAsync(hotPath, tenantId, "feature.x", CancellationToken.None);

        await inner.UpsertAsync(tenantId, "feature.x", "mutated", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("cached");

        await repo.UpsertAsync(tenantId, "feature.x", "mutated", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("mutated");
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_serves_cached_value_after_inner_mutation_until_wrapper_write()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        DirectMutatingTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        await repo.UpsertAsync(tenantId, "feature.x", "cached", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("cached");

        await inner.Inner.UpsertAsync(tenantId, "feature.x", "mutated", CancellationToken.None);

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("cached");

        await repo.UpsertAsync(tenantId, "feature.x", "mutated", CancellationToken.None);
        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("mutated");
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_reflects_upsert_after_tryget_canceled_during_cold_cache_load()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        DelayedTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        inner.ArmDelayUntilReleased();

        using CancellationTokenSource cts = new();
        Task<string?> readTask = repo.TryGetAsync(tenantId, "feature.x", cts.Token);

        cts.Cancel();

        Func<Task> canceledRead = async () => await readTask;

        await canceledRead.Should().ThrowAsync<OperationCanceledException>();

        inner.Release();

        await repo.UpsertAsync(tenantId, "feature.x", "on", CancellationToken.None);

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("on");
    }

    [Fact]
    public async Task TenantSettings_TryGetAsync_reflects_upsert_after_cancel_when_upsert_ran_during_delayed_cold_load()
    {
        HotPathCacheOptions options = new() { AbsoluteExpirationSeconds = 3600 };
        HybridHotPathReadCache hotPath = HybridHotPathCacheTestFactory.Create(options);
        DelayedTenantSettingsRepository inner = new();
        CachingTenantSettingsRepository repo = new(inner, hotPath);

        Guid tenantId = Guid.NewGuid();

        inner.ArmDelayUntilReleased();

        using CancellationTokenSource cts = new();
        Task<string?> readTask = repo.TryGetAsync(tenantId, "feature.x", cts.Token);

        await repo.UpsertAsync(tenantId, "feature.x", "during-delay", CancellationToken.None);

        cts.Cancel();

        Func<Task> canceledRead = async () => await readTask;

        await canceledRead.Should().ThrowAsync<OperationCanceledException>();

        inner.Release();

        (await repo.TryGetAsync(tenantId, "feature.x", CancellationToken.None)).Should().Be("during-delay");
    }

    [Fact]
    public async Task HotPathCacheEviction_RemoveTenantAsync_removes_key()
    {
        Mock<IHotPathReadCache> cache = new();
        Guid tenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

        await HotPathCacheEviction.RemoveTenantAsync(cache.Object, tenantId, CancellationToken.None);

        cache.Verify(c => c.RemoveAsync(HotPathCacheKeys.TenantById(tenantId), CancellationToken.None), Times.Once);
    }
}

internal sealed class DelayedTenantSettingsRepository : ITenantSettingsRepository
{
    private readonly InMemoryTenantSettingsRepository _inner = new();

    private TaskCompletionSource? _releaseGate;

    public void ArmDelayUntilReleased() =>
        _releaseGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    public void Release()
    {
        TaskCompletionSource? gate = _releaseGate;

        if (gate is not null)
            gate.TrySetResult();
    }

    public async Task<string?> TryGetAsync(Guid tenantId, string settingKey, CancellationToken cancellationToken)
    {
        TaskCompletionSource? gate = _releaseGate;

        if (gate is not null)
            await gate.Task.WaitAsync(cancellationToken);

        return await _inner.TryGetAsync(tenantId, settingKey, cancellationToken);
    }

    public Task UpsertAsync(
        Guid tenantId,
        string settingKey,
        string settingValue,
        CancellationToken cancellationToken) =>
        _inner.UpsertAsync(tenantId, settingKey, settingValue, cancellationToken);

    public Task DeleteAsync(Guid tenantId, string settingKey, CancellationToken cancellationToken) =>
        _inner.DeleteAsync(tenantId, settingKey, cancellationToken);
}

internal sealed class DelayedDeleteTenantSettingsRepository : ITenantSettingsRepository
{
    private readonly InMemoryTenantSettingsRepository _inner = new();

    private TaskCompletionSource? _beforeDeleteGate;

    private TaskCompletionSource? _deletePersistedGate;

    private TaskCompletionSource? _afterDeleteGate;

    public void ArmDeleteDelayUntilReleased()
    {
        _beforeDeleteGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _deletePersistedGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _afterDeleteGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    public void ReleaseBeforeDelete()
    {
        TaskCompletionSource? gate = _beforeDeleteGate;

        if (gate is not null)
            gate.TrySetResult();
    }

    public Task WaitUntilDeletePersistedAsync()
    {
        TaskCompletionSource? gate = _deletePersistedGate;

        if (gate is null)
            throw new InvalidOperationException("Delete delay was not armed.");

        return gate.Task;
    }

    public void ReleaseAfterDelete()
    {
        TaskCompletionSource? gate = _afterDeleteGate;

        if (gate is not null)
            gate.TrySetResult();
    }

    public Task<string?> TryGetAsync(Guid tenantId, string settingKey, CancellationToken cancellationToken) =>
        _inner.TryGetAsync(tenantId, settingKey, cancellationToken);

    public Task UpsertAsync(
        Guid tenantId,
        string settingKey,
        string settingValue,
        CancellationToken cancellationToken) =>
        _inner.UpsertAsync(tenantId, settingKey, settingValue, cancellationToken);

    public async Task DeleteAsync(Guid tenantId, string settingKey, CancellationToken cancellationToken)
    {
        TaskCompletionSource? beforeGate = _beforeDeleteGate;

        if (beforeGate is not null)
            await beforeGate.Task.WaitAsync(cancellationToken);

        await _inner.DeleteAsync(tenantId, settingKey, cancellationToken);

        TaskCompletionSource? persistedGate = _deletePersistedGate;

        if (persistedGate is not null)
            persistedGate.TrySetResult();

        TaskCompletionSource? afterGate = _afterDeleteGate;

        if (afterGate is not null)
            await afterGate.Task.WaitAsync(cancellationToken);
    }
}

internal sealed class DelayedUpsertTenantSettingsRepository : ITenantSettingsRepository
{
    private readonly InMemoryTenantSettingsRepository _inner = new();

    private TaskCompletionSource? _upsertReleaseGate;

    private TaskCompletionSource? _upsertPersistedGate;

    private bool _blockReleaseOnCurrentUpsertOnly;

    private bool _releaseBlockConsumed;

    public void ArmUpsertDelayUntilReleased()
    {
        _upsertReleaseGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _upsertPersistedGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _blockReleaseOnCurrentUpsertOnly = false;
        _releaseBlockConsumed = false;
    }

    public void ArmSingleUpsertReleaseBlock()
    {
        _upsertReleaseGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _upsertPersistedGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _blockReleaseOnCurrentUpsertOnly = true;
        _releaseBlockConsumed = false;
    }

    public void ReleaseUpsert()
    {
        TaskCompletionSource? gate = _upsertReleaseGate;

        if (gate is not null)
            gate.TrySetResult();
    }

    public Task WaitUntilUpsertPersistedAsync()
    {
        TaskCompletionSource? gate = _upsertPersistedGate;

        if (gate is null)
            throw new InvalidOperationException("Upsert delay was not armed.");

        return gate.Task;
    }

    public Task<string?> TryGetAsync(Guid tenantId, string settingKey, CancellationToken cancellationToken) =>
        _inner.TryGetAsync(tenantId, settingKey, cancellationToken);

    public async Task UpsertAsync(
        Guid tenantId,
        string settingKey,
        string settingValue,
        CancellationToken cancellationToken)
    {
        await _inner.UpsertAsync(tenantId, settingKey, settingValue, cancellationToken);

        TaskCompletionSource? persistedGate = _upsertPersistedGate;

        if (persistedGate is not null)
            persistedGate.TrySetResult();

        TaskCompletionSource? releaseGate = _upsertReleaseGate;

        if (releaseGate is null)
            return;

        if (_blockReleaseOnCurrentUpsertOnly)
        {
            if (_releaseBlockConsumed)
                return;

            _releaseBlockConsumed = true;
        }

        await releaseGate.Task.WaitAsync(cancellationToken);
    }

    public Task DeleteAsync(Guid tenantId, string settingKey, CancellationToken cancellationToken) =>
        _inner.DeleteAsync(tenantId, settingKey, cancellationToken);
}

internal sealed class DirectMutatingTenantSettingsRepository : ITenantSettingsRepository
{
    public InMemoryTenantSettingsRepository Inner { get; } = new();

    public Task<string?> TryGetAsync(Guid tenantId, string settingKey, CancellationToken cancellationToken) =>
        Inner.TryGetAsync(tenantId, settingKey, cancellationToken);

    public Task UpsertAsync(
        Guid tenantId,
        string settingKey,
        string settingValue,
        CancellationToken cancellationToken) =>
        Inner.UpsertAsync(tenantId, settingKey, settingValue, cancellationToken);

    public Task DeleteAsync(Guid tenantId, string settingKey, CancellationToken cancellationToken) =>
        Inner.DeleteAsync(tenantId, settingKey, cancellationToken);
}

internal sealed class ThrowingUpsertTenantSettingsRepository : ITenantSettingsRepository
{
    private readonly InMemoryTenantSettingsRepository _inner = new();

    public bool ThrowOnNextUpsert
    {
        get;
        set;
    }

    public Task<string?> TryGetAsync(Guid tenantId, string settingKey, CancellationToken cancellationToken) =>
        _inner.TryGetAsync(tenantId, settingKey, cancellationToken);

    public Task UpsertAsync(
        Guid tenantId,
        string settingKey,
        string settingValue,
        CancellationToken cancellationToken)
    {
        if (ThrowOnNextUpsert)
        {
            ThrowOnNextUpsert = false;

            throw new InvalidOperationException("Simulated upsert failure.");
        }

        return _inner.UpsertAsync(tenantId, settingKey, settingValue, cancellationToken);
    }

    public Task DeleteAsync(Guid tenantId, string settingKey, CancellationToken cancellationToken) =>
        _inner.DeleteAsync(tenantId, settingKey, cancellationToken);
}

internal sealed class ThrowingDeleteTenantSettingsRepository : ITenantSettingsRepository
{
    private readonly InMemoryTenantSettingsRepository _inner = new();

    public bool ThrowOnNextDelete
    {
        get;
        set;
    }

    public Task<string?> TryGetAsync(Guid tenantId, string settingKey, CancellationToken cancellationToken) =>
        _inner.TryGetAsync(tenantId, settingKey, cancellationToken);

    public Task UpsertAsync(
        Guid tenantId,
        string settingKey,
        string settingValue,
        CancellationToken cancellationToken) =>
        _inner.UpsertAsync(tenantId, settingKey, settingValue, cancellationToken);

    public Task DeleteAsync(Guid tenantId, string settingKey, CancellationToken cancellationToken)
    {
        if (ThrowOnNextDelete)
        {
            ThrowOnNextDelete = false;

            throw new InvalidOperationException("Simulated delete failure.");
        }

        return _inner.DeleteAsync(tenantId, settingKey, cancellationToken);
    }
}
