using System.Security.Claims;

using ArchLucid.Application.Runs;
using ArchLucid.Core.Scoping;

using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Support;

/// <summary>HTTP-backed <see cref="IRunDetailPageBundleShareAccess"/> for page-bundle routes.</summary>
public sealed class RunDetailPageBundleShareAccess(
    IArchitectureShareAccessGate gate,
    ControllerBase controller,
    ClaimsPrincipal user) : IRunDetailPageBundleShareAccess
{
    private readonly IArchitectureShareAccessGate _gate =
        gate ?? throw new ArgumentNullException(nameof(gate));

    private readonly ControllerBase _controller =
        controller ?? throw new ArgumentNullException(nameof(controller));

    private readonly ClaimsPrincipal _user = user ?? throw new ArgumentNullException(nameof(user));

    public async Task<bool> CanReadArchitectureAsync(
        ScopeContext scope,
        Guid architectureId,
        CancellationToken cancellationToken = default)
    {
        IActionResult? denied = await _gate
            .EnsureArchitectureReadAllowedAsync(_controller, _user, scope, architectureId, cancellationToken)
            .ConfigureAwait(false);

        return denied is null;
    }

    public async Task<bool> CanReadRunAsync(
        ScopeContext scope,
        Guid runId,
        CancellationToken cancellationToken = default)
    {
        IActionResult? denied = await _gate
            .EnsureRunReadAllowedAsync(_controller, _user, scope, runId, cancellationToken)
            .ConfigureAwait(false);

        return denied is null;
    }
}