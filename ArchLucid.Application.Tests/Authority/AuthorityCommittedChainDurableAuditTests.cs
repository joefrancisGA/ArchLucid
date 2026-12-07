using ArchLucid.Application.Authority;
using ArchLucid.Application.Common;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Authority;

[Trait("Category", "Unit")]
public sealed class AuthorityCommittedChainDurableAuditTests
{
    private static readonly ScopeContext TestScope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    [Fact]
    public async Task LogRequiredAsync_when_audit_fails_throws_DurableAuditWriteFailedException()
    {
        Guid runId = Guid.NewGuid();
        AuthorityManifestPersistResult chain = new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid());
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(TestScope);
        Mock<IAuditService> auditService = new();
        auditService
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit down"));

        Func<Task> act = () => AuthorityCommittedChainDurableAudit.LogRequiredAsync(
            auditService.Object,
            scopeProvider.Object,
            "jwt:tenant:oid",
            "Display Name",
            NullLogger.Instance,
            runId,
            "AlphaSys",
            chain,
            "authority-career-commit",
            richFindingsAndGraph: true,
            CancellationToken.None);

        (await act.Should().ThrowAsync<DurableAuditWriteFailedException>())
            .Which.OperationLabel.Should().Contain("AuthorityCommittedChainPersisted");
    }

    [Fact]
    public async Task LogRequiredAsync_stamps_canonical_actor_id_and_display_name()
    {
        Guid runId = Guid.NewGuid();
        AuthorityManifestPersistResult chain = CreateChain();
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(TestScope);
        AuditEvent? captured = null;
        Mock<IAuditService> auditService = new();
        auditService
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Callback<AuditEvent, CancellationToken>((evt, _) => captured = evt)
            .Returns(Task.CompletedTask);

        await AuthorityCommittedChainDurableAudit.LogRequiredAsync(
            auditService.Object,
            scopeProvider.Object,
            "jwt:tenant:oid",
            "Display Name",
            NullLogger.Instance,
            runId,
            "AlphaSys",
            chain,
            "authority-career-commit",
            richFindingsAndGraph: true,
            CancellationToken.None);

        captured.Should().NotBeNull();
        captured!.ExplicitActor.Should().BeTrue();
        captured.ActorUserId.Should().Be("jwt:tenant:oid");
        captured.ActorUserName.Should().Be("Display Name");
    }

    [Fact]
    public async Task LogRequiredInUnitOfWorkAsync_enlists_audit_on_unit_of_work()
    {
        Guid runId = Guid.NewGuid();
        AuthorityManifestPersistResult chain = CreateChain();
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(TestScope);
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(true);
        IArchLucidUnitOfWork? capturedUow = null;
        Mock<IAuditService> auditService = new();
        auditService
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<IArchLucidUnitOfWork>(), It.IsAny<CancellationToken>()))
            .Callback<AuditEvent, IArchLucidUnitOfWork, CancellationToken>((_, uow, _) => capturedUow = uow)
            .Returns(Task.CompletedTask);

        await AuthorityCommittedChainDurableAudit.LogRequiredInUnitOfWorkAsync(
            auditService.Object,
            scopeProvider.Object,
            "jwt:tenant:oid",
            "Display Name",
            NullLogger.Instance,
            runId,
            "AlphaSys",
            chain,
            "replay-commit",
            richFindingsAndGraph: true,
            unitOfWork.Object,
            CancellationToken.None);

        capturedUow.Should().BeSameAs(unitOfWork.Object);
        auditService.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task LogRequiredInUnitOfWorkAsync_when_audit_fails_throws_DurableAuditWriteFailedException()
    {
        Guid runId = Guid.NewGuid();
        AuthorityManifestPersistResult chain = CreateChain();
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(TestScope);
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(true);
        Mock<IAuditService> auditService = new();
        auditService
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<IArchLucidUnitOfWork>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit down"));

        Func<Task> act = () => AuthorityCommittedChainDurableAudit.LogRequiredInUnitOfWorkAsync(
            auditService.Object,
            scopeProvider.Object,
            "jwt:tenant:oid",
            "Display Name",
            NullLogger.Instance,
            runId,
            "AlphaSys",
            chain,
            "replay-commit",
            richFindingsAndGraph: true,
            unitOfWork.Object,
            CancellationToken.None);

        (await act.Should().ThrowAsync<DurableAuditWriteFailedException>())
            .Which.OperationLabel.Should().Contain("AuthorityCommittedChainPersisted");
    }

    [Fact]
    public async Task LogRequiredInUnitOfWorkAsync_when_unit_of_work_not_enlistable_throws()
    {
        Guid runId = Guid.NewGuid();
        AuthorityManifestPersistResult chain = CreateChain();
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(TestScope);
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        Mock<IAuditService> auditService = new();

        Func<Task> act = () => AuthorityCommittedChainDurableAudit.LogRequiredInUnitOfWorkAsync(
            auditService.Object,
            scopeProvider.Object,
            "jwt:tenant:oid",
            "Display Name",
            NullLogger.Instance,
            runId,
            "AlphaSys",
            chain,
            "replay-commit",
            richFindingsAndGraph: true,
            unitOfWork.Object,
            CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*SupportsExternalTransaction*");
        auditService.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<IArchLucidUnitOfWork>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task LogRequiredInUnitOfWorkAsync_when_projectSlug_blank_throws(string? projectSlug)
    {
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(true);

        Func<Task> act = () => AuthorityCommittedChainDurableAudit.LogRequiredInUnitOfWorkAsync(
            Mock.Of<IAuditService>(),
            Mock.Of<IScopeContextProvider>(),
            "jwt:tenant:oid",
            "Display Name",
            NullLogger.Instance,
            Guid.NewGuid(),
            projectSlug!,
            CreateChain(),
            "replay-commit",
            richFindingsAndGraph: true,
            unitOfWork.Object,
            CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task TryLogAsync_when_audit_fails_does_not_throw()
    {
        Guid runId = Guid.NewGuid();
        AuthorityManifestPersistResult chain = new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid());
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(TestScope);
        Mock<IAuditService> auditService = new();
        auditService
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit down"));
        Mock<IActorContext> actorContext = new();
        actorContext.Setup(a => a.GetActorId()).Returns("demo-seed-id");
        actorContext.Setup(a => a.GetActor()).Returns("demo-seed");

        Func<Task> act = () => AuthorityCommittedChainDurableAudit.TryLogAsync(
            auditService.Object,
            scopeProvider.Object,
            actorContext.Object,
            NullLogger.Instance,
            runId,
            "AlphaSys",
            chain,
            "demo-seed",
            richFindingsAndGraph: true,
            CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task TryLogAsync_when_actor_identity_missing_skips_audit_without_throwing()
    {
        Mock<IAuditService> auditService = new(MockBehavior.Strict);
        Mock<IActorContext> actorContext = new();
        actorContext.Setup(a => a.GetActorId()).Returns("   ");
        actorContext.Setup(a => a.GetActor()).Returns("demo-seed");

        Func<Task> act = () => AuthorityCommittedChainDurableAudit.TryLogAsync(
            auditService.Object,
            Mock.Of<IScopeContextProvider>(),
            actorContext.Object,
            NullLogger.Instance,
            Guid.NewGuid(),
            "AlphaSys",
            new AuthorityManifestPersistResult(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid()),
            "demo-seed",
            richFindingsAndGraph: false,
            CancellationToken.None);

        await act.Should().NotThrowAsync();
        auditService.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public void FromManifestDocument_maps_chain_ids()
    {
        ManifestDocument manifest = new()
        {
            ManifestId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            ContextSnapshotId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            GraphSnapshotId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
            FindingsSnapshotId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
            DecisionTraceId = Guid.Parse("55555555-5555-5555-5555-555555555555"),
        };

        AuthorityManifestPersistResult result = AuthorityCommittedChainDurableAudit.FromManifestDocument(manifest);

        result.GoldenManifestId.Should().Be(manifest.ManifestId);
        result.ContextSnapshotId.Should().Be(manifest.ContextSnapshotId);
        result.GraphSnapshotId.Should().Be(manifest.GraphSnapshotId);
        result.FindingsSnapshotId.Should().Be(manifest.FindingsSnapshotId);
        result.DecisionTraceId.Should().Be(manifest.DecisionTraceId);
    }

    private static AuthorityManifestPersistResult CreateChain() =>
        new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid());
}
