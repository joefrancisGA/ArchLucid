using ArchLucid.Contracts.SecureNow;

namespace ArchLucid.Application.SecureNow;

/// <summary>FND-151 slice 1: deterministic transition precheck from evidenced capabilities only.</summary>
public static class AttackerSecurityStateTransitionEvaluator
{
    public static SecurityStateTransitionVerdict Evaluate(SecurityStateTransitionRequest request, DateTimeOffset evaluatedUtc)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (evaluatedUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Evaluation timestamp must be UTC.", nameof(evaluatedUtc));
        }

        List<string> blocking = [];

        if (string.IsNullOrWhiteSpace(request.FromState.PrincipalId))
        {
            blocking.Add("principal_unspecified");
        }

        if (string.IsNullOrWhiteSpace(request.FromState.TenantScope))
        {
            blocking.Add("tenant_scope_unspecified");
        }

        if (request.EvidenceReferenceIds.Count == 0)
        {
            blocking.Add("transition_evidence_absent");
        }

        if (request.FromState.ValidUntilUtc is { } expiry && evaluatedUtc >= expiry.ToUniversalTime())
        {
            blocking.Add("capability_expired");
        }

        HashSet<string> held = request.FromState.EffectiveCapabilities.ToHashSet(StringComparer.Ordinal);
        foreach (string required in request.RequiredCapabilities)
        {
            if (!held.Contains(required))
            {
                blocking.Add($"missing_capability:{required}");
            }
        }

        bool supported = blocking.Count == 0;
        return new SecurityStateTransitionVerdict
        {
            Supported = supported,
            Classification = supported ? "supported-within-model" : "unsupported-within-model",
            BlockingReasons = blocking.Order(StringComparer.Ordinal).ToList(),
        };
    }
}