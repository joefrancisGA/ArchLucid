using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Options;
using ArchLucid.Persistence.Tenancy;

using FluentAssertions;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Persistence.Tests.Tenancy;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SqlArchitectureProjectRetentionPurgeServiceTests
{
    [Fact]
    public async Task PurgeExpiredAsync_checks_later_tenants_after_a_failure_and_restores_the_caller_scope()
    {
        TenantRecord first = new() { Id = Guid.NewGuid(), Name = "first-test-tenant" };
        TenantRecord second = new() { Id = Guid.NewGuid(), Name = "second-test-tenant" };
        var tenants = new Mock<ITenantRepository>(MockBehavior.Strict);
        tenants.Setup(repository => repository.ListAsync(CancellationToken.None)).ReturnsAsync(
            [new TenantRecord { Id = Guid.Empty }, first, new TenantRecord { Id = ScopeIds.DefaultTenant }, second]);
        var connections = new Mock<ITenantSqlConnectionFactory>(MockBehavior.Strict);
        List<Guid> selectedTenants = [];
        connections.Setup(factory => factory.CreateOpenConnectionAsync(CancellationToken.None))
            .Callback(() => selectedTenants.Add(AmbientScopeContext.CurrentOverride!.TenantId))
            .ThrowsAsync(new InvalidOperationException("Stop after recording the selected tenant."));
        var caller = new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid() };
        using IDisposable boundary = AmbientScopeContext.Push(caller);

        SqlArchitectureProjectRetentionPurgeService purge = CreateService(tenants.Object, connections.Object);

        (await purge.PurgeExpiredAsync(DateTimeOffset.UtcNow, CancellationToken.None)).Should().BeEmpty();
        selectedTenants.Should().Equal(first.Id, second.Id);
        AmbientScopeContext.CurrentOverride.Should().BeSameAs(caller);
    }

    [Fact]
    public async Task PurgeExpiredAsync_preserves_requested_cancellation_while_opening_a_selected_catalog()
    {
        TenantRecord tenant = new() { Id = Guid.NewGuid(), Name = "canceled-test-tenant" };
        using CancellationTokenSource cancellation = new();
        var tenants = new Mock<ITenantRepository>(MockBehavior.Strict);
        tenants.Setup(repository => repository.ListAsync(cancellation.Token)).ReturnsAsync([tenant]);
        var connections = new Mock<ITenantSqlConnectionFactory>(MockBehavior.Strict);
        connections.Setup(factory => factory.CreateOpenConnectionAsync(cancellation.Token))
            .Returns(() =>
            {
                AmbientScopeContext.CurrentOverride!.TenantId.Should().Be(tenant.Id);
                cancellation.Cancel();
                return Task.FromCanceled<SqlConnection>(cancellation.Token);
            });

        SqlArchitectureProjectRetentionPurgeService purge = CreateService(tenants.Object, connections.Object);
        Func<Task> run = () => purge.PurgeExpiredAsync(DateTimeOffset.UtcNow, cancellation.Token);

        await run.Should().ThrowAsync<OperationCanceledException>();
        AmbientScopeContext.CurrentOverride.Should().BeNull();
    }

    private static SqlArchitectureProjectRetentionPurgeService CreateService(
        ITenantRepository tenants,
        ITenantSqlConnectionFactory connections) =>
        new(connections, tenants,
            new FixedOptionsMonitor<SqlTopologyOptions>(new() { Mode = SqlTopologyMode.SystemWithPerTenantCatalogs }),
            NullLogger<SqlArchitectureProjectRetentionPurgeService>.Instance);
}
