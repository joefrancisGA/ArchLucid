namespace ArchLucid.Application.Governance;

/// <summary>
/// FND-138 offline evaluator for approved conditional-acceptance predicates against fresh evidence.
/// Mirrors the FND-140 full-state oracle without mutating waivers or sending notices.
/// </summary>
internal static class ConditionalRiskAcceptanceConditionValidity
{
    internal enum Outcome
    {
        Covered,
        ReviewRequired,
        EvidenceInsufficient,
        Expired,
        LegacyUnverified,
        Unauthorized,
        OutOfScope,
    }

    internal sealed record ApprovedConditions(
        IReadOnlyList<string> Surface,
        int BaselineRisk,
        int MaterialIncrease,
        bool ControlRequired);

    internal sealed record ObservedEvidence(
        IReadOnlyList<string> Surface,
        int Risk,
        IReadOnlyList<bool> ControlObservations,
        int? ControlValidUntilTick = null);

    internal sealed record Approval(
        IReadOnlyList<string> Scope,
        string ApproverId,
        int ApprovedAtTick,
        int ExpiresAtTick,
        ApprovedConditions? Conditions);

    internal static Outcome Evaluate(
        IReadOnlyList<string> worldScope,
        IReadOnlyCollection<string> authorizedApprovers,
        Approval approval,
        ObservedEvidence? evidence,
        int atTick)
    {
        ArgumentNullException.ThrowIfNull(worldScope);
        ArgumentNullException.ThrowIfNull(authorizedApprovers);
        ArgumentNullException.ThrowIfNull(approval);

        if (!SameScope(worldScope, approval.Scope))
            return Outcome.OutOfScope;

        if (!ContainsToken(authorizedApprovers, approval.ApproverId) || atTick < approval.ApprovedAtTick)
            return Outcome.Unauthorized;

        if (atTick >= approval.ExpiresAtTick)
            return Outcome.Expired;

        if (approval.Conditions is null)
            return Outcome.LegacyUnverified;

        if (evidence is null)
            return Outcome.EvidenceInsufficient;

        ApprovedConditions conditions = approval.Conditions;
        IReadOnlyList<bool> control = atTick < (evidence.ControlValidUntilTick ?? int.MaxValue)
            ? evidence.ControlObservations
            : Array.Empty<bool>();

        bool material = SurfaceExpanded(conditions.Surface, evidence.Surface)
            || evidence.Risk >= conditions.BaselineRisk + conditions.MaterialIncrease
            || (conditions.ControlRequired && IsOnlyFalse(control));

        if (material)
            return Outcome.ReviewRequired;

        if (conditions.ControlRequired && !IsOnlyTrue(control))
            return Outcome.EvidenceInsufficient;

        return Outcome.Covered;
    }

    internal static string ToWire(Outcome outcome) => outcome switch
    {
        Outcome.Covered => "covered",
        Outcome.ReviewRequired => "review-required",
        Outcome.EvidenceInsufficient => "evidence-insufficient",
        Outcome.Expired => "expired",
        Outcome.LegacyUnverified => "legacy-unverified",
        Outcome.Unauthorized => "unauthorized",
        Outcome.OutOfScope => "out-of-scope",
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, null),
    };

    private static bool SameScope(IReadOnlyList<string> left, IReadOnlyList<string> right) =>
        left.Count == right.Count
        && left.Zip(right, (a, b) => string.Equals(a, b, StringComparison.Ordinal)).All(equal => equal);

    private static bool ContainsToken(IReadOnlyCollection<string> values, string token) =>
        values.Any(value => string.Equals(value, token, StringComparison.Ordinal));

    private static bool SurfaceExpanded(IReadOnlyList<string> approved, IReadOnlyList<string> observed)
    {
        HashSet<string> allowed = new(approved, StringComparer.Ordinal);
        return observed.Any(token => !allowed.Contains(token));
    }

    private static bool IsOnlyFalse(IReadOnlyList<bool> control) =>
        control.Count == 1 && control[0] == false;

    private static bool IsOnlyTrue(IReadOnlyList<bool> control) =>
        control.Count == 1 && control[0];
}
