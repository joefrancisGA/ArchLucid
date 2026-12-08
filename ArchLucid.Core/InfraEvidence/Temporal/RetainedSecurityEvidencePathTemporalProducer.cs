using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Core.InfraEvidence.Temporal;

/// <summary>
/// Maps persisted retained path hops into temporal path assertion bindings and honest snapshot-bound observations.
/// </summary>
public static class RetainedSecurityEvidencePathTemporalProducer
{
    public static PathTemporalSemantics ResolveSemantics(PathKind pathKind) =>
        pathKind == PathKind.IntendedReachability
            ? PathTemporalSemantics.SimultaneousState
            : PathTemporalSemantics.SequentialWithPrerequisites;

    public static IReadOnlyList<TemporalPathAssertionBinding> BuildHopAssertionBindings(
        IReadOnlyList<SecurityEvidencePathHopRecord> hops)
    {
        ArgumentNullException.ThrowIfNull(hops);

        if (hops.Count is 0 or > TemporalEvidenceLimits.MaximumRequirements)
            return [];

        List<TemporalPathAssertionBinding> bindings = new(hops.Count);

        foreach (SecurityEvidencePathHopRecord hop in hops.OrderBy(h => h.HopOrdinal))
        {
            if (hop is null || string.IsNullOrWhiteSpace(hop.EvidenceReference))
                return [];

            Guid resourceId = hop.CloudResourceId ?? hop.HopRowId;
            TemporalRequirement subject = new(resourceId, RetainedSecurityEvidencePathTemporalAssertionKeys.HopEvidence);
            bindings.Add(new TemporalPathAssertionBinding(subject, hop.EvidenceReference.Trim()));
        }

        return bindings;
    }

    public static IReadOnlyList<TemporalObservation> BuildSnapshotBoundHopContributors(
        ProjectSnapshotScopeKey scope,
        ScopedSnapshotCoherenceClassifier.ScopeCollectionWindow window,
        AzureInventorySnapshotRecord header,
        IReadOnlyList<SecurityEvidencePathHopRecord> hops)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(hops);

        if (hops.Count > TemporalEvidenceLimits.MaximumRequirements)
            return [];

        List<TemporalObservation> contributors = new(hops.Count);

        foreach (SecurityEvidencePathHopRecord hop in hops.OrderBy(h => h.HopOrdinal))
        {
            if (hop is null || string.IsNullOrWhiteSpace(hop.EvidenceReference))
                continue;

            Guid resourceId = hop.CloudResourceId ?? hop.HopRowId;
            TemporalRequirement subject = new(resourceId, RetainedSecurityEvidencePathTemporalAssertionKeys.HopEvidence);

            contributors.Add(new TemporalObservation(
                scope,
                subject,
                hop.EvidenceReference.Trim(),
                window.CollectionStartedUtc,
                window.CollectionEndedUtc,
                window.CollectionStartedUtc,
                window.CollectionEndedUtc,
                EffectiveFromUtc: null,
                EffectiveUntilUtc: null,
                ClockUncertainty: TimeSpan.Zero,
                ResourceVersion: header.CaptureVersion,
                ContinuityVerified: false,
                EventCompletenessClaimed: false));
        }

        return contributors;
    }

    public static TemporalAttackPathCompatibilityAssessment ClassifyRetainedPath(
        ProjectSnapshotScopeKey scope,
        SecurityEvidencePathRecord path,
        IReadOnlyList<SecurityEvidencePathHopRecord> hops,
        AzureInventorySnapshotRecord snapshotHeader)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(hops);
        ArgumentNullException.ThrowIfNull(snapshotHeader);

        PathTemporalSemantics semantics = ResolveSemantics(path.PathKind);
        IReadOnlyList<TemporalPathAssertionBinding> bindings = BuildHopAssertionBindings(hops);

        if (bindings.Count == 0)
        {
            return new TemporalAttackPathCompatibilityAssessment(
                TemporalAttackPathCompatibilityOutcome.Unknown,
                null,
                null,
                [],
                "invalid-path-assertions");
        }

        if (!AzureInventorySnapshotTemporalProducer.TryResolveCollectionWindow(snapshotHeader, out ScopedSnapshotCoherenceClassifier.ScopeCollectionWindow window))
        {
            return new TemporalAttackPathCompatibilityAssessment(
                TemporalAttackPathCompatibilityOutcome.Unknown,
                null,
                null,
                [],
                ScopedSnapshotCoherenceReasons.InvalidCollectionWindow);
        }

        IReadOnlyList<TemporalObservation> observations =
            BuildSnapshotBoundHopContributors(scope, window, snapshotHeader, hops);

        return TemporalAttackPathCompatibilityClassifier.Assess(scope, semantics, bindings, observations);
    }
}