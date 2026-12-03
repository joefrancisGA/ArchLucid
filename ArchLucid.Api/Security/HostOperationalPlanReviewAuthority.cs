using ArchLucid.Application.Common;
using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace ArchLucid.Api.Security;

/// <summary>Connects existing authenticated HTTP review to an independently provisioned current reviewed-plan source.</summary>
public sealed class HostOperationalPlanReviewAuthority(
    IHttpContextAccessor http,
    IScopeContextProvider scopeProvider,
    IActorContext actors,
    IAuthorizationService authorization,
    IReviewedOperationalPlanSource? reviewedSource = null) : IOperationalPlanReviewAuthority
{
    public async Task<AuthorizedOperationalPlan?> ResolveAsync(ProjectScopeKey scope, Guid planId, string actorKey,
        OperationalPlanReviewIntent intent, EmergencyOperationalReview? emergency, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (reviewedSource is null || http.HttpContext?.User is not { Identity.IsAuthenticated: true } actor
            || planId == Guid.Empty || !Enum.IsDefined(intent)
            || !string.Equals(actors.GetActorId(), actorKey, StringComparison.OrdinalIgnoreCase)
            || (intent == OperationalPlanReviewIntent.EmergencyApprove) != (emergency is not null))
            return null;

        var active = scopeProvider.GetCurrentScope();
        if (!scope.Matches(active.TenantId, active.WorkspaceId, active.ProjectId))
            return null;

        var policy = intent == OperationalPlanReviewIntent.Inspect ? ArchLucidPolicies.ReadAuthority : ArchLucidPolicies.ExecuteAuthority;
        var result = await authorization.AuthorizeAsync(actor,
            new EvidenceReadResource(scope.TenantId, scope.WorkspaceId, scope.ProjectId, planId), policy);
        cancellationToken.ThrowIfCancellationRequested();
        if (!result.Succeeded)
            return null;

        // The source separately checks current plan-specific human authority and any incident grant.
        return await reviewedSource.ReadForActorAsync(scope, planId, actorKey, intent, emergency, cancellationToken);
    }
}
