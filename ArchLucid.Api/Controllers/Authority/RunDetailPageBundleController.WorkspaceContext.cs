using ArchLucid.Api.Contracts;
using ArchLucid.Api.Models.Runs;
using ArchLucid.Api.ProblemDetails;
using ArchLucid.Api.Support;
using ArchLucid.Application;
using ArchLucid.Application.Analysis;
using ArchLucid.Application.Runs;
using ArchLucid.Contracts.Runs;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Coordination.Compare;
using ArchLucid.Persistence.Queries;

using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.Authority;

public sealed partial class RunDetailPageBundleController
{
    /// <summary>Deferred workspace context: recent project runs and prior-committed compare when applicable.</summary>
    [HttpGet("workspace-context-bundle")]
    [ProducesResponseType(typeof(RunDetailWorkspaceContextBundleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetWorkspaceContextBundle(Guid runId, CancellationToken cancellationToken)
    {
        try
        {
            ScopeContext scope = _scopeProvider.GetCurrentScope();

            IActionResult? denied = await EnsurePageBundleRunShareReadAllowedAsync(
                scope, runId, cancellationToken);
            if (denied is not null)
                return denied;

            RunDetailDto? currentDetail =
                await _queryService.GetRunDetailAsync(scope, runId, cancellationToken).ConfigureAwait(false);

            if (currentDetail is null)
            {
                return this.NotFoundProblem($"Run '{runId}' was not found.", ProblemTypes.RunNotFound);
            }

            IActionResult? sealedGuardResult = EnsureSealedManifestReadAllowed(currentDetail, runId);

            if (sealedGuardResult is not null)
                return sealedGuardResult;

            RunSummaryDto? currentRun =
                await _queryService.GetRunSummaryAsync(scope, runId, cancellationToken).ConfigureAwait(false);

            if (currentRun is null)
            {
                return this.NotFoundProblem($"Run '{runId}' was not found.", ProblemTypes.RunNotFound);
            }

            IReadOnlyList<RunSummaryDto> projectRuns = await _queryService
                .ListRunsByProjectAsync(scope, currentRun.ProjectId, DeferredProjectRunTake, cancellationToken)
                .ConfigureAwait(false);

            RunSummaryDto? priorCommittedRun = await _queryService
                .GetPriorCommittedRunSummaryBeforeCurrentAsync(
                    scope,
                    runId,
                    currentRun.ProjectId,
                    currentRun.CreatedUtc,
                    cancellationToken)
                .ConfigureAwait(false);

            // The current run's share decision does not grant access to
            // unrelated runs in the same project. Check each distinct linked
            // architecture once (max DeferredProjectRunTake entries), while
            // legacy runs with no architecture retain their existing policy.
            Dictionary<Guid, bool> readableArchitectures = new();
            List<RunSummaryDto> visibleProjectRuns = [];
            foreach (RunSummaryDto candidate in projectRuns)
            {
                if (candidate.RunId == runId || candidate.ArchitectureId is not Guid architectureId)
                {
                    visibleProjectRuns.Add(candidate);
                    continue;
                }

                if (!readableArchitectures.TryGetValue(architectureId, out bool canRead))
                {
                    IActionResult? architectureDenied =
                        await _architectureShareAccessGate.EnsureArchitectureReadAllowedAsync(
                            this, User, scope, architectureId, cancellationToken)
                            .ConfigureAwait(false);
                    canRead = architectureDenied is null;
                    readableArchitectures.Add(architectureId, canRead);
                }

                if (canRead)
                    visibleProjectRuns.Add(candidate);
            }

            // The prior comparison can include a run outside the returned
            // recent-page window. Authorize it independently before loading
            // its full comparison payload or reporting its identifier.
            if (priorCommittedRun is not null && priorCommittedRun.RunId != runId)
            {
                IActionResult? priorDenied = await EnsurePageBundleRunShareReadAllowedAsync(
                    scope, priorCommittedRun.RunId, cancellationToken).ConfigureAwait(false);
                if (priorDenied is not null)
                    priorCommittedRun = null;
            }

            RunComparisonResponse? priorComparison = null;
            string? priorComparisonBlockedReason = null;

            if (priorCommittedRun is not null)
            {
                RunDetailWorkspacePriorCompareReadModel priorCompare = await _workspacePriorCompareReadService
                    .LoadAsync(scope, priorCommittedRun.RunId, runId, cancellationToken)
                    .ConfigureAwait(false);

                priorComparisonBlockedReason = priorCompare.BlockedReason;

                if (priorCompare.Comparison is not null)
                    priorComparison = MapRunComparison(priorCompare.Comparison);
            }

            RunDetailWorkspaceContextBundleResponse body = new()
            {
                RecentProjectRuns = visibleProjectRuns.Select(ToRunSummaryResponse).ToList(),
                PriorCommittedRunComparison = priorComparison,
                PriorCommittedRunId = priorCommittedRun?.RunId,
                PriorCommittedRunCreatedUtc = priorCommittedRun?.CreatedUtc,
                PriorCommittedRunComparisonBlockedReason = priorComparisonBlockedReason,
            };

            return Ok(body);
        }
        catch (ConflictException ex)
        {
            return MapRunDetailPageBundleSealedManifestConflict(ex);
        }
    }

    private static RunComparisonResponse MapRunComparison(RunComparisonResult result)
    {
        return new RunComparisonResponse
        {
            LeftRunId = result.LeftRunId,
            RightRunId = result.RightRunId,
            RunLevelDiffs = result.RunLevelDiffs.Select(MapDiff).ToList(),
            ManifestComparison = result.ManifestComparison is null
                ? null
                : MapManifestComparison(result.ManifestComparison),
            RunLevelDiffCount = result.RunLevelDiffs.Count,
            HasManifestComparison = result.ManifestComparison is not null,
        };
    }

    private static ManifestComparisonResponse MapManifestComparison(ManifestComparisonResult result)
    {
        return new ManifestComparisonResponse
        {
            LeftManifestId = result.LeftManifestId,
            RightManifestId = result.RightManifestId,
            LeftManifestHash = result.LeftManifestHash,
            RightManifestHash = result.RightManifestHash,
            AddedCount = result.AddedCount,
            RemovedCount = result.RemovedCount,
            ChangedCount = result.ChangedCount,
            Diffs = result.Diffs.Select(MapDiff).ToList(),
            DiffCount = result.Diffs.Count,
        };
    }

    private static DiffItemResponse MapDiff(DiffItem item)
    {
        return new DiffItemResponse
        {
            Section = item.Section,
            Key = item.Key,
            DiffKind = item.DiffKind,
            BeforeValue = item.BeforeValue,
            AfterValue = item.AfterValue,
            Notes = item.Notes,
        };
    }

    private static RunSummaryResponse ToRunSummaryResponse(RunSummaryDto summary) =>
        AuthorityRunReadHandlers.ToRunSummaryResponse(summary);

    private static ManifestSummaryResponse ToManifestSummaryResponse(ManifestSummaryDto summary)
    {
        return new ManifestSummaryResponse
        {
            ManifestId = summary.ManifestId,
            RunId = summary.RunId,
            CreatedUtc = summary.CreatedUtc,
            ManifestHash = summary.ManifestHash,
            RuleSetId = summary.RuleSetId,
            RuleSetVersion = summary.RuleSetVersion,
            DecisionCount = summary.DecisionCount,
            WarningCount = summary.WarningCount,
            UnresolvedIssueCount = summary.UnresolvedIssueCount,
            Status = summary.Status,
            HasWarnings = summary.WarningCount > 0,
            HasUnresolvedIssues = summary.UnresolvedIssueCount > 0,
            OperatorSummary =
                $"{summary.DecisionCount} decisions, {summary.WarningCount} warnings, {summary.UnresolvedIssueCount} unresolved issues, status {summary.Status}",
            TopDecisionSynopses = summary.TopDecisionSynopses,
            FeasibilityVerdict = summary.FeasibilityVerdict,
            EffectiveGovernanceAtCommit = summary.EffectiveGovernanceAtCommit,
            ReviewStandardsAtCommit = summary.ReviewStandardsAtCommit,
        };
    }
}
