using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.Temporal;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using static ArchLucid.Application.InfraEvidence.Temporal.TemporalEvidence;
using static ArchLucid.Core.InfraEvidence.Temporal.MaintenanceWindowInstantClassification;

namespace ArchLucid.Application.InfraEvidence.Temporal;

/// <summary>Bounded reconciliation for retained security-evidence paths after persist-time classification.</summary>
internal static class RetainedPathTemporalReconciliation
{
    public const string SourceIntendedReachability = "intended-reachability";

    public sealed record Result(
        TemporalAttackPathCompatibilityAssessment Compatibility,
        TemporalSnapshotReconciliationReceipt Receipt,
        TemporalRecollectionRunner.Result? RecollectionRun);

    public static async Task<Result> ReconcileAsync(
        ProjectSnapshotScopeKey scope,
        SecurityEvidencePathRecord path,
        IReadOnlyList<SecurityEvidencePathHopRecord> hops,
        AzureInventorySnapshotRecord snapshotHeader,
        ITemporalObservationRefreshReader refreshReader,
        TimeProvider clock,
        Placement maintenanceCapturePlacement = Placement.OutsideAllWindows,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(hops);
        ArgumentNullException.ThrowIfNull(snapshotHeader);
        ArgumentNullException.ThrowIfNull(refreshReader);
        ArgumentNullException.ThrowIfNull(clock);

        TemporalAttackPathCompatibilityAssessment compatibility =
            RetainedSecurityEvidencePathTemporalProducer.ClassifyRetainedPath(scope, path, hops, snapshotHeader);
        DateTimeOffset recordedUtc = clock.GetUtcNow();

        if (!ScopedSnapshotTemporalReconciliationPolicy.ShouldAttemptPathRecollection(compatibility.Outcome))
        {
            return new(
                compatibility,
                new TemporalSnapshotReconciliationReceipt(
                    scope,
                    SourceIntendedReachability,
                    compatibility.Outcome.ToString(),
                    compatibility.Reason,
                    ScopedSnapshotTemporalReconciliationPolicy.DispositionSupportedWithoutRecollection,
                    0,
                    null,
                    recordedUtc),
                null);
        }

        if (MaintenanceAwareTemporalRecollectionGate.ShouldDeferRecollection(maintenanceCapturePlacement))
        {
            return new(
                compatibility,
                new TemporalSnapshotReconciliationReceipt(
                    scope,
                    SourceIntendedReachability,
                    compatibility.Outcome.ToString(),
                    compatibility.Reason,
                    MaintenanceAwareTemporalRecollectionGate.DeferralDisposition,
                    0,
                    null,
                    recordedUtc),
                null);
        }

        if (!AzureInventorySnapshotTemporalProducer.TryResolveCollectionWindow(
                snapshotHeader,
                out ScopedSnapshotCoherenceClassifier.ScopeCollectionWindow window))
        {
            return new(
                compatibility,
                new TemporalSnapshotReconciliationReceipt(
                    scope,
                    SourceIntendedReachability,
                    compatibility.Outcome.ToString(),
                    compatibility.Reason,
                    ScopedSnapshotCoherenceReasons.InvalidCollectionWindow,
                    0,
                    null,
                    recordedUtc),
                null);
        }

        IReadOnlyList<TemporalPathAssertionBinding> bindings =
            RetainedSecurityEvidencePathTemporalProducer.BuildHopAssertionBindings(hops);

        if (bindings.Count == 0)
        {
            return new(
                compatibility,
                new TemporalSnapshotReconciliationReceipt(
                    scope,
                    SourceIntendedReachability,
                    compatibility.Outcome.ToString(),
                    compatibility.Reason,
                    ScopedSnapshotTemporalReconciliationPolicy.DispositionRecollectionNotApplicable,
                    0,
                    null,
                    recordedUtc),
                null);
        }

        TemporalObservation[] contributors = RetainedSecurityEvidencePathTemporalProducer
            .BuildSnapshotBoundHopContributors(scope, window, snapshotHeader, hops)
            .ToArray();

        Dictionary<Guid, int> hopOrdinalByResource = hops
            .Where(h => h.CloudResourceId is Guid resourceId)
            .GroupBy(h => h.CloudResourceId!.Value)
            .ToDictionary(g => g.Key, g => g.Max(h => h.HopOrdinal));

        TemporalRequirement[] coreRequired = bindings.Select(b => b.Requirement).ToArray();
        Requirement[] required = BoundedTemporalRecollectionOrchestrator.OrderRequiredForImpact(
            coreRequired,
            hopOrdinalByResource);
        Observation[] retained = TemporalObservationMapping.FromCore(contributors);
        DateTimeOffset deadline = recordedUtc + TemporalRecollectionBudgetLimits.DefaultDeadline;

        TemporalRecollectionRunner.Result? recollection = await BoundedTemporalRecollectionOrchestrator.TryRecollectAsync(
            new BoundedTemporalRecollectionOrchestrator.Request(
                scope,
                required,
                retained,
                TemporalRecollectionBudgetLimits.DefaultAttemptLimit,
                deadline),
            refreshReader,
            clock,
            cancellationToken);

        string disposition = recollection?.Disposition ?? "recollection-not-started";
        string? finalOutcome = recollection?.Assessment.Status.ToString();

        return new(
            compatibility,
            new TemporalSnapshotReconciliationReceipt(
                scope,
                SourceIntendedReachability,
                compatibility.Outcome.ToString(),
                compatibility.Reason,
                disposition,
                recollection?.Attempts ?? 0,
                finalOutcome,
                recordedUtc),
            recollection);
    }
}