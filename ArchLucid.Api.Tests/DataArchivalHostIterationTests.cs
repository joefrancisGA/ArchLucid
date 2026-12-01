using ArchLucid.Core.Audit;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Host.Core.Hosted;
using ArchLucid.Persistence.Archival;
using ArchLucid.Persistence.Options;

using FluentAssertions;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Api.Tests;

/// <summary>
///     Unit tests for <see cref="DataArchivalHostIteration" /> audit emission on coordinator failure.
/// </summary>
[Trait("Category", "Unit")]
public sealed class DataArchivalHostIterationTests
{
    [SkippableFact]
    public async Task RunOnceAsync_when_disabled_does_not_resolve_coordinator()
    {
        Mock<IServiceScopeFactory> scopeFactory = new();
        DataArchivalOptions options = new()
        {
            Enabled = false
        };
        DataArchivalHostHealthState health = new();

        bool ok = await DataArchivalHostIteration.RunOnceAsync(
            scopeFactory.Object,
            options,
            NullLogger.Instance,
            health,
            CancellationToken.None);

        ok.Should().BeTrue();
        scopeFactory.Verify(f => f.CreateScope(), Times.Never);
    }

    [SkippableFact]
    public async Task RunOnceAsync_when_coordinator_throws_logs_audit_event()
    {
        Mock<IDataArchivalCoordinator> coordinator = new();
        coordinator
            .Setup(c => c.RunOnceAsync(It.IsAny<DataArchivalOptions>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("archival failed"));

        Mock<IAuditService> audit = new();
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IServiceProvider> spCoordinator = new();
        spCoordinator.Setup(sp => sp.GetService(typeof(IDataArchivalCoordinator))).Returns(coordinator.Object);
        spCoordinator.Setup(sp => sp.GetService(typeof(IOptionsMonitor<SqlTopologyOptions>)))
            .Returns(new FixedOptionsMonitor<SqlTopologyOptions>(new SqlTopologyOptions()));

        Mock<IServiceProvider> spAudit = new();
        spAudit.Setup(sp => sp.GetService(typeof(IAuditService))).Returns(audit.Object);

        Mock<IServiceScope> scopeCoordinator = new();
        scopeCoordinator.Setup(s => s.ServiceProvider).Returns(spCoordinator.Object);

        Mock<IServiceScope> scopeAudit = new();
        scopeAudit.Setup(s => s.ServiceProvider).Returns(spAudit.Object);

        Queue<IServiceScope> scopes = new();
        scopes.Enqueue(scopeCoordinator.Object);
        scopes.Enqueue(scopeAudit.Object);

        Mock<IServiceScopeFactory> scopeFactory = new();
        scopeFactory.Setup(f => f.CreateScope()).Returns(scopes.Dequeue);

        DataArchivalOptions options = new()
        {
            Enabled = true
        };
        DataArchivalHostHealthState health = new();

        bool ok = await DataArchivalHostIteration.RunOnceAsync(
            scopeFactory.Object,
            options,
            NullLogger.Instance,
            health,
            CancellationToken.None);

        ok.Should().BeFalse();

        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.DataArchivalHostLoopFailed),
                It.IsAny<CancellationToken>()),
            Times.Once);

        HealthStatus status = health.Evaluate(true).Status;
        status.Should().Be(HealthStatus.Degraded);
    }

    [SkippableFact]
    public async Task RunOnceAsync_when_coordinator_succeeds_marks_health_healthy()
    {
        Mock<IDataArchivalCoordinator> coordinator = new();
        coordinator
            .Setup(c => c.RunOnceAsync(It.IsAny<DataArchivalOptions>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IServiceProvider> spCoordinator = new();
        spCoordinator.Setup(sp => sp.GetService(typeof(IDataArchivalCoordinator))).Returns(coordinator.Object);
        spCoordinator.Setup(sp => sp.GetService(typeof(IOptionsMonitor<SqlTopologyOptions>)))
            .Returns(new FixedOptionsMonitor<SqlTopologyOptions>(new SqlTopologyOptions()));

        Mock<IServiceScope> scopeCoordinator = new();
        scopeCoordinator.Setup(s => s.ServiceProvider).Returns(spCoordinator.Object);

        Mock<IServiceScopeFactory> scopeFactory = new();
        scopeFactory.Setup(f => f.CreateScope()).Returns(scopeCoordinator.Object);

        DataArchivalOptions options = new()
        {
            Enabled = true
        };
        DataArchivalHostHealthState health = new();

        bool ok = await DataArchivalHostIteration.RunOnceAsync(
            scopeFactory.Object,
            options,
            NullLogger.Instance,
            health,
            CancellationToken.None);

        ok.Should().BeTrue();
        HealthStatus status = health.Evaluate(true).Status;
        status.Should().Be(HealthStatus.Healthy);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Per_tenant_archival_requires_explicit_scope_before_coordinator_or_failure_audit(bool hasScope)
    {
        Guid tenant = Guid.NewGuid();
        using IDisposable? boundary = hasScope ? AmbientScopeContext.Push(new ScopeContext { TenantId = tenant }) : null;
        var coordinator = new Mock<IDataArchivalCoordinator>(MockBehavior.Strict);
        if (hasScope)
        {
            coordinator.Setup(c => c.RunOnceAsync(It.IsAny<DataArchivalOptions>(), CancellationToken.None))
                .Callback(() => Assert.Equal(tenant, AmbientScopeContext.CurrentOverride?.TenantId))
                .Returns(Task.CompletedTask);
        }
        var audit = new Mock<IAuditService>(MockBehavior.Strict);
        ServiceCollection services = new();
        services.Configure<SqlTopologyOptions>(options => options.Mode = SqlTopologyMode.SystemWithPerTenantCatalogs);
        services.AddSingleton(coordinator.Object);
        services.AddSingleton(audit.Object);
        await using ServiceProvider provider = services.BuildServiceProvider();
        var health = new DataArchivalHostHealthState();

        bool ok = await DataArchivalHostIteration.RunOnceAsync(
            provider.GetRequiredService<IServiceScopeFactory>(), new DataArchivalOptions { Enabled = true },
            NullLogger.Instance, health, CancellationToken.None);

        Assert.Equal(hasScope, ok);
        Assert.Equal(hasScope ? HealthStatus.Healthy : HealthStatus.Degraded, health.Evaluate(true).Status);
        coordinator.Verify(c => c.RunOnceAsync(It.IsAny<DataArchivalOptions>(), CancellationToken.None),
            hasScope ? Times.Once() : Times.Never());
        audit.VerifyNoOtherCalls();
    }
}
