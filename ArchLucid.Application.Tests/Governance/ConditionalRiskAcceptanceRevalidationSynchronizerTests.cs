using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceRevalidationSynchronizerTests
{
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public async Task SyncProjectScope_loads_recorded_bindings_from_active_exceptions()
    {
        Guid riskExceptionId = Guid.NewGuid();
        RiskExceptionRecord record = new()
        {
            TenantId = Scope.TenantId,
            WorkspaceId = Scope.WorkspaceId,
            ProjectId = Scope.ProjectId,
            RiskExceptionId = riskExceptionId,
            FindingId = "finding-a",
            OwnerUserId = "owner",
            Status = RiskExceptionStatus.Active,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(7),
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
        };

        RiskExceptionConditionalApprovalBasis basis = new(
            SchemaVersion: 1,
            Revision: 1,
            PreviousRevision: null,
            RiskExceptionId: riskExceptionId,
            TenantId: Scope.TenantId,
            WorkspaceId: Scope.WorkspaceId,
            ProjectId: Scope.ProjectId,
            FindingId: "finding-a",
            OwnerUserId: "owner",
            ApproverUserId: "approver",
            ApprovalReceiptId: Guid.NewGuid(),
            ApprovedUtc: DateTimeOffset.UtcNow.AddDays(-1),
            ExpiresUtc: record.ExpiresAtUtc,
            PolicyRevision: "policy-1",
            PolicyLimitReference: "limit",
            BusinessJustification: "why",
            OriginalSeverity: FindingSeverity.Critical,
            OriginalExposure: "edge-a",
            AssetCriticality: "tier-1",
            AcceptedEvidenceReference: "evidence://1",
            AcceptedEvidenceSha256: "sha",
            CompensatingControlId: "control-a",
            ResourceId: Guid.NewGuid());

        Mock<IRiskExceptionRepository> repository = new(MockBehavior.Strict);
        repository
            .Setup(row => row.ListActiveForTenantAsync(Scope.TenantId, Scope.ProjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([record]);

        Mock<IRiskExceptionConditionalApprovalReader> reader = new(MockBehavior.Strict);
        reader
            .Setup(row => row.ReadLatestAsync(Scope, riskExceptionId, "finding-a", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConditionalApprovalHistoryRead(ConditionalApprovalHistoryStatus.Recorded, basis));

        InMemoryConditionalRiskAcceptanceRevalidationIndexStore indexStore = new();
        ConditionalRiskAcceptanceRevalidationIndexSynchronizer synchronizer =
            new(repository.Object, reader.Object, indexStore);

        await synchronizer.SyncProjectScopeAsync(Scope);

        ConditionalRiskAcceptanceRevalidationCoordinator coordinator =
            new(indexStore, new PassThroughConditionalRiskAcceptanceRevalidationChangeExpander());

        (await coordinator.SelectRiskExceptionIdsAsync(
                Scope,
                new ConditionalRiskAcceptanceRevalidationSelector.ChangeSet(
                    [], [], [basis.ResourceId.ToString("D")], [], "policy-1", 0, false)))
            .Should()
            .ContainSingle()
            .Which.Should()
            .Be(riskExceptionId);
    }
}