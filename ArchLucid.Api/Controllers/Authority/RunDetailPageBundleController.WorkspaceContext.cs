using ArchLucid.Api.Contracts;
using ArchLucid.Api.Models.Runs;
using ArchLucid.Api.ProblemDetails;
using ArchLucid.Api.Support;
using ArchLucid.Application;
using ArchLucid.Application.Runs;
using ArchLucid.Contracts.Runs;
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
            RunDetailPageBundleAuthorizedRead authorized = await TryBeginPageBundleReadAsync(
                    runId,
                    (scope, id, ct) => _queryService.GetRunDetailAsync(scope, id, ct),
                    cancellationToken)
                .ConfigureAwait(false);

            if (authorized.Terminal is not null)
                return authorized.Terminal;

            RunDetailDto? currentDetail = await _queryService
                .GetRunDetailForManifestCompareAsync(authorized.Scope, runId, cancellationToken)
                .ConfigureAwait(false);

            if (currentDetail is null)
            {
                return this.NotFoundProblem($"Run '{runId}' was not found.", ProblemTypes.RunNotFound);
            }

            IActionResult? sealedGuardResult = EnsureSealedManifestReadAllowed(currentDetail, runId);

            if (sealedGuardResult is not null)
                return sealedGuardResult;

            IRunDetailPageBundleShareAccess shareAccess =
                new RunDetailPageBundleShareAccess(_architectureShareAccessGate, this, User);

            RunDetailWorkspaceContextBundleReadModel? bundle = await _workspaceContextBundleReadService
                .BuildAsync(authorized.Scope, runId, shareAccess, cancellationToken)
                .ConfigureAwait(false);

            if (bundle is null)
            {
                return this.NotFoundProblem($"Run '{runId}' was not found.", ProblemTypes.RunNotFound);
            }

            RunComparisonResponse? priorComparison = null;

            if (bundle.PriorCompare?.Comparison is not null)
                priorComparison = MapRunComparison(bundle.PriorCompare.Comparison);

            RunDetailWorkspaceContextBundleResponse body = new()
            {
                RecentProjectRuns = bundle.RecentProjectRuns.Select(ToRunSummaryResponse).ToList(),
                PriorCommittedRunComparison = priorComparison,
                PriorCommittedRunId = bundle.PriorCommittedRunId,
                PriorCommittedRunCreatedUtc = bundle.PriorCommittedRunCreatedUtc,
                PriorCommittedRunComparisonBlockedReason = bundle.PriorCompare?.BlockedReason,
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