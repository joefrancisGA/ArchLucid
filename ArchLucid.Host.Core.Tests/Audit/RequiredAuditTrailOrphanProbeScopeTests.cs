using System.Data;

using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Host.Core.Audit;
using ArchLucid.Host.Core.Configuration;
using ArchLucid.Host.Core.Jobs;
using ArchLucid.Persistence.Data.Infrastructure;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Host.Core.Tests.Audit;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class RequiredAuditTrailOrphanProbeScopeTests
{
    [Theory]
    [InlineData("missing")]
    [InlineData("empty")]
    [InlineData("development-default")]
    public async Task Per_tenant_probe_rejects_untrusted_job_scope_before_requesting_sql(string scopeKind)
    {
        using IDisposable? lease = scopeKind == "missing" ? null : AmbientScopeContext.Push(new ScopeContext
        {
            TenantId = scopeKind == "empty" ? Guid.Empty : ScopeIds.DefaultTenant,
        });
        var connections = new Mock<IDbConnectionFactory>(MockBehavior.Strict);
        var subject = CreateSubject(connections.Object, SqlTopologyMode.SystemWithPerTenantCatalogs);

        await Assert.ThrowsAsync<TenantIsolationException>(() => subject.RunOnceAsync(CancellationToken.None));
        connections.VerifyNoOtherCalls();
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
        var connections = new Mock<IDbConnectionFactory>(MockBehavior.Strict);
        InvalidOperationException stopBeforeQuery = new("Stop at the product connection boundary.");
        connections.Setup(factory => factory.CreateOpenTenantConnectionAsync(cancellation.Token))
            .Returns(Task.FromException<IDbConnection>(stopBeforeQuery));
        var subject = CreateSubject(connections.Object, mode);

        Assert.Same(stopBeforeQuery, await Assert.ThrowsAsync<InvalidOperationException>(
            () => subject.RunOnceAsync(cancellation.Token)));
        connections.Verify(factory => factory.CreateOpenTenantConnectionAsync(cancellation.Token), Times.Once);
        connections.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("Sql", false)]
    [InlineData("InMemory", true)]
    public async Task Disabled_or_memory_only_probe_never_requests_a_connection(string storage, bool enabled)
    {
        var connections = new Mock<IDbConnectionFactory>(MockBehavior.Strict);
        var subject = CreateSubject(connections.Object, SqlTopologyMode.SystemWithPerTenantCatalogs, storage, enabled);

        await subject.RunOnceAsync(CancellationToken.None);
        connections.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Offloaded_probe_reports_failure_when_no_tenant_was_selected()
    {
        var connections = new Mock<IDbConnectionFactory>(MockBehavior.Strict);
        var executor = CreateSubject(connections.Object, SqlTopologyMode.SystemWithPerTenantCatalogs);
        var job = new RequiredAuditTrailOrphanProbeArchLucidJob(executor,
            NullLogger<RequiredAuditTrailOrphanProbeArchLucidJob>.Instance);

        Assert.Equal(ArchLucidJobExitCodes.JobFailure, await job.RunOnceAsync(CancellationToken.None));
        connections.VerifyNoOtherCalls();
    }

    private static RequiredAuditTrailOrphanProbeExecutor CreateSubject(
        IDbConnectionFactory connections, SqlTopologyMode mode, string storage = "Sql", bool enabled = true) => new(
        Monitor(new RequiredAuditTrailProbeOptions { OrphanProbeEnabled = enabled }),
        Monitor(new SqlTopologyOptions { Mode = mode }),
        connections,
        Microsoft.Extensions.Options.Options.Create(new ArchLucidOptions { StorageProvider = storage }),
        NullLogger<RequiredAuditTrailOrphanProbeExecutor>.Instance);

    private static IOptionsMonitor<T> Monitor<T>(T value) where T : class
    {
        var monitor = new Mock<IOptionsMonitor<T>>(MockBehavior.Strict);
        monitor.SetupGet(o => o.CurrentValue).Returns(value);
        return monitor.Object;
    }
}
