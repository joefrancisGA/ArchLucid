using System.Globalization;
using System.Text;

using ArchLucid.Application.Agents;
using ArchLucid.Application.Analysis;
using ArchLucid.Application.Findings;
using ArchLucid.Application.Http;
using ArchLucid.Application.InfraEvidence.Temporal;
using ArchLucid.Application.Reporting;
using ArchLucid.Application.Runs;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Agents;
using ArchLucid.Decisioning.Services;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.Runs.Query.Stages;

public sealed class RunFindingsCsvExportStage(
    IRunDetailQueryService runDetailQueryService,
    IRunRepository authorityRunRepository,
    IFindingsSnapshotRepository findingsSnapshotRepository,
    RunFindingExternalTrackingEnrichmentService runFindingExternalTrackingEnrichmentService,
    IScopeContextProvider scopeContextProvider,
    IAuthorityQueryService authorityQueryService,
    IManifestHashService manifestHashService,
    ExportFormatterService exportFormatter) : IRunFindingsCsvExportStage
{
    internal const string TemporalHoldReviewerLine =
        "Findings with unresolved or incompatible evidence timing were omitted from this decision-grade export.";

    public async Task<RunFindingsCsvExportQueryResult> ExportRunFindingsCsvAsync(
        string runId,
        CancellationToken cancellationToken)
    {
        ArchitectureRunDetail? detail = await runDetailQueryService.GetRunDetailForOperatorEnrichAsync(runId, cancellationToken);

        if (detail is null)
        {
            return new RunFindingsCsvExportQueryResult
            {
                Outcome = RunFindingsQueryOutcome.NotFound,
                ProblemDetail = $"Run '{runId}' was not found."
            };
        }

        if (!string.IsNullOrWhiteSpace(detail.Run.CurrentManifestVersion) && detail.Manifest is null)
        {
            return new RunFindingsCsvExportQueryResult
            {
                Outcome = RunFindingsQueryOutcome.ManifestNotFound,
                ProblemDetail = $"Manifest referenced by run '{runId}' could not be found."
            };
        }

        if (!detail.IsCommitted)
        {
            return new RunFindingsCsvExportQueryResult
            {
                Outcome = RunFindingsQueryOutcome.Conflict,
                ProblemDetail = "Export requires a finalized review with a committed architecture snapshot."
            };
        }

        try
        {
            AuthorityLifecycleCompareExportGuard.EnsureCompleteOrThrow(detail, runId);
        }
        catch (ConflictException ex)
        {
            return new RunFindingsCsvExportQueryResult
            {
                Outcome = RunFindingsQueryOutcome.Conflict,
                ProblemDetail = ex.Message
            };
        }

        ScopeContext scope = scopeContextProvider.GetCurrentScope();

        if (!Guid.TryParse(runId, out Guid runGuidForSnapshot))
            return FindingsConflict("The committed review has no valid run identifier.");

        RunDetailDto? sealedRun = await authorityQueryService.GetRunDetailForManifestCompareAsync(
            scope, runGuidForSnapshot, cancellationToken);

        if (sealedRun?.GoldenManifest is not ManifestDocument sealedManifest)
            return FindingsConflict("The committed golden manifest is missing.");

        try
        {
            RunExportSealedManifestHashGuard.EnsureGoldenManifestSealedHashOrThrow(
                sealedManifest, runGuidForSnapshot, manifestHashService);
        }
        catch (ConflictException ex)
        {
            return FindingsConflict(ex.Message);
        }

        var runRecord = await authorityRunRepository.GetByIdAsync(scope, runGuidForSnapshot, cancellationToken);
        Guid? findingsSnapshotId = runRecord?.FindingsSnapshotId;
        IReadOnlyList<Finding> snapshotFindings = [];

        if (findingsSnapshotId is Guid snapshotId)
        {
            // Verify the sealed pointer and full scope before entering the findings cache.

            if (snapshotId == Guid.Empty || sealedManifest.FindingsSnapshotId != snapshotId
                || runRecord!.RunId != runGuidForSnapshot || runRecord.TenantId != scope.TenantId
                || runRecord.WorkspaceId != scope.WorkspaceId || runRecord.ScopeProjectId != scope.ProjectId)
                return FindingsConflict("The committed findings snapshot is unavailable for this review.");

            FindingsSnapshot? snapshot = await findingsSnapshotRepository.GetByIdAsync(scope, snapshotId, cancellationToken);

            if (snapshot is null || snapshot.RunId != runGuidForSnapshot || snapshot.FindingsSnapshotId != snapshotId)
                return FindingsConflict("The committed findings snapshot is unavailable for this review.");

            snapshotFindings = snapshot.Findings;
        }
        else if (sealedManifest.FindingsSnapshotId != Guid.Empty)
        {
            return FindingsConflict("The committed findings snapshot is unavailable for this review.");
        }

        var rows = PrepareTemporalBoundRows(detail, snapshotFindings, runGuidForSnapshot, scope);
        string[] findingIds = ArchitectureRunFindingsCsvFormatter.CollectFindingIds(rows.Detail)
            .Concat(rows.Additional.Select(finding => finding.FindingId.Trim())).ToArray();

        IReadOnlyDictionary<string, RunFindingExternalTrackingProjection> trackingByFindingId =
            await runFindingExternalTrackingEnrichmentService.LoadForFindingsAsync(
                scope.TenantId,
                findingsSnapshotId,
                findingIds,
                cancellationToken);

        string csv = rows.Render(trackingByFindingId);
        int findingCount = rows.FindingCount;

        Guid? auditRunId = AuthorityRunIdentifier.TryParse(runId, out Guid runGuidForAudit) ? runGuidForAudit : null;

        DateTime utcStamp = TimeProvider.System.GetUtcNow().UtcDateTime;
        string timeSegment = exportFormatter.FormatAttachmentSegmentUtc(utcStamp);
        string safeRunStem = auditRunId.HasValue
            ? runGuidForAudit.ToString("N", CultureInfo.InvariantCulture)
            : AuthorityRunIdentifier.SanitizeForFileStem(runId);

        string downloadName = $"architecture-run-{safeRunStem}-findings-{timeSegment}.csv";

        return new RunFindingsCsvExportQueryResult
        {
            Outcome = RunFindingsQueryOutcome.Success,
            CsvBytes = Encoding.UTF8.GetBytes(csv),
            DownloadName = downloadName,
            FindingCount = findingCount,
            AuditRunId = auditRunId
        };
    }

    internal sealed record TemporalBoundRows(ArchitectureRunDetail Detail, IReadOnlyList<Finding> Additional, bool Omitted)
    {
        internal int FindingCount => ArchitectureRunFindingsCsvFormatter.CountFindingsInDetail(Detail) + Additional.Count;

        internal string Render(IReadOnlyDictionary<string, RunFindingExternalTrackingProjection>? tracking = null)
        {
            string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(Detail, tracking, Additional);
            return Omitted ? TemporalHoldReviewerLine + "\n" + csv : csv;
        }
    }

    // Call only after validating the sealed snapshot pointer and its run and scope.
    internal static TemporalBoundRows PrepareTemporalBoundRows(ArchitectureRunDetail detail,
        IReadOnlyList<Finding> snapshotFindings, Guid runId, ScopeContext scope)
    {
        var eligible = snapshotFindings.Where(finding => !AuthorityFindingAuthorityGate.IsAgentResultFinding(finding) ||
            AuthorityFindingAuthorityGate.ReadAgentInventoryReceipt(finding) is { } receipt &&
            receipt.RunId == runId && receipt.TenantId == scope.TenantId &&
            receipt.WorkspaceId == scope.WorkspaceId && receipt.ProjectId == scope.ProjectId).ToArray();

        // An otherwise verified AgentResult representation cannot override a retained hold.
        var heldIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool omitted = false;

        foreach (var finding in eligible)
        {
            if (TemporalConclusionGate.BlockingReason(finding) is null)
                continue;

            if (!string.IsNullOrWhiteSpace(finding.FindingId))
                heldIds.Add(finding.FindingId.Trim());
            omitted |= DecisionGradeFindingExportFilter.IsDecisionGradeForExport(finding);
        }

        var authorized = PrepareAuthorizedFindingRows(detail, runId, scope);

        if (heldIds.Count != 0)
        {
            foreach (var result in authorized.Results ?? [])
            {
                int removed = result.Findings.RemoveAll(finding =>
                    DecisionGradeFindingExportFilter.IsDecisionGradeForExport(finding) && heldIds.Contains(finding.FindingId.Trim()));
                omitted |= removed > 0;
            }
        }

        return new(authorized, ArchitectureRunFindingsCsvFormatter.SelectAdditionalAuthorityFindings(authorized,
            eligible.Where(finding => TemporalConclusionGate.BlockingReason(finding) is null &&
                !heldIds.Contains(finding.FindingId.Trim())).ToArray()), omitted);
    }

    // The formatter deals only with row shape. Apply the authority and scope check at the export boundary.
    internal static ArchitectureRunDetail PrepareAuthorizedFindingRows(
        ArchitectureRunDetail detail, Guid runId, ScopeContext scope) =>
        new()
        {
            Results = (detail.Results ?? []).Where(result => result is not null).Select(result => new AgentResult
            {
                ResultId = result.ResultId,
                TaskId = result.TaskId,
                RunId = result.RunId,
                AgentType = AgentResultEnvelopeAgentTypeResolver.ResolveAgentType(result),
                Findings = (result.Findings ?? []).Where(finding => finding is not null &&
                    (!DecisionGradeFindingExportFilter.IsDecisionGradeForExport(finding) ||
                     Guid.TryParse(result.RunId, out Guid resultRun) && resultRun == runId &&
                     DecisionGradeFindingExportFilter.IsVerifiedAgentFindingForExport(finding, runId, scope))).ToList(),
            }).ToList(),
        };

    private static RunFindingsCsvExportQueryResult FindingsConflict(string detail) => new()
    {
        Outcome = RunFindingsQueryOutcome.Conflict,
        ProblemDetail = detail,
    };
}
