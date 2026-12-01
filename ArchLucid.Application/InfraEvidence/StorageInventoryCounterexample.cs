using ArchLucid.Contracts.ArchitectureIntelligence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Maps existing scoped inventory observations to advisory falsification outcomes.</summary>
internal static class StorageInventoryCounterexample
{
    private const string MinimumTlsCoverage =
        "The explicit Azure Storage minimum TLS setting on the cited resource and snapshot. Live protocol enforcement was not tested.";

    private const string SharedKeyCoverage =
        "The explicit Azure Storage setting only. Live authentication was not tested.";

    internal static InventoryFalsificationProbe EvaluateMinimumTls(Guid? expectedResourceId, StorageMinimumTlsVerification? observation)
    {
        if (expectedResourceId is not Guid resourceId || resourceId == Guid.Empty)
            return new(InventoryFalsificationOutcome.HumanReviewRequired, MinimumTlsCoverage, null);

        if (observation is null || observation.CloudResourceId != resourceId || !observation.HasBoundEvidence())
            return new(InventoryFalsificationOutcome.Untestable, MinimumTlsCoverage, null);

        return new(observation.Outcome == StorageMinimumTlsOutcome.Contradicted
            ? InventoryFalsificationOutcome.Refuted : InventoryFalsificationOutcome.SurvivedWithinTestedScope,
            MinimumTlsCoverage, null) { StorageMinimumTls = observation };
    }

    internal static InventoryFalsificationProbe EvaluateSharedKey(Guid? expectedResourceId, StorageSharedKeyVerification? observation)
    {
        if (expectedResourceId is not Guid resourceId || resourceId == Guid.Empty)
            return new(InventoryFalsificationOutcome.HumanReviewRequired, SharedKeyCoverage, null);

        if (observation is null || observation.CloudResourceId != resourceId || !observation.HasBoundEvidence())
            return new(InventoryFalsificationOutcome.Untestable, SharedKeyCoverage, null);

        return new(observation.Outcome == StorageSharedKeyVerificationOutcome.Contradicted
            ? InventoryFalsificationOutcome.Refuted : InventoryFalsificationOutcome.SurvivedWithinTestedScope,
            SharedKeyCoverage, null) { StorageSharedKeyAccess = observation };
    }
}
