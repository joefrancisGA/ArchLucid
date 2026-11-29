using System.Data;
using System.Data.SqlTypes;

using ArchLucid.Contracts.Drafts;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Caching;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Repositories;
using ArchLucid.Persistence.Tests.Support;

using Dapper;
using FluentAssertions;

using Moq;

using static ArchLucid.Persistence.Tests.ArchitectureIdentityBackfillPagingTestData;

namespace ArchLucid.Persistence.Tests;

[Trait("Category", "Unit")]
public sealed class ArchitectureIdentityBackfillPagingTests
{
    [Fact]
    public async Task Run_pages_use_exclusive_SQL_GUID_order_and_remain_scoped()
    {
        ScopeContext scope = NewScope();
        InMemoryRunRepository store = new();
        IRunRepository repository = new CachingRunRepository(store, Mock.Of<IHotPathReadCache>(MockBehavior.Strict));
        (Guid first, Guid second) = OppositelyOrderedIds();
        Guid third = Guid.NewGuid();
        await store.SaveAsync(Run(scope, second, Timestamp), CancellationToken.None);
        await store.SaveAsync(Run(scope, first, Timestamp), CancellationToken.None);
        await store.SaveAsync(Run(scope, third, Timestamp.AddTicks(1)), CancellationToken.None);

        foreach (ScopeContext foreign in OtherScopes(scope))
            await store.SaveAsync(Run(foreign, Guid.NewGuid(), Timestamp.AddTicks(2)), CancellationToken.None);

        RunRecord archived = Run(scope, Guid.NewGuid(), Timestamp.AddTicks(2));
        archived.ArchivedUtc = Timestamp.AddDays(1);
        await store.SaveAsync(archived, CancellationToken.None);
        RunRecord linked = Run(scope, Guid.NewGuid(), Timestamp.AddTicks(2));
        linked.ArchitectureId = Guid.NewGuid();
        await store.SaveAsync(linked, CancellationToken.None);

        await AssertRunPagesAsync(repository, scope, first, second, third);
    }

    [Fact]
    public async Task Draft_pages_forward_the_cursor_and_remain_scoped_after_mutation()
    {
        ScopeContext scope = NewScope();
        InMemoryDraftRequestRepository store = new();
        IDraftRequestRepository repository = new CachingDraftRequestRepository(
            store, Mock.Of<IHotPathReadCache>(MockBehavior.Strict));
        DraftRequestResponse[] expected = [await CreateAsync(scope), await CreateAsync(scope), await CreateAsync(scope)];
        expected = expected.OrderBy(draft => draft.CreatedUtc).ThenBy(draft => new SqlGuid(draft.DraftId)).ToArray();
        foreach (ScopeContext foreign in OtherScopes(scope))
            await CreateAsync(foreign);

        (DateTime CreatedUtc, Guid DraftId)? after = null;
        foreach (DraftRequestResponse draft in expected)
        {
            DraftRequestResponse actual = (await ReadAsync(1, after, CancellationToken.None)).Should().ContainSingle().Subject;
            actual.DraftId.Should().Be(draft.DraftId);
            after = (actual.CreatedUtc, actual.DraftId);
            // Advance from the same key even after its row no longer matches the null-identity filter.
            (await store.SetArchitectureIdAsync(scope.TenantId, scope.WorkspaceId, scope.ProjectId,
                actual.DraftId, Guid.NewGuid(), CancellationToken.None)).Should().BeTrue();
        }

        (await ReadAsync(1, after, CancellationToken.None)).Should().BeEmpty();
        (await ReadAsync(0, null, CancellationToken.None)).Should().BeEmpty();
        (await ReadAsync(-1, after, CancellationToken.None)).Should().BeEmpty();
        Func<Task> canceled = async () => await ReadAsync(1, after, new CancellationToken(true));
        await canceled.Should().ThrowAsync<OperationCanceledException>();

        Task<DraftRequestResponse> CreateAsync(ScopeContext s) => store.CreateAsync(
            s.TenantId, s.WorkspaceId, s.ProjectId, "operator",
            new DraftRequestDocument { FreeTextIntent = "Legacy draft." }, CancellationToken.None);

        Task<IReadOnlyList<DraftRequestResponse>> ReadAsync(int take, (DateTime, Guid)? cursor, CancellationToken ct) =>
            repository.ListWithNullArchitectureIdAsync(scope.TenantId, scope.WorkspaceId, scope.ProjectId, take, cursor, ct);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Nonpositive_take_and_cancellation_do_not_open_a_SQL_connection(int take)
    {
        ScopeContext scope = NewScope();
        ISqlConnectionFactory factory = Mock.Of<ISqlConnectionFactory>(MockBehavior.Strict);
        IRunRepository runs = new SqlRunRepository(
            factory, Mock.Of<IAuthorityRunListConnectionFactory>(MockBehavior.Strict),
            Mock.Of<ArchLucid.Core.Tenancy.ITenantRepository>(MockBehavior.Strict));
        IDraftRequestRepository drafts = new DapperDraftRequestRepository(factory);
        (DateTime, Guid) after = (Timestamp, Guid.NewGuid());
        CancellationToken canceled = new(true);

        (await runs.ListWithNullArchitectureIdAsync(scope, take, after, CancellationToken.None)).Should().BeEmpty();
        (await drafts.ListWithNullArchitectureIdAsync(scope.TenantId, scope.WorkspaceId, scope.ProjectId, take, after,
            CancellationToken.None)).Should().BeEmpty();

        Func<Task> readRuns = () => runs.ListWithNullArchitectureIdAsync(scope, 1, after, canceled);
        Func<Task> readDrafts = () => drafts.ListWithNullArchitectureIdAsync(
            scope.TenantId, scope.WorkspaceId, scope.ProjectId, 1, after, canceled);
        await readRuns.Should().ThrowAsync<OperationCanceledException>();
        await readDrafts.Should().ThrowAsync<OperationCanceledException>();
    }
}

[Collection(nameof(SqlServerPersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
public sealed class ArchitectureIdentityBackfillPagingSqlIntegrationTests(SqlServerPersistenceFixture fixture)
{
    [SkippableFact]
    public async Task Run_and_draft_pages_preserve_scope_SQL_GUID_order_and_datetime2_precision()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
        ScopeContext scope = NewScope();
        ScopeContext[] foreign = OtherScopes(scope);
        TestSqlConnectionFactory factory = new(fixture.ConnectionString);
        IRunRepository runs = SqlRunRepositoryTestFactory.Create(factory, new TestAuthorityRunListConnectionFactory(factory));
        IDraftRequestRepository drafts = new DapperDraftRequestRepository(factory);
        (Guid first, Guid second) = OppositelyOrderedIds();
        Guid third = Guid.NewGuid();
        await using var connection = await factory.CreateOpenConnectionAsync(CancellationToken.None);

        foreach (Guid tenantId in new[] { scope.TenantId, foreign[0].TenantId })
        {
            await connection.ExecuteAsync(
                "INSERT INTO dbo.Tenants (Id, Name, Slug, Tier) VALUES (@Id, @Slug, @Slug, N'Standard');",
                new { Id = tenantId, Slug = "backfill-" + tenantId.ToString("N") });
        }

        await SeedAsync(scope, second, Timestamp);
        await SeedAsync(scope, first, Timestamp);
        await SeedAsync(scope, third, Timestamp.AddTicks(1));
        foreach (ScopeContext other in foreign)
            await SeedAsync(other, Guid.NewGuid(), Timestamp.AddTicks(2));

        await AssertRunPagesAsync(runs, scope, first, second, third);

        (DateTime CreatedUtc, Guid DraftId)? after = null;
        foreach (Guid id in new[] { first, second, third })
        {
            DraftRequestResponse row = (await ReadDraftsAsync(after)).Should().ContainSingle().Subject;
            row.DraftId.Should().Be(id);
            row.CreatedUtc.Should().Be(id == third ? Timestamp.AddTicks(1) : Timestamp);
            after = (row.CreatedUtc, row.DraftId);
        }

        (await ReadDraftsAsync(after)).Should().BeEmpty();

        Task<IReadOnlyList<DraftRequestResponse>> ReadDraftsAsync((DateTime, Guid)? cursor) =>
            drafts.ListWithNullArchitectureIdAsync(scope.TenantId, scope.WorkspaceId, scope.ProjectId, 1, cursor,
                CancellationToken.None);

        async Task SeedAsync(ScopeContext s, Guid id, DateTime createdUtc)
        {
            await runs.SaveAsync(Run(s, id, createdUtc), CancellationToken.None);
            // Use datetime2(7) explicitly so the fixture does not depend on the run write parameter precision.
            DynamicParameters args = new(new { Id = id, s.TenantId, s.WorkspaceId, s.ProjectId });
            args.Add("CreatedUtc", createdUtc, DbType.DateTime2, scale: 7);
            await connection.ExecuteAsync(
                """
                UPDATE dbo.Runs SET CreatedUtc = @CreatedUtc
                WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ScopeProjectId = @ProjectId AND RunId = @Id;
                INSERT INTO dbo.DraftRequests
                    (DraftId, TenantId, WorkspaceId, ProjectId, CreatedByUserId, Status, DocumentJson, CreatedUtc, UpdatedUtc)
                VALUES (@Id, @TenantId, @WorkspaceId, @ProjectId, N'operator', N'Drafting', N'{}', @CreatedUtc, @CreatedUtc);
                """, args);
        }
    }
}

internal static class ArchitectureIdentityBackfillPagingTestData
{
    internal static readonly DateTime Timestamp = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddTicks(1);

    internal static ScopeContext NewScope() =>
        new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };

    internal static ScopeContext[] OtherScopes(ScopeContext scope) =>
    [
        new() { TenantId = Guid.NewGuid(), WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId },
        new() { TenantId = scope.TenantId, WorkspaceId = Guid.NewGuid(), ProjectId = scope.ProjectId },
        new() { TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = Guid.NewGuid() },
    ];

    internal static (Guid First, Guid Second) OppositelyOrderedIds()
    {
        byte[] bytes = Guid.NewGuid().ToByteArray();
        bytes[3] = 1; // The first Guid field dominates Guid.CompareTo.
        bytes[10] = 0; // Byte 10 dominates SQL uniqueidentifier / SqlGuid comparison.
        Guid first = new(bytes);
        bytes[3] = 0;
        bytes[10] = 1;
        Guid second = new(bytes);
        first.CompareTo(second).Should().BePositive();
        new SqlGuid(first).CompareTo(new SqlGuid(second)).Should().BeNegative();
        return (first, second);
    }

    internal static RunRecord Run(ScopeContext scope, Guid id, DateTime createdUtc) => new()
    {
        RunId = id,
        TenantId = scope.TenantId,
        WorkspaceId = scope.WorkspaceId,
        ScopeProjectId = scope.ProjectId,
        ProjectId = "architecture-backfill",
        CreatedUtc = createdUtc,
    };

    internal static async Task AssertRunPagesAsync(IRunRepository runs, ScopeContext scope, Guid first, Guid second, Guid third)
    {
        (DateTime CreatedUtc, Guid RunId)? after = null;
        foreach (Guid id in new[] { first, second, third })
        {
            RunRecord row = (await runs.ListWithNullArchitectureIdAsync(scope, 1, after, CancellationToken.None))
                .Should().ContainSingle().Subject;
            row.RunId.Should().Be(id);
            row.CreatedUtc.Should().Be(id == third ? Timestamp.AddTicks(1) : Timestamp);
            after = (row.CreatedUtc, row.RunId);
        }

        (await runs.ListWithNullArchitectureIdAsync(scope, 1, after, CancellationToken.None)).Should().BeEmpty();
    }
}
