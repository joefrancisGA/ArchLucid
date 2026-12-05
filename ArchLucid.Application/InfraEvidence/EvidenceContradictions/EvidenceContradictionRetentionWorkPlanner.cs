using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Models;

using Microsoft.Extensions.Configuration;

namespace ArchLucid.Application.InfraEvidence.EvidenceContradictions;

/// <summary>Queues retention work on the held-check ledger before findings emit (sample-run hook today).</summary>
public sealed class EvidenceContradictionRetentionWorkPlanner(IConfiguration configuration) : IEvidenceContradictionRetentionWorkPlanner
{
    internal const string SampleRunIdKey = "AnalysisExecution:EvidenceContradictionRetentionSampleRunId";

    public void TryEnqueueForAuthorityRun(RunRecord run, FindingAnalysisContext? analysisContext)
    {
        ArgumentNullException.ThrowIfNull(run);

        if (analysisContext?.HeldCheckLedger is not HeldCheckLedger ledger)
            return;

        if (!ShouldEnqueueRetentionForRun(configuration, run.RunId))
            return;

        string? fingerprint = analysisContext.ContextCanonicalFingerprint;

        if (string.IsNullOrWhiteSpace(fingerprint) || fingerprint.Length != 64)
            fingerprint = new string('a', 64);

        Guid artifactId = analysisContext.ContextSnapshotId != Guid.Empty
            ? analysisContext.ContextSnapshotId
            : analysisContext.EvidencePin?.PackageId ?? Guid.Empty;

        ProjectScopeKey project = ProjectScopeKey.Create(run.TenantId, run.WorkspaceId, run.ScopeProjectId);
        EvidenceContradictionRetentionWorkItem? sample =
            EvidenceContradictionRetentionAuthoritySample.TryCreate(project, run.RunId, artifactId, fingerprint);

        if (sample is null)
            return;

        ledger.EnqueueEvidenceContradictionRetentionWork(sample);
    }

    internal static bool ShouldEnqueueRetentionForRun(IConfiguration configuration, Guid runId)
    {
        if (runId == Guid.Empty)
            return false;

        if (Guid.TryParse(configuration[SampleRunIdKey], out Guid sample) && sample == runId)
            return true;

        string? materialRuns = configuration[MaterialRunIdsKey];

        if (string.IsNullOrWhiteSpace(materialRuns))
            return false;

        foreach (string segment in materialRuns.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (Guid.TryParse(segment, out Guid configured) && configured == runId)
                return true;
        }

        return false;
    }

    internal const string MaterialRunIdsKey = "AnalysisExecution:EvidenceContradictionRetentionMaterialRunIds";
}