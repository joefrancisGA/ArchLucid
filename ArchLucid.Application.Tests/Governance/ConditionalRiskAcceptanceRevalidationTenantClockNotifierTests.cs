using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Governance;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Core.Scoping;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceRevalidationTenantClockNotifierTests
{
    [Fact]
    public async Task Notifies_distinct_project_scopes_for_active_waivers()
    {
        Guid tenantId = Guid.NewGuid();
        Guid workspaceA = Guid.NewGuid();
        Guid projectA = Guid.NewGuid();
        Guid workspaceB = Guid.NewGuid();
        Guid projectB = Guid.NewGuid();

        Mock<IRiskExceptionRepository> repository = new(MockBehavior.Strict);
        repository.Setup(r => r.ListActiveForTenantAsync(tenantId, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                CreateActive(tenantId, workspaceA, projectA),
                CreateActive(tenantId, workspaceA, projectA),
                CreateActive(tenantId, workspaceB, projectB),
            ]);

        Mock<IConditionalRiskAcceptanceRevalidationClockListener> clock = new(MockBehavior.Strict);
        clock.Setup(l => l.NotifyClockCheckpointAsync(
                It.Is<ScopeContext>(s => s.TenantId == tenantId && s.WorkspaceId == workspaceA && s.ProjectId == projectA),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        clock.Setup(l => l.NotifyClockCheckpointAsync(
                It.Is<ScopeContext>(s => s.TenantId == tenantId && s.WorkspaceId == workspaceB && s.ProjectId == projectB),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        ConditionalRiskAcceptanceRevalidationTenantClockNotifier sut = new(repository.Object, clock.Object);

        await sut.NotifyTenantClockCheckpointsAsync(tenantId);

        clock.VerifyAll();
    }

    private static RiskExceptionRecord CreateActive(Guid tenantId, Guid workspaceId, Guid projectId) =>
        new()
        {
            RiskExceptionId = Guid.NewGuid(),
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ProjectId = projectId,
            FindingId = "finding-a",
            Status = RiskExceptionStatus.Active,
        };
}