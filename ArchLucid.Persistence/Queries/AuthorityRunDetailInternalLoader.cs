using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.DecisionTraces;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Persistence.Queries;

/// <summary>
///     Shared slim authority run-detail loads for internal export/compare callers (TB-931).
/// </summary>
internal static class AuthorityRunDetailInternalLoader
{
    public static async Task<RunDetailDto?> LoadForExportAsync(
        RunRecord? run,
        IDecisionTraceRepository decisionTraceRepository,
        IFindingsSnapshotRepository findingsSnapshotRepository,
        IGoldenManifestRepository goldenManifestRepository,
        ScopeContext scope,
        CancellationToken ct)
    {
        if (run is null)
            return null;

        Task<DecisionTraceDto?> traceTask = run.DecisionTraceId.HasValue
            ? decisionTraceRepository.GetByIdAsync(scope, run.DecisionTraceId.Value, ct)
            : Task.FromResult<DecisionTraceDto?>(null);
        Task<ManifestDocument?> manifestTask = run.GoldenManifestId.HasValue
            ? goldenManifestRepository.GetByIdAsync(scope, run.GoldenManifestId.Value, ct)
            : Task.FromResult<ManifestDocument?>(null);

        Task<FindingsSnapshot?> findingsTask = run.FindingsSnapshotId is Guid snapshotId
            ? findingsSnapshotRepository.GetByIdAsync(scope, snapshotId, ct)
            : Task.FromResult<FindingsSnapshot?>(null);

        await Task.WhenAll(traceTask, manifestTask, findingsTask);

        FindingsSnapshot? findings = await findingsTask;

        if (findings is not null
            && (findings.FindingsSnapshotId != run.FindingsSnapshotId || findings.RunId != run.RunId))
        {
            findings = null;
        }

        RunDetailDto detail = new()
        {
            Run = run,
            AuthorityTrace = await traceTask,
            GoldenManifest = await manifestTask,
            FindingsSnapshot = findings,
        };

        RunFindingCoverageProjection.Apply(detail, findings);
        return detail;
    }

    public static async Task<RunDetailDto?> LoadForManifestCompareAsync(
        RunRecord? run,
        IGoldenManifestRepository goldenManifestRepository,
        ScopeContext scope,
        CancellationToken ct)
    {
        if (run is null)
            return null;

        ManifestDocument? manifest = run.GoldenManifestId.HasValue
            ? await goldenManifestRepository.GetByIdAsync(scope, run.GoldenManifestId.Value, ct)
            : null;

        return new RunDetailDto
        {
            Run = run,
            GoldenManifest = manifest,
        };
    }
}
