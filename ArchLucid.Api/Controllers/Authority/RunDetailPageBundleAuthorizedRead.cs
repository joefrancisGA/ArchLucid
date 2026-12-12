using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Queries;

using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.Authority;

/// <summary>
///     Share, missing-run, and sealed-manifest outcome shared by the three run-detail page bundles.
///     <see cref="Terminal"/> is set when the action must return immediately.
///     <see cref="Detail"/> is set only when the preamble authorized the read.
/// </summary>
public sealed class RunDetailPageBundleAuthorizedRead
{
    private RunDetailPageBundleAuthorizedRead(ScopeContext scope, RunDetailDto? detail, IActionResult? terminal)
    {
        Scope = scope ?? throw new ArgumentNullException(nameof(scope));
        Detail = detail;
        Terminal = terminal;
    }

    public ScopeContext Scope { get; }

    public RunDetailDto? Detail { get; }

    public IActionResult? Terminal { get; }

    public static RunDetailPageBundleAuthorizedRead Stopped(ScopeContext scope, IActionResult terminal)
    {
        ArgumentNullException.ThrowIfNull(terminal);

        return new RunDetailPageBundleAuthorizedRead(scope, detail: null, terminal);
    }

    public static RunDetailPageBundleAuthorizedRead Ready(ScopeContext scope, RunDetailDto detail)
    {
        ArgumentNullException.ThrowIfNull(detail);

        return new RunDetailPageBundleAuthorizedRead(scope, detail, terminal: null);
    }

    /// <summary>Detail loaded after share and sealed-manifest checks both passed.</summary>
    public RunDetailDto RequireDetail()
    {
        if (Terminal is not null || Detail is null)
            throw new InvalidOperationException("Page-bundle preamble did not authorize a run detail.");

        return Detail;
    }
}
