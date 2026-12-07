using ArchLucid.Application;
using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

/// <summary>INV-003 / TB-953: RiskExceptionExpired is Required and must fail closed after MarkExpired.</summary>
[Trait("Category", "Unit")]
public sealed class RiskExceptionExpiredAuditTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    private static IArchLucidUnitOfWorkFactory CreateInMemoryUnitOfWorkFactory()
    {
        Mock<IArchLucidUnitOfWork> unitOfWork = new();
        unitOfWork.SetupGet(u => u.SupportsExternalTransaction).Returns(false);
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        unitOfWork.Setup(u => u.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> factory = new();
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unitOfWork.Object);
        return factory.Object;
    }

    [Fact]
    public async Task ListActiveAsync_WhenExpiryAuditFails_ThrowsDurableAuditWriteFailedException()
    {
        Guid expiredId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
        RiskExceptionRecord expired = new()
        {
            RiskExceptionId = expiredId,
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            FindingId = "finding-expired",
            OwnerUserId = "owner",
            Rationale = "stale waiver",
            EvidenceRef = "artifact://evidence/1",
            Status = RiskExceptionStatus.Expired,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-30),
            CreatedByUserId = "creator",
        };

        Mock<IRiskExceptionRepository> repository = new();
        repository
            .Setup(r => r.MarkExpiredAsync(TenantId, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([expired]);

        Mock<IAuditService> audit = new();
        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit unavailable"));

        RiskExceptionService sut = new(
            repository.Object,
            Mock.Of<IFindingReviewTrailRepository>(),
            Mock.Of<IFindingInspectReadRepository>(),
            audit.Object,
            CreateInMemoryUnitOfWorkFactory(),
            NullLogger<RiskExceptionService>.Instance);

        Func<Task> act = () => sut.ListActiveAsync(TenantId, ProjectId, CancellationToken.None);

        (await act.Should().ThrowAsync<DurableAuditWriteFailedException>())
            .Which.OperationLabel.Should().Be($"RiskExceptionExpired:{expiredId:N}");

        repository.Verify(
            r => r.ListActiveForTenantAsync(It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ListActiveAsync_WhenExpiryAuditSucceeds_EmitsRequiredExpiredEventThenListsActive()
    {
        Guid expiredId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
        RiskExceptionRecord expired = new()
        {
            RiskExceptionId = expiredId,
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            FindingId = "finding-expired",
            OwnerUserId = "owner",
            Rationale = "stale waiver",
            EvidenceRef = "artifact://evidence/1",
            Status = RiskExceptionStatus.Expired,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-30),
            CreatedByUserId = "creator",
        };

        Mock<IRiskExceptionRepository> repository = new();
        List<string> sequence = [];
        repository
            .Setup(r => r.MarkExpiredAsync(TenantId, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("mark-expired"))
            .ReturnsAsync([expired]);
        repository
            .Setup(r => r.ListActiveForTenantAsync(TenantId, ProjectId, It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("list-active"))
            .ReturnsAsync([]);

        Mock<IAuditService> audit = new();
        audit
            .Setup(a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.RiskExceptionExpired),
                It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("audit-expired"))
            .Returns(Task.CompletedTask);

        RiskExceptionService sut = new(
            repository.Object,
            Mock.Of<IFindingReviewTrailRepository>(),
            Mock.Of<IFindingInspectReadRepository>(),
            audit.Object,
            CreateInMemoryUnitOfWorkFactory(),
            NullLogger<RiskExceptionService>.Instance);

        IReadOnlyList<RiskExceptionRecord> active =
            await sut.ListActiveAsync(TenantId, ProjectId, CancellationToken.None);

        active.Should().BeEmpty();
        sequence.Should().Equal("mark-expired", "audit-expired", "list-active");
        repository.Verify(
            r => r.ListActiveForTenantAsync(TenantId, ProjectId, It.IsAny<CancellationToken>()),
            Times.Once);
        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e =>
                    e.EventType == AuditEventTypes.RiskExceptionExpired
                    && e.TenantId == TenantId
                    && e.WorkspaceId == WorkspaceId
                    && e.ProjectId == ProjectId
                    && e.ActorUserId == "system"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
