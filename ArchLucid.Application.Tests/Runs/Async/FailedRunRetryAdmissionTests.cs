using System.Data;

using ArchLucid.Application.Runs.Async;
using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Orchestration;
using ArchLucid.TestSupport;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Runs.Async;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class FailedRunRetryAdmissionTests
{
    private static readonly ScopeContext DefaultScope = new()
    {
        TenantId = ScopeIds.DefaultTenant,
        WorkspaceId = ScopeIds.DefaultWorkspace,
        ProjectId = ScopeIds.DefaultProject
    };

    [Fact]
    public async Task TryMarkRetryingAsync_promotes_failed_run_and_clears_completed_utc()
    {
        Guid runId = Guid.NewGuid();
        RunRecord header = new()
        {
            RunId = runId,
            LegacyRunStatus = nameof(ArchitectureRunStatus.Failed),
            RetryCount = 2,
            CompletedUtc = TimeProvider.System.UtcNowDateTime()
        };
        Mock<IRunRepository> runs = new();
        runs
            .Setup(r => r.GetByIdAsync(DefaultScope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(header);
        FailedRunRetryAdmission sut = new(runs.Object);

        await sut.TryMarkRetryingAsync(DefaultScope, runId);

        header.LegacyRunStatus.Should().Be(nameof(ArchitectureRunStatus.Retrying));
        header.RetryCount.Should().Be(3);
        header.CompletedUtc.Should().BeNull();
        runs.Verify(r => r.UpdateAsync(header, It.IsAny<CancellationToken>(), null, null), Times.Once);
    }

    [Fact]
    public async Task TryMarkRetryingAsync_ignores_non_failed_runs()
    {
        Guid runId = Guid.NewGuid();
        RunRecord header = new()
        {
            RunId = runId,
            LegacyRunStatus = nameof(ArchitectureRunStatus.Created)
        };
        Mock<IRunRepository> runs = new();
        runs
            .Setup(r => r.GetByIdAsync(DefaultScope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(header);
        FailedRunRetryAdmission sut = new(runs.Object);

        await sut.TryMarkRetryingAsync(DefaultScope, runId);

        header.LegacyRunStatus.Should().Be(nameof(ArchitectureRunStatus.Created));
        runs.Verify(
            r => r.UpdateAsync(It.IsAny<RunRecord>(), It.IsAny<CancellationToken>(), null, null),
            Times.Never);
    }

    [Fact]
    public async Task Retry_commits_original_delivery_header_and_audit_in_one_transaction()
    {
        Fixture f = new();
        Guid? checkpoint = f.Header.ContextSnapshotId;

        Assert.True(await f.AdmitAsync());

        Assert.Equal(nameof(ArchitectureRunStatus.Retrying), f.Header.LegacyRunStatus);
        Assert.Equal(checkpoint, f.Header.ContextSnapshotId);
        Assert.Equal(1, f.Header.RetryCount);
        Assert.Null(f.Header.CompletedUtc);
        Assert.Null(f.Header.LastFailureReason);
        f.Runs.Verify(r => r.UpdateAsync(f.Header, f.Token, f.Connection, f.Transaction), Times.Once);
        f.Audit.Verify(a => a.LogAsync(It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.Run.RetryRequested &&
            e.RunId == f.Header.RunId && e.ProjectId == f.Scope.ProjectId), f.Uow.Object, f.Token), Times.Once);
        f.Uow.Verify(u => u.CommitAsync(f.Token), Times.Once);
        f.Runs.Verify(r => r.EvictCachedRunAsync(f.Scope, f.Header.RunId, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task Competing_retry_cannot_update_the_header_or_audit_again()
    {
        Fixture f = new(reopen: false);

        await Assert.ThrowsAsync<ConflictException>(f.AdmitAsync);

        Assert.Equal(nameof(ArchitectureRunStatus.Failed), f.Header.LegacyRunStatus);
        Assert.Equal(0, f.Header.RetryCount);
        f.Audit.VerifyNoOtherCalls();
        f.Uow.Verify(u => u.CommitAsync(f.Token), Times.Never);
    }

    [Fact]
    public async Task Concurrent_duplicate_returns_the_existing_queued_retry_without_a_second_audit()
    {
        Fixture f = new(reopen: false);
        f.Outbox.Setup(r => r.HasBoundManualRetryOperationAsync(ProjectScopeKey.From(f.Scope), f.Header.RunId, 1, f.Token))
            .ReturnsAsync(true);

        Assert.True(await f.AdmitAsync());
        f.Uow.Verify(u => u.RollbackAsync(CancellationToken.None), Times.Once);
        f.Uow.Verify(u => u.CommitAsync(f.Token), Times.Never);
        f.Audit.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Retrying_routes_only_to_a_durable_owner(bool authorityOwnsRetry)
    {
        Fixture f = new();
        f.Header.LegacyRunStatus = nameof(ArchitectureRunStatus.Retrying);
        f.Header.RetryCount = 4;
        f.Header.LastFailureReason = null;
        f.Outbox.Setup(r => r.HasBoundManualRetryOperationAsync(ProjectScopeKey.From(f.Scope), f.Header.RunId, 4, f.Token))
            .ReturnsAsync(authorityOwnsRetry);

        Assert.Equal(authorityOwnsRetry, await f.AdmitAsync());
        f.Audit.VerifyNoOtherCalls();
        f.Uow.Verify(u => u.CommitAsync(f.Token), Times.Never);
    }

    [Fact]
    public async Task Foreign_run_header_is_rejected_before_any_outbox_access()
    {
        Fixture f = new();
        f.Header.ScopeProjectId = Guid.NewGuid();

        await Assert.ThrowsAsync<RunNotFoundException>(f.AdmitAsync);

        f.Outbox.VerifyNoOtherCalls();
        f.Audit.VerifyNoOtherCalls();
        f.Uow.Verify(u => u.CommitAsync(f.Token), Times.Never);
    }

    [Fact]
    public async Task Failed_audit_append_leaves_the_transaction_uncommitted()
    {
        Fixture f = new();
        f.Audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), f.Uow.Object, f.Token))
            .ThrowsAsync(new InvalidOperationException("Audit write failed"));

        await Assert.ThrowsAsync<InvalidOperationException>(f.AdmitAsync);

        f.Uow.Verify(u => u.CommitAsync(f.Token), Times.Never);
        f.Uow.Verify(u => u.DisposeAsync(), Times.Once);
    }

    private sealed class Fixture
    {
        public ScopeContext Scope { get; } = new()
        {
            TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid(),
        };

        public RunRecord Header { get; }
        public CancellationToken Token { get; } = CancellationToken.None;
        public Mock<IRunRepository> Runs { get; } = new(MockBehavior.Strict);
        public Mock<IAuthorityPipelineWorkRepository> Outbox { get; } = new(MockBehavior.Strict);
        public Mock<IAuditService> Audit { get; } = new(MockBehavior.Strict);
        public Mock<IArchLucidUnitOfWork> Uow { get; } = new(MockBehavior.Strict);
        public IDbConnection Connection { get; } = Mock.Of<IDbConnection>();
        public IDbTransaction Transaction { get; } = Mock.Of<IDbTransaction>();
        private readonly FailedRunRetryAdmission _admission;

        public Fixture(bool reopen = true)
        {
            Header = new RunRecord
            {
                RunId = Guid.NewGuid(), TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId,
                ScopeProjectId = Scope.ProjectId, ProjectId = "fixture", ContextSnapshotId = Guid.NewGuid(),
                LegacyRunStatus = nameof(ArchitectureRunStatus.Failed),
                LastFailureReason = """{"schemaVersion":1,"failureClass":"pipelineDeadLetter"}""",
                CompletedUtc = new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc),
            };
            ProjectScopeKey key = ProjectScopeKey.From(Scope);
            string payload = AuthorityPipelineWorkPayloadJson.Serialize(new AuthorityPipelineWorkPayload
            {
                ContextIngestionRequest = new ContextIngestionRequest { RunId = Header.RunId },
                EvidenceBundleId = "fixture-bundle",
            });
            Runs.Setup(r => r.GetByIdIncludingArchivedAsync(Scope, Header.RunId, Token)).ReturnsAsync(Header);
            Runs.Setup(r => r.UpdateAsync(Header, Token, Connection, Transaction)).Returns(Task.CompletedTask);
            Runs.Setup(r => r.EvictCachedRunAsync(Scope, Header.RunId, CancellationToken.None)).Returns(Task.CompletedTask);
            Outbox.Setup(r => r.ReadUniqueRetainedPayloadAsync(key, Header.RunId, Token)).ReturnsAsync(payload);
            Outbox.Setup(r => r.TryReopenDeadLetterAsync(key, Header.RunId, payload, 1, Connection, Transaction, Token))
                .ReturnsAsync(reopen);
            Outbox.Setup(r => r.HasBoundManualRetryOperationAsync(key, Header.RunId, 1, Token)).ReturnsAsync(false);
            Audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), Uow.Object, Token)).Returns(Task.CompletedTask);
            Uow.SetupGet(u => u.SupportsExternalTransaction).Returns(true);
            Uow.SetupGet(u => u.Connection).Returns(Connection);
            Uow.SetupGet(u => u.Transaction).Returns(Transaction);
            Uow.Setup(u => u.CommitAsync(Token)).Returns(Task.CompletedTask);
            Uow.Setup(u => u.RollbackAsync(CancellationToken.None)).Returns(Task.CompletedTask);
            Uow.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);
            Mock<IArchLucidUnitOfWorkFactory> factory = new(MockBehavior.Strict);
            factory.Setup(x => x.CreateAsync(Token)).ReturnsAsync(Uow.Object);
            _admission = new FailedRunRetryAdmission(Runs.Object, Outbox.Object, factory.Object, Audit.Object);
        }

        public Task<bool> AdmitAsync() => _admission.TryRequeueAuthorityAsync(Scope, Header.RunId, "fixture-actor", Token);
    }
}
