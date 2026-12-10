using System.Data;

using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Architecture;
using ArchLucid.Persistence.Connections;

using FluentAssertions;

using Moq;

using Xunit;

namespace ArchLucid.Persistence.Tests.Architecture;

[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
public sealed class SqlArchitectureInventoryBindingRepositoryEnlistmentTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
    };

    [Fact]
    public async Task UpsertAsync_rejects_connection_without_transaction()
    {
        SqlArchitectureInventoryBindingRepository repository = new(Mock.Of<ISqlConnectionFactory>());
        ArchitectureInventoryBindingRecord record = SampleRecord();

        Func<Task> act = () => repository.UpsertAsync(
            record,
            CancellationToken.None,
            Mock.Of<IDbConnection>(),
            transaction: null);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*both be provided*");
    }

    [Fact]
    public async Task TryDeleteByArchitectureIdAsync_rejects_transaction_without_connection()
    {
        SqlArchitectureInventoryBindingRepository repository = new(Mock.Of<ISqlConnectionFactory>());

        Func<Task> act = () => repository.TryDeleteByArchitectureIdAsync(
            Scope,
            Guid.Parse("44444444-4444-4444-4444-444444444444"),
            CancellationToken.None,
            connection: null,
            Mock.Of<IDbTransaction>());

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*both be provided*");
    }

    private static ArchitectureInventoryBindingRecord SampleRecord() =>
        new()
        {
            ArchitectureId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
            TenantId = Scope.TenantId,
            WorkspaceId = Scope.WorkspaceId,
            ScopeProjectId = Scope.ProjectId,
            SnapshotId = Guid.Parse("55555555-5555-5555-5555-555555555555"),
            BoundBy = "tester",
            BoundUtc = DateTime.UtcNow,
        };
}
