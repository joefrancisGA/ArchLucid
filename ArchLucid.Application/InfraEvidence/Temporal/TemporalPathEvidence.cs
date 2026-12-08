using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.Temporal;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using static ArchLucid.Application.InfraEvidence.Temporal.TemporalEvidence;

namespace ArchLucid.Application.InfraEvidence.Temporal;

/// <summary>Validates temporal support for a retained path, not path discovery or execution verification.</summary>
internal static class TemporalPathEvidence
{
    internal sealed record Assertion(Requirement Requirement, string EvidenceId);
    internal sealed record HopAssertion(Guid HopRowId, Assertion Assertion);

    // Produced from authorized evidence. Completeness includes inherited controls, resource lifetime,
    // and negative dependencies, not merely the count of persisted hops.
    internal sealed record Manifest(ProjectSnapshotScopeKey Scope, Guid PathId, bool Complete,
        IReadOnlyList<HopAssertion> Hops, IReadOnlyList<Assertion> AdditionalRequirements);

    internal static Assessment Assess(ProjectSnapshotScopeKey scope, SecurityEvidencePathWithHops candidate,
        Manifest manifest, IReadOnlyList<Observation> observations)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(observations);

        var path = candidate.Path;
        if (path.PathId == Guid.Empty || manifest.PathId != path.PathId || manifest.Scope != scope ||
            path.SnapshotId != scope.SnapshotId || !scope.Project.Matches(path.TenantId, path.WorkspaceId, path.ProjectId))
            return Unknown("path-evidence-scope-mismatch");

        PathTemporalSemantics semantics = RetainedSecurityEvidencePathTemporalProducer.ResolveSemantics(path.PathKind);

        if (semantics != PathTemporalSemantics.SimultaneousState)
            return Unknown("unsupported-path-temporal-semantics");

        if (!manifest.Complete || candidate.Hops.Count is 0 or > MaximumRequirements ||
            manifest.Hops.Count != candidate.Hops.Count ||
            manifest.AdditionalRequirements.Count > MaximumRequirements - candidate.Hops.Count ||
            observations.Count > MaximumRequirements || !SupportedConfidence(path.PathConfidenceBand))
            return Unknown("path-evidence-incomplete");

        var expected = new Dictionary<Requirement, string>();
        var byHop = new Dictionary<Guid, Assertion>();
        foreach (var binding in manifest.Hops)
            if (binding is null || binding.HopRowId == Guid.Empty || !byHop.TryAdd(binding.HopRowId, binding.Assertion))
                return Unknown("ambiguous-path-hop-bindings");

        var ordered = candidate.Hops.OrderBy(hop => hop.HopOrdinal).ToArray();
        for (int i = 0; i < ordered.Length; i++)
        {
            var hop = ordered[i];
            if (hop.PathId != path.PathId || hop.TenantId != scope.TenantId || hop.HopOrdinal != i + 1 ||
                !SupportedConfidence(hop.HopConfidenceBand) || !byHop.Remove(hop.HopRowId, out var binding) ||
                !string.Equals(binding?.EvidenceId, hop.EvidenceReference, StringComparison.Ordinal) ||
                (hop.CloudResourceId is Guid resource && binding?.Requirement?.ResourceId != resource) || !Add(binding))
                return Unknown("unbound-path-hop-evidence");
        }

        foreach (var assertion in manifest.AdditionalRequirements)
            if (!Add(assertion))
                return Unknown("unbound-path-dependency-evidence");

        TemporalPathAssertionBinding[] pathBindings = expected
            .Select(pair => new TemporalPathAssertionBinding(pair.Key.ToCore(), pair.Value))
            .ToArray();

        TemporalObservation[] coreObservations = observations.Select(o => o.ToCore()).ToArray();
        TemporalAttackPathCompatibilityAssessment compatibility = TemporalAttackPathCompatibilityClassifier.Assess(
            scope,
            semantics,
            pathBindings,
            coreObservations);

        return Map(compatibility);

        bool Add(Assertion? assertion)
        {
            if (assertion?.Requirement is not { } requirement || string.IsNullOrWhiteSpace(assertion.EvidenceId))
                return false;

            return expected.TryAdd(requirement, assertion.EvidenceId) ||
                string.Equals(expected[requirement], assertion.EvidenceId, StringComparison.Ordinal);
        }
    }

    private static bool SupportedConfidence(PathConfidenceBand band) =>
        Enum.IsDefined(band) && band != PathConfidenceBand.InsufficientEvidence;

    private static Assessment Unknown(string reason) => new(Outcome.Unknown, null, null, [], reason);

    private static Assessment Map(TemporalAttackPathCompatibilityAssessment compatibility)
    {
        Requirement[] unresolved = compatibility.Unresolved
            .Select(r => new Requirement(r.ResourceId, r.AssertionKey))
            .ToArray();

        return compatibility.Outcome switch
        {
            TemporalAttackPathCompatibilityOutcome.Compatible => new(
                Outcome.Coherent,
                compatibility.CommonEffectiveFromUtc,
                compatibility.CommonEffectiveUntilUtc,
                unresolved,
                compatibility.Reason),
            TemporalAttackPathCompatibilityOutcome.Incompatible => new(
                Outcome.Incompatible,
                null,
                null,
                unresolved,
                compatibility.Reason),
            _ => new(
                Outcome.Unknown,
                null,
                null,
                unresolved,
                compatibility.Reason),
        };
    }
}