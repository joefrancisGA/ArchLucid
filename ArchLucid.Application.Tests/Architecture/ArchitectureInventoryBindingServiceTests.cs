using System.Data;

using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.TestSupport;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class ArchitectureInventoryBindingServiceTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
    };

    private static readonly Guid ArchitectureId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid ForeignSnapshotId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    private static readonly Guid SnapshotId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");

    [Fact]
    public async Task AttachAsync_cross_tenant_snapshot_id_fails_closed_as_snapshot_not_found()
    {
        Mock<IArchitectureIdentityRepository> identities = CreateExistingArchitecture();
        Mock<IAzureInventorySnapshotRepository> snapshots = new();
        snapshots
            .Setup(repository => repository.TryGetBySnapshotIdAsync(Scope, ForeignSnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((AzureInventorySnapshotRecord?)null);

        Mock<IArchitectureInventoryBindingRepository> bindings = new();
        Mock<IAuditService> audit = new();

        ArchitectureInventoryBindingService sut = CreateSut(
            identities.Object,
            snapshots.Object,
            bindings.Object,
            ArchLucidUnitOfWorkTestDoubles.ExternalTransactionFactory(),
            audit.Object);

        ArchitectureInventoryBindingAttachResult result = await sut.AttachAsync(
            Scope,
            ArchitectureId,
            ForeignSnapshotId,
            "reviewer@example.com",
            CancellationToken.None);

        result.Status.Should().Be(ArchitectureInventoryBindingAttachStatus.SnapshotNotFound);
        bindings.Verify(
            repository => repository.UpsertAsync(
                It.IsAny<ArchitectureInventoryBindingRecord>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<IDbConnection?>(),
                It.IsAny<IDbTransaction?>()),
            Times.Never);
        audit.Verify(
            service => service.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<IArchLucidUnitOfWork>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task AttachAsync_sql_path_enlists_binding_and_required_audit_before_commit()
    {
        Mock<IArchitectureIdentityRepository> identities = CreateExistingArchitecture();
        Mock<IAzureInventorySnapshotRepository> snapshots = CreateSnapshot(SnapshotId);
        Mock<IArchitectureInventoryBindingRepository> bindings = new();
        Mock<IAuditService> audit = new();
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        Mock<IDbConnection> connection = new();
        Mock<IDbTransaction> transaction = new();
        List<string> sequence = [];

        transaction.SetupGet(t => t.Connection).Returns(connection.Object);
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(true);
        unitOfWork.SetupGet(u => u.Connection).Returns(connection.Object);
        unitOfWork.SetupGet(u => u.Transaction).Returns(transaction.Object);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);
        unitOfWork
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("commit"))
            .Returns(Task.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        bindings
            .Setup(repository => repository.UpsertAsync(
                It.IsAny<ArchitectureInventoryBindingRecord>(),
                It.IsAny<CancellationToken>(),
                connection.Object,
                transaction.Object))
            .Callback(() => sequence.Add("upsert"))
            .Returns(Task.CompletedTask);

        audit
            .Setup(service => service.LogAsync(
                It.IsAny<AuditEvent>(),
                unitOfWork.Object,
                It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("audit"))
            .Returns(Task.CompletedTask);

        ArchitectureInventoryBindingService sut = CreateSut(
            identities.Object,
            snapshots.Object,
            bindings.Object,
            factory.Object,
            audit.Object);

        ArchitectureInventoryBindingAttachResult result = await sut.AttachAsync(
            Scope,
            ArchitectureId,
            SnapshotId,
            "reviewer@example.com",
            CancellationToken.None);

        result.Status.Should().Be(ArchitectureInventoryBindingAttachStatus.Success);
        sequence.Should().Equal("upsert", "audit", "commit");
        audit.Verify(
            service => service.LogAsync(
                It.Is<AuditEvent>(eventRecord =>
                    eventRecord.EventType == AuditEventTypes.ArchitectureInventorySnapshotBound
                    && eventRecord.TenantId == Scope.TenantId),
                unitOfWork.Object,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task AttachAsync_sql_path_rolls_back_when_required_audit_fails()
    {
        Mock<IArchitectureIdentityRepository> identities = CreateExistingArchitecture();
        Mock<IAzureInventorySnapshotRepository> snapshots = CreateSnapshot(SnapshotId);
        Mock<IArchitectureInventoryBindingRepository> bindings = new();
        Mock<IAuditService> audit = new();
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        Mock<IDbConnection> connection = new();
        Mock<IDbTransaction> transaction = new();

        transaction.SetupGet(t => t.Connection).Returns(connection.Object);
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(true);
        unitOfWork.SetupGet(u => u.Connection).Returns(connection.Object);
        unitOfWork.SetupGet(u => u.Transaction).Returns(transaction.Object);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        bindings
            .Setup(repository => repository.UpsertAsync(
                It.IsAny<ArchitectureInventoryBindingRecord>(),
                It.IsAny<CancellationToken>(),
                connection.Object,
                transaction.Object))
            .Returns(Task.CompletedTask);

        audit
            .Setup(service => service.LogAsync(
                It.IsAny<AuditEvent>(),
                unitOfWork.Object,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit store unavailable"));

        ArchitectureInventoryBindingService sut = CreateSut(
            identities.Object,
            snapshots.Object,
            bindings.Object,
            factory.Object,
            audit.Object);

        Func<Task> act = () => sut.AttachAsync(
            Scope,
            ArchitectureId,
            SnapshotId,
            "reviewer@example.com",
            CancellationToken.None);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        unitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AttachAsync_in_memory_path_writes_then_required_audits()
    {
        Mock<IArchitectureIdentityRepository> identities = CreateExistingArchitecture();
        Mock<IAzureInventorySnapshotRepository> snapshots = CreateSnapshot(SnapshotId);
        Mock<IArchitectureInventoryBindingRepository> bindings = new();
        Mock<IAuditService> audit = new();

        bindings
            .Setup(repository => repository.UpsertAsync(
                It.IsAny<ArchitectureInventoryBindingRecord>(),
                It.IsAny<CancellationToken>(),
                null,
                null))
            .Returns(Task.CompletedTask);
        audit
            .Setup(service => service.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        ArchitectureInventoryBindingService sut = CreateSut(
            identities.Object,
            snapshots.Object,
            bindings.Object,
            ArchLucidUnitOfWorkTestDoubles.InMemoryModeFactory(),
            audit.Object);

        ArchitectureInventoryBindingAttachResult result = await sut.AttachAsync(
            Scope,
            ArchitectureId,
            SnapshotId,
            "reviewer@example.com",
            CancellationToken.None);

        result.Status.Should().Be(ArchitectureInventoryBindingAttachStatus.Success);
        result.Response!.IsBound.Should().BeTrue();
        result.Response.SnapshotId.Should().Be(SnapshotId);

        bindings.Verify(
            repository => repository.UpsertAsync(
                It.Is<ArchitectureInventoryBindingRecord>(record =>
                    record.ArchitectureId == ArchitectureId
                    && record.SnapshotId == SnapshotId
                    && record.TenantId == Scope.TenantId),
                It.IsAny<CancellationToken>(),
                null,
                null),
            Times.Once);
        audit.Verify(
            service => service.LogAsync(
                It.Is<AuditEvent>(eventRecord =>
                    eventRecord.EventType == AuditEventTypes.ArchitectureInventorySnapshotBound),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task TryDetachAsync_sql_path_enlists_delete_and_required_audit_before_commit()
    {
        Mock<IArchitectureIdentityRepository> identities = CreateExistingArchitecture();
        Mock<IAzureInventorySnapshotRepository> snapshots = new();
        Mock<IArchitectureInventoryBindingRepository> bindings = new();
        Mock<IAuditService> audit = new();
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        Mock<IDbConnection> connection = new();
        Mock<IDbTransaction> transaction = new();
        List<string> sequence = [];

        transaction.SetupGet(t => t.Connection).Returns(connection.Object);
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(true);
        unitOfWork.SetupGet(u => u.Connection).Returns(connection.Object);
        unitOfWork.SetupGet(u => u.Transaction).Returns(transaction.Object);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);
        unitOfWork
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("commit"))
            .Returns(Task.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);

        bindings
            .Setup(repository => repository.TryDeleteByArchitectureIdAsync(
                Scope,
                ArchitectureId,
                It.IsAny<CancellationToken>(),
                connection.Object,
                transaction.Object))
            .Callback(() => sequence.Add("delete"))
            .ReturnsAsync(true);

        audit
            .Setup(service => service.LogAsync(
                It.IsAny<AuditEvent>(),
                unitOfWork.Object,
                It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("audit"))
            .Returns(Task.CompletedTask);

        ArchitectureInventoryBindingService sut = CreateSut(
            identities.Object,
            snapshots.Object,
            bindings.Object,
            factory.Object,
            audit.Object);

        bool detached = await sut.TryDetachAsync(
            Scope,
            ArchitectureId,
            "reviewer@example.com",
            CancellationToken.None);

        detached.Should().BeTrue();
        sequence.Should().Equal("delete", "audit", "commit");
    }

    [Fact]
    public async Task TryDetachAsync_already_unbound_skips_required_audit()
    {
        Mock<IArchitectureIdentityRepository> identities = CreateExistingArchitecture();
        Mock<IAzureInventorySnapshotRepository> snapshots = new();
        Mock<IArchitectureInventoryBindingRepository> bindings = new();
        Mock<IAuditService> audit = new();

        bindings
            .Setup(repository => repository.TryDeleteByArchitectureIdAsync(
                Scope,
                ArchitectureId,
                It.IsAny<CancellationToken>(),
                null,
                null))
            .ReturnsAsync(false);

        ArchitectureInventoryBindingService sut = CreateSut(
            identities.Object,
            snapshots.Object,
            bindings.Object,
            ArchLucidUnitOfWorkTestDoubles.InMemoryModeFactory(),
            audit.Object);

        bool detached = await sut.TryDetachAsync(
            Scope,
            ArchitectureId,
            "reviewer@example.com",
            CancellationToken.None);

        detached.Should().BeFalse();
        audit.Verify(
            service => service.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static Mock<IArchitectureIdentityRepository> CreateExistingArchitecture()
    {
        Mock<IArchitectureIdentityRepository> identities = new();
        identities
            .Setup(repository => repository.GetByIdAsync(Scope, ArchitectureId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureIdentityRecord
            {
                ArchitectureId = ArchitectureId,
                DisplayName = "Platform",
            });

        return identities;
    }

    private static Mock<IAzureInventorySnapshotRepository> CreateSnapshot(Guid snapshotId)
    {
        Mock<IAzureInventorySnapshotRepository> snapshots = new();
        snapshots
            .Setup(repository => repository.TryGetBySnapshotIdAsync(Scope, snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshotId,
                TenantId = Scope.TenantId,
                WorkspaceId = Scope.WorkspaceId,
                ProjectId = Scope.ProjectId,
                CapturedUtc = DateTime.UtcNow,
            });

        return snapshots;
    }

    private static ArchitectureInventoryBindingService CreateSut(
        IArchitectureIdentityRepository identities,
        IAzureInventorySnapshotRepository snapshots,
        IArchitectureInventoryBindingRepository bindings,
        IArchLucidUnitOfWorkFactory unitOfWorkFactory,
        IAuditService audit) =>
        new(
            identities,
            snapshots,
            bindings,
            unitOfWorkFactory,
            new ArchitectureInventoryBindingAuditSupport(
                audit,
                NullLogger<ArchitectureInventoryBindingAuditSupport>.Instance));
}
