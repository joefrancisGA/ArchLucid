using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.Governance;

/// <summary>Compares sealed findings snapshots across committed runs and triggers FND-137 selection.</summary>
public sealed class ConditionalRiskAcceptanceRunFindingsSeverityTouchNotifier(
    IRunRepository runRepository,
    IFindingsSnapshotRepository findingsSnapshotRepository,
    IConditionalRiskAcceptanceRevalidationFindingListener? findingListener = null)
{
    public async Task NotifyAfterFindingsSealedAsync(
        ScopeContext scope,
        RunRecord run,
        FindingsSnapshot currentSnapshot,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(currentSnapshot);

        if (findingListener is null)
            return;

        if (currentSnapshot.GenerationStatus != FindingsSnapshotGenerationStatus.Complete)
            return;

        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(run.ProjectId))
            return;

        Guid? priorRunId = await runRepository.GetPriorCommittedRunIdBeforeCurrentAsync(
            scope,
            run.ProjectId.Trim(),
            run.RunId,
            run.CreatedUtc,
            cancellationToken);

        if (priorRunId is not Guid priorRunGuid)
            return;

        RunRecord? priorRun = await runRepository.GetByIdAsync(scope, priorRunGuid, cancellationToken);

        if (priorRun?.FindingsSnapshotId is not Guid priorSnapshotId)
            return;

        FindingsSnapshot? priorSnapshot = await findingsSnapshotRepository.GetByIdAsync(
            scope,
            priorSnapshotId,
            cancellationToken);

        IReadOnlyList<string> touchedFindingIds = ConditionalRiskAcceptanceFindingSeverityChangeScanner.ListTouchedFindingIds(
            priorSnapshot?.Findings,
            currentSnapshot.Findings);

        if (touchedFindingIds.Count == 0)
            return;

        await findingListener.NotifyFindingTouchesAsync(scope, touchedFindingIds, cancellationToken);
    }
}