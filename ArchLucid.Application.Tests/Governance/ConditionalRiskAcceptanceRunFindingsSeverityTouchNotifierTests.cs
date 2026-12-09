using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Models;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceRunFindingsSeverityTouchNotifierTests
{
    [Fact]
    public async Task Notifies_listener_when_prior_severity_differs()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };

        Guid priorRunId = Guid.NewGuid();
        Guid priorSnapshotId = Guid.NewGuid();
        RunRecord currentRun = new()
        {
            RunId = Guid.NewGuid(),
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
            ProjectId = "default",
            CreatedUtc = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
        };

        FindingsSnapshot currentSnapshot = new()
        {
            FindingsSnapshotId = Guid.NewGuid(),
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
            Findings =
            [
                new Finding
                {
                    FindingId = "f-1",
                    Severity = FindingSeverity.Critical,
                    FindingType = "t",
                    Category = "c",
                    EngineType = "e",
                    Title = "title",
                    Rationale = "r",
                },
            ],
        };

        FindingsSnapshot priorSnapshot = new()
        {
            FindingsSnapshotId = priorSnapshotId,
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
            Findings =
            [
                new Finding
                {
                    FindingId = "f-1",
                    Severity = FindingSeverity.Warning,
                    FindingType = "t",
                    Category = "c",
                    EngineType = "e",
                    Title = "title",
                    Rationale = "r",
                },
            ],
        };

        Mock<IRunRepository> runs = new(MockBehavior.Strict);
        runs.Setup(r => r.GetPriorCommittedRunIdBeforeCurrentAsync(
                scope,
                "default",
                currentRun.RunId,
                currentRun.CreatedUtc,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(priorRunId);
        runs.Setup(r => r.GetByIdAsync(scope, priorRunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunRecord { RunId = priorRunId, FindingsSnapshotId = priorSnapshotId });

        Mock<IFindingsSnapshotRepository> snapshots = new(MockBehavior.Strict);
        snapshots.Setup(r => r.GetByIdAsync(scope, priorSnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(priorSnapshot);

        Mock<IConditionalRiskAcceptanceRevalidationFindingListener> listener = new(MockBehavior.Strict);
        listener.Setup(l => l.NotifyFindingTouchesAsync(
                scope,
                It.Is<IReadOnlyList<string>>(ids => ids.Count == 1 && ids[0] == "f-1"),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        ConditionalRiskAcceptanceRunFindingsSeverityTouchNotifier sut = new(
            runs.Object,
            snapshots.Object,
            listener.Object);

        await sut.NotifyAfterFindingsSealedAsync(scope, currentRun, currentSnapshot, CancellationToken.None);

        listener.VerifyAll();
    }
}