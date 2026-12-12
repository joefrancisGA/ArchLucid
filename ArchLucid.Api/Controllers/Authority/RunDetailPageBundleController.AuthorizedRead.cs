using ArchLucid.Api.ProblemDetails;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Queries;

using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.Authority;

public sealed partial class RunDetailPageBundleController
{
    /// <summary>
    ///     Share gate, scoped detail load, not-found, and sealed-manifest conflict for every page bundle.
    ///     Callers choose the detail query so buyer-summary and full-detail loads stay distinct.
    /// </summary>
    private async Task<RunDetailPageBundleAuthorizedRead> TryBeginPageBundleReadAsync(
        Guid runId,
        Func<ScopeContext, Guid, CancellationToken, Task<RunDetailDto?>> loadDetailAsync,
        CancellationToken cancellationToken,
        bool requirePinnedManifestDocument = false)
    {
        ArgumentNullException.ThrowIfNull(loadDetailAsync);

        ScopeContext scope = _scopeProvider.GetCurrentScope();
        IActionResult? denied = await EnsurePageBundleRunShareReadAllowedAsync(
                scope,
                runId,
                cancellationToken)
            .ConfigureAwait(false);

        if (denied is not null)
            return RunDetailPageBundleAuthorizedRead.Stopped(scope, denied);

        RunDetailDto? detail = await loadDetailAsync(scope, runId, cancellationToken).ConfigureAwait(false);

        if (detail is null)
        {
            return RunDetailPageBundleAuthorizedRead.Stopped(
                scope,
                this.NotFoundProblem($"Run '{runId}' was not found.", ProblemTypes.RunNotFound));
        }

        IActionResult? sealedGuardResult = requirePinnedManifestDocument
            ? await EnsureCriticalSealedManifestReadAllowedAsync(scope, detail, runId, cancellationToken)
                .ConfigureAwait(false)
            : EnsureSealedManifestReadAllowed(detail, runId);

        if (sealedGuardResult is not null)
            return RunDetailPageBundleAuthorizedRead.Stopped(scope, sealedGuardResult);

        return RunDetailPageBundleAuthorizedRead.Ready(scope, detail);
    }
}
