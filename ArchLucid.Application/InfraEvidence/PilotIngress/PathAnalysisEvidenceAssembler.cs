using ArchLucid.Contracts.Analysis;
using ArchLucid.Core.InfraEvidence.PilotIngress;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

namespace ArchLucid.Application.InfraEvidence.PilotIngress;

public static class PathAnalysisEvidenceAssembler
{
    public static PathAnalysisEvidenceRecordV1 Assemble(
        ScopeContext scope,
        Guid findingId,
        SecurityEvidencePathRecord path,
        IReadOnlyList<SecurityEvidencePathHopRecord> hops,
        Guid? targetCloudResourceId,
        Guid analysisSnapshotId,
        DateTime observationUtc,
        AnalysisCoverageSummary? coverage,
        SecureNowAnalysisRecoveryJob? job,
        bool pathHashAbsentQueryPassed,
        bool evidenceFresh)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(hops);

        PathAnalysisCompletionStateV1 completion = PilotIngressPathAnalysisCompletionEvaluator.Evaluate(coverage);
        PathAnalysisResultV1 result = ResolveResult(completion, pathHashAbsentQueryPassed);
        PilotIngressPathIdentityV1 identity = PilotIngressPathIdentityResolver.Resolve(path, hops, targetCloudResourceId);
        List<string> evidenceRefs =
        [
            $"security-evidence-path:{path.PathId:D}",
            $"inventory-snapshot:{analysisSnapshotId:D}",
        ];

        if (job is not null)
            evidenceRefs.Add($"securenow-analysis-run:{job.SnapshotId:N}:{job.InputVersion}");

        return new PathAnalysisEvidenceRecordV1
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            FindingId = findingId,
            IngressPathIdentity = identity,
            AnalysisSnapshotId = analysisSnapshotId,
            AnalysisRunId = job is null ? null : $"{job.SnapshotId:N}:{job.InputVersion}",
            ObservationUtc = observationUtc,
            Completion = completion,
            Result = result,
            EvidenceFresh = evidenceFresh,
            EvidenceReferences = evidenceRefs,
        };
    }

    private static PathAnalysisResultV1 ResolveResult(
        PathAnalysisCompletionStateV1 completion,
        bool pathHashAbsentQueryPassed)
    {
        if (completion != PathAnalysisCompletionStateV1.TrustedComplete)
            return PathAnalysisResultV1.Inconclusive;

        return pathHashAbsentQueryPassed
            ? PathAnalysisResultV1.Blocked
            : PathAnalysisResultV1.Reachable;
    }
}