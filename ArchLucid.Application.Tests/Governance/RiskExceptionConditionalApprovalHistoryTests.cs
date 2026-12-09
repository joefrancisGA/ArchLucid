using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class RiskExceptionConditionalApprovalHistoryTests
{
    [Fact]
    public async Task Returns_not_found_when_exception_row_is_missing()
    {
        var repository = new Mock<IRiskExceptionRepository>(MockBehavior.Strict);
        repository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RiskExceptionRecord?)null);

        RiskExceptionService service = CreateService(repository.Object, new NoOpConditionalApprovalHistoryReader());

        RiskExceptionConditionalApprovalHistoryView view =
            await service.GetConditionalApprovalHistoryAsync(Guid.NewGuid(), Guid.NewGuid());

        view.Status.Should().Be(RiskExceptionConditionalApprovalHistoryStatus.NotFound);
        view.RecordedBasis.Should().BeNull();
    }

    [Fact]
    public async Task Maps_legacy_without_conditional_basis()
    {
        Guid tenantId = Guid.NewGuid();
        RiskExceptionRecord record = SampleRecord(tenantId);
        var repository = new Mock<IRiskExceptionRepository>(MockBehavior.Strict);
        repository.Setup(r => r.GetByIdAsync(tenantId, record.RiskExceptionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(record);

        var reader = new Mock<IRiskExceptionConditionalApprovalReader>(MockBehavior.Strict);
        reader.Setup(r => r.ReadLatestAsync(
                It.IsAny<ProjectScopeKey>(),
                record.RiskExceptionId,
                record.FindingId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConditionalApprovalHistoryRead(ConditionalApprovalHistoryStatus.LegacyWithoutConditionalBasis));

        RiskExceptionService service = CreateService(repository.Object, reader.Object);

        RiskExceptionConditionalApprovalHistoryView view =
            await service.GetConditionalApprovalHistoryAsync(tenantId, record.RiskExceptionId);

        view.Status.Should().Be(RiskExceptionConditionalApprovalHistoryStatus.LegacyWithoutConditionalBasis);
        view.RecordedBasis.Should().BeNull();
    }

    [Fact]
    public void Evaluator_basis_is_null_when_latest_history_is_unverified()
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        ConditionalRiskAcceptance.Basis? basis = RiskExceptionConditionalApprovalHistoryMapper.ToEvaluatorBasis(
            scope,
            new ConditionalApprovalHistoryRead(ConditionalApprovalHistoryStatus.Unverified));

        basis.Should().BeNull();
    }

    private static RiskExceptionService CreateService(
        IRiskExceptionRepository repository,
        IRiskExceptionConditionalApprovalReader reader) =>
        new(
            repository,
            Mock.Of<ArchLucid.Persistence.Data.Repositories.IFindingReviewTrailRepository>(),
            Mock.Of<ArchLucid.Persistence.Interfaces.IFindingInspectReadRepository>(),
            Mock.Of<ArchLucid.Core.Audit.IAuditService>(),
            Mock.Of<ArchLucid.Core.Transactions.IArchLucidUnitOfWorkFactory>(),
            NullLogger<RiskExceptionService>.Instance,
            reader);

    private static RiskExceptionRecord SampleRecord(Guid tenantId) => new()
    {
        RiskExceptionId = Guid.NewGuid(),
        TenantId = tenantId,
        WorkspaceId = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
        FindingId = "finding-1",
        OwnerUserId = "owner",
        CreatedByUserId = "creator",
        Rationale = "rationale",
        EvidenceRef = "evidence",
        Status = RiskExceptionStatus.Active,
        CreatedAtUtc = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
        ExpiresAtUtc = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero),
    };
}