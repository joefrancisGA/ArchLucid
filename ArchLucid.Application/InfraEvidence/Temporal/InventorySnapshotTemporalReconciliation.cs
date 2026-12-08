using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.Temporal;
using ArchLucid.Core.Scoping;

using static ArchLucid.Application.InfraEvidence.Temporal.TemporalEvidence;
using static ArchLucid.Application.InfraEvidence.Temporal.TemporalRecollectionRunner;
using static ArchLucid.Core.InfraEvidence.Temporal.MaintenanceWindowInstantClassification;

namespace ArchLucid.Application.InfraEvidence.Temporal;

/// <summary>Stabilization-aware, read-only reconciliation for materialized inventory snapshots.</summary>
internal static class InventorySnapshotTemporalReconciliation
{
    public const string SourceInventoryMaterialize = "inventory-materialize";

    public sealed record Result(
        ScopedSnapshotCoherenceAssessment Coherence,
        TemporalSnapshotReconciliationReceipt Receipt,
        TemporalRecollectionRunner.Result? RecollectionRun);

    public static async Task<Result> ReconcileAsync(
        AzureInventorySnapshotRecord header,
        IReadOnlyList<AzureInventoryResourceRecord> resources,
        ITemporalObservationRefreshReader refreshReader,
        TimeProvider clock,
        Placement maintenanceCapturePlacement = Placement.OutsideAllWindows,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(refreshReader);
        ArgumentNullException.ThrowIfNull(clock);

        ScopedSnapshotCoherenceAssessment coherence =
            AzureInventorySnapshotTemporalProducer.ClassifyMaterializedSnapshot(header, resources);
        ProjectSnapshotScopeKey scope = AzureInventorySnapshotTemporalProducer.ResolveScope(header);
        DateTimeOffset recordedUtc = clock.GetUtcNow();

        if (!ScopedSnapshotTemporalReconciliationPolicy.ShouldAttemptRecollection(coherence.Band))
        {
            return new(
                coherence,
                new TemporalSnapshotReconciliationReceipt(
                    scope,
                    SourceInventoryMaterialize,
                    coherence.Band.ToString(),
                    coherence.Reason,
                    ScopedSnapshotTemporalReconciliationPolicy.DispositionSupportedWithoutRecollection,
                    0,
                    null,
                    recordedUtc),
                null);
        }

        if (MaintenanceAwareTemporalRecollectionGate.ShouldDeferRecollection(maintenanceCapturePlacement))
        {
            return new(
                coherence,
                new TemporalSnapshotReconciliationReceipt(
                    scope,
                    SourceInventoryMaterialize,
                    coherence.Band.ToString(),
                    coherence.Reason,
                    MaintenanceAwareTemporalRecollectionGate.DeferralDisposition,
                    0,
                    null,
                    recordedUtc),
                null);
        }

        if (!AzureInventorySnapshotTemporalProducer.TryResolveCollectionWindow(header, out ScopedSnapshotCoherenceClassifier.ScopeCollectionWindow window))
        {
            return new(
                coherence,
                new TemporalSnapshotReconciliationReceipt(
                    scope,
                    SourceInventoryMaterialize,
                    coherence.Band.ToString(),
                    coherence.Reason,
                    ScopedSnapshotCoherenceReasons.InvalidCollectionWindow,
                    0,
                    null,
                    recordedUtc),
                null);
        }

        TemporalObservation[] contributors = AzureInventorySnapshotTemporalProducer
            .BuildResourceContributors(scope, window, header, resources)
            .ToArray();

        if (contributors.Length == 0)
        {
            return new(
                coherence,
                new TemporalSnapshotReconciliationReceipt(
                    scope,
                    SourceInventoryMaterialize,
                    coherence.Band.ToString(),
                    coherence.Reason,
                    ScopedSnapshotTemporalReconciliationPolicy.DispositionRecollectionNotApplicable,
                    0,
                    null,
                    recordedUtc),
                null);
        }

        Requirement[] required = contributors
            .Select(c => new Requirement(c.Subject.ResourceId, c.Subject.AssertionKey))
            .ToArray();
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
            coherence,
            new TemporalSnapshotReconciliationReceipt(
                scope,
                SourceInventoryMaterialize,
                coherence.Band.ToString(),
                coherence.Reason,
                disposition,
                recollection?.Attempts ?? 0,
                finalOutcome,
                recordedUtc),
            recollection);
    }
}