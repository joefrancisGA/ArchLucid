using ArchLucid.Api.ProblemDetails;
using ArchLucid.Application;
using ArchLucid.Core.Scoping;
using ArchLucid.Application.Runs.Finalization;
using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Queries;

using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.Authority;

public sealed partial class RunDetailPageBundleController
{
    /// <summary>
    /// Apply the existing run-sharing decision before any buyer detail,
    /// timeline, comparison, or manifest-derived data is read.
    /// </summary>
    private Task<IActionResult?> EnsurePageBundleRunShareReadAllowedAsync(
        ScopeContext scope, Guid runId, CancellationToken cancellationToken) =>
        _architectureShareAccessGate.EnsureRunReadAllowedAsync(
            this, User, scope, runId, cancellationToken);

    /// <summary>
    ///     Buyer-summary loads soft-fail a corrupt golden manifest to null.
    ///     A pinned id with no document must still be checked before the critical bundle is built.
    /// </summary>
    private async Task<IActionResult?> EnsureCriticalSealedManifestReadAllowedAsync(
        ScopeContext scope,
        RunDetailDto detail,
        Guid runId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(detail);

        if (detail.Run is null || detail.Run.GoldenManifestId is not Guid pinnedId)
            return null;

        if (detail.GoldenManifest is not null)
            return EnsureSealedManifestReadAllowed(detail, runId);

        RunDetailDto? pinned = await _queryService
            .GetRunDetailForManifestCompareAsync(scope, runId, cancellationToken)
            .ConfigureAwait(false);

        if (pinned?.GoldenManifest is null)
        {
            return MapRunDetailPageBundleSealedManifestConflict(
                new ConflictException(
                    $"Run '{runId:D}' references a missing golden manifest '{pinnedId:D}'."));
        }

        return EnsureSealedManifestReadAllowed(pinned, runId);
    }

    private IActionResult? EnsureSealedManifestReadAllowed(RunDetailDto detail, Guid runId)
    {
        if (detail.GoldenManifest is null)
            return null;

        try
        {
            SealedManifestReadGuard.EnsureSealedManifestHashMatchesOrThrow(
                detail.GoldenManifest,
                runId.ToString("D"),
                _manifestHashService);
        }
        catch (ConflictException ex)
        {
            return MapRunDetailPageBundleSealedManifestConflict(ex);
        }

        return null;
    }

    /// <summary>
    ///     Maps run detail page bundle read <see cref="ConflictException" /> raised via sealed-manifest guards to OpenAPI **409**.
    /// </summary>
    private IActionResult MapRunDetailPageBundleSealedManifestConflict(ConflictException ex) =>
        this.ConflictProblem(ex.Message, ProblemTypes.Conflict);

    private static string MapRunDetailPageBundlePriorCompareSealedManifestBlockedReason(ConflictException ex) =>
        ex.Message;
}
