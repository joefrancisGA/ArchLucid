using System.Data;

using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Host.Core.Configuration;
using ArchLucid.Host.Core.DataConsistency;
using ArchLucid.Host.Core.Jobs;
using ArchLucid.Persistence.Data.Infrastructure;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Host.Core.Tests.DataConsistency;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class DataConsistencyOrphanProbeScopeTests
{
    [Theory]
    [InlineData("missing")]
    [InlineData("empty")]
    [InlineData("development-default")]
    public async Task Per_tenant_probe_rejects_untrusted_scope_before_any_connection_is_requested(string scopeKind)
    {
        using IDisposable? lease = scopeKind == "missing" ? null : AmbientScopeContext.Push(new ScopeContext
        {
            TenantId = scopeKind == "empty" ? Guid.Empty : ScopeIds.DefaultTenant,
        });
        var connectionFactory = new Mock<IDbConnectionFactory>(MockBehavior.Strict);
        var subject = CreateSubject(connectionFactory.Object, SqlTopologyMode.SystemWithPerTenantCatalogs);

        await Assert.ThrowsAsync<TenantIsolationException>(() => subject.RunOnceAsync(CancellationToken.None));
        connectionFactory.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(SqlTopologyMode.SingleCatalog)]
    [InlineData(SqlTopologyMode.SystemWithPerTenantCatalogs)]
    public async Task Enabled_sql_probe_uses_only_the_product_open_with_the_original_cancellation_token(SqlTopologyMode mode)
    {
        using IDisposable? lease = mode == SqlTopologyMode.SystemWithPerTenantCatalogs
            ? AmbientScopeContext.Push(new ScopeContext { TenantId = Guid.NewGuid() })
            : null;
        using CancellationTokenSource cancellation = new();
        var connectionFactory = new Mock<IDbConnectionFactory>(MockBehavior.Strict);
        InvalidOperationException stopBeforeQuery = new("Stop at the verified product routing boundary.");
        connectionFactory.Setup(factory => factory.CreateOpenTenantConnectionAsync(cancellation.Token))
            .Returns(Task.FromException<IDbConnection>(stopBeforeQuery));
        var subject = CreateSubject(connectionFactory.Object, mode);

        Assert.Same(stopBeforeQuery, await Assert.ThrowsAsync<InvalidOperationException>(
            () => subject.RunOnceAsync(cancellation.Token)));
        connectionFactory.Verify(factory => factory.CreateOpenTenantConnectionAsync(cancellation.Token), Times.Once);
        connectionFactory.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("Sql", false)]
    [InlineData("InMemory", true)]
    public async Task Disabled_or_memory_only_probe_never_requests_a_connection(string storage, bool enabled)
    {
        var connectionFactory = new Mock<IDbConnectionFactory>(MockBehavior.Strict);
        var subject = CreateSubject(connectionFactory.Object, SqlTopologyMode.SystemWithPerTenantCatalogs, storage, enabled);

        await subject.RunOnceAsync(CancellationToken.None);
        connectionFactory.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Offloaded_probe_does_not_report_a_successful_scan_when_job_scope_is_missing()
    {
        var connectionFactory = new Mock<IDbConnectionFactory>(MockBehavior.Strict);
        var executor = CreateSubject(connectionFactory.Object, SqlTopologyMode.SystemWithPerTenantCatalogs);
        var job = new OrphanProbeArchLucidJob(executor, NullLogger<OrphanProbeArchLucidJob>.Instance);

        Assert.Equal(ArchLucidJobExitCodes.JobFailure, await job.RunOnceAsync(CancellationToken.None));
        connectionFactory.VerifyNoOtherCalls();
    }

    private static DataConsistencyOrphanProbeExecutor CreateSubject(
        IDbConnectionFactory factory, SqlTopologyMode mode, string storage = "Sql", bool enabled = true) => new(
        Monitor(new DataConsistencyProbeOptions { OrphanProbeEnabled = enabled }),
        Monitor(new DataConsistencyEnforcementOptions()),
        Monitor(new SqlTopologyOptions { Mode = mode }),
        factory,
        Microsoft.Extensions.Options.Options.Create(new ArchLucidOptions { StorageProvider = storage }),
        Mock.Of<IServiceScopeFactory>(MockBehavior.Strict),
        NullLogger<DataConsistencyOrphanProbeExecutor>.Instance);

    private static IOptionsMonitor<T> Monitor<T>(T value) where T : class
    {
        var monitor = new Mock<IOptionsMonitor<T>>(MockBehavior.Strict);
        monitor.SetupGet(options => options.CurrentValue).Returns(value);
        return monitor.Object;
    }
}
