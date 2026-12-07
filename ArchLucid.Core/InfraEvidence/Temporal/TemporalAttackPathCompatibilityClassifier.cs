using ArchLucid.Core.Scoping;

namespace ArchLucid.Core.InfraEvidence.Temporal;

/// <summary>
/// Offline compatibility check for attack-path assertions. Overlapping collection windows alone do not prove coexistence.
/// </summary>
public static class TemporalAttackPathCompatibilityClassifier
{
    public static TemporalAttackPathCompatibilityAssessment Assess(
        ProjectSnapshotScopeKey scope,
        PathTemporalSemantics semantics,
        IReadOnlyList<TemporalPathAssertionBinding> requiredAssertions,
        IReadOnlyList<TemporalObservation> observations)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(requiredAssertions);
        ArgumentNullException.ThrowIfNull(observations);

        if (semantics != PathTemporalSemantics.SimultaneousState)
            return new(TemporalAttackPathCompatibilityOutcome.Unknown, null, null, [], "unsupported-path-temporal-semantics");

        if (requiredAssertions.Count is 0 or > TemporalEvidenceLimits.MaximumRequirements
            || observations.Count > TemporalEvidenceLimits.MaximumRequirements)
            return new(TemporalAttackPathCompatibilityOutcome.Unknown, null, null, [], "invalid-path-assertions");

        var expected = new Dictionary<TemporalRequirement, string>();
        foreach (var binding in requiredAssertions)
        {
            if (binding?.Requirement is not { } requirement || binding.Requirement.ResourceId == Guid.Empty
                || !TemporalEvidenceIntersection.Token(binding.EvidenceId, TemporalEvidenceLimits.MaximumEvidenceReferenceLength)
                || !TemporalEvidenceIntersection.Token(requirement.AssertionKey))
                return new(TemporalAttackPathCompatibilityOutcome.Unknown, null, null, [], "invalid-path-assertions");

            if (!expected.TryAdd(requirement, binding.EvidenceId) &&
                !string.Equals(expected[requirement], binding.EvidenceId, StringComparison.Ordinal))
                return new(TemporalAttackPathCompatibilityOutcome.Unknown, null, null, [], "ambiguous-path-assertion-bindings");
        }

        if (observations.Any(o => o is null || o.Scope != scope || o.Subject is null ||
            !expected.TryGetValue(o.Subject, out string? evidenceId) ||
            !string.Equals(o.EvidenceId, evidenceId, StringComparison.Ordinal)))
            return new(TemporalAttackPathCompatibilityOutcome.Unknown, null, null, [], "path-evidence-identity-mismatch");

        var intersection = TemporalEvidenceIntersection.Assess(scope, expected.Keys.ToArray(), observations);
        return intersection.Status switch
        {
            TemporalIntersectionOutcome.Coherent => new(
                TemporalAttackPathCompatibilityOutcome.Compatible,
                intersection.CommonFromUtc,
                intersection.CommonUntilUtc,
                [],
                intersection.Reason),
            TemporalIntersectionOutcome.Incompatible => new(
                TemporalAttackPathCompatibilityOutcome.Incompatible,
                null,
                null,
                intersection.Unresolved,
                intersection.Reason),
            _ => new(
                TemporalAttackPathCompatibilityOutcome.Unknown,
                null,
                null,
                intersection.Unresolved,
                intersection.Reason),
        };
    }
}