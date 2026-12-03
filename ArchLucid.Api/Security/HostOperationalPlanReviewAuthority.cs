using ArchLucid.Application.Common;
using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Application.OperationalDependencies;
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
    OperationalSafetyPolicySettings policySettings,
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
        var reviewed = await reviewedSource.ReadForActorAsync(scope, planId, actorKey, intent, emergency, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        if (reviewed is null || reviewed.Intent != intent
            || !string.Equals(reviewed.ActorKey, actorKey, StringComparison.OrdinalIgnoreCase)
            || reviewed.Pin.PlanId != planId
            || !scope.Matches(reviewed.Pin.Scope.TenantId, reviewed.Pin.Scope.WorkspaceId, reviewed.Pin.Scope.ProjectId)
            || OperationalPlanPreflight.Capture(reviewed.Dossier) is not { } capture || capture.Pin != reviewed.Pin)
            return null;

        // A valid dossier is historical evidence of what the reviewer saw, not proof that
        // those settings are still effective. Check each exact service against current FND-120
        // settings. The bound approval path calls this authority again after its audit write.
        var project = new OperationalDependencyScope(scope.TenantId, scope.WorkspaceId, scope.ProjectId);
        Dictionary<string, PinnedOperationalSafetyPolicy> current = new(StringComparer.Ordinal);
        foreach (var stage in capture.Dossier.Assessments)
        {
            if (stage.Context.Scope != project || !OperationalSafetyPolicyRules.Matches(stage.Policy, stage.Context))
                return null;

            string serviceId = stage.Context.ServiceId;
            if (!current.TryGetValue(serviceId, out var effective))
            {
                effective = await policySettings.PinAsync(stage.Context, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                current.Add(serviceId, effective);
            }

            if (effective.UnavailableReason is not null || !string.Equals(effective.Pin, stage.Policy.Pin, StringComparison.Ordinal))
                return null;
        }

        return current.Count == capture.Dossier.Plan.AffectedServiceIds.Count
            ? reviewed with { Dossier = capture.Dossier }
            : null;
    }
}
