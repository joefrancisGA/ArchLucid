using ArchLucid.Application.Analysis;

namespace ArchLucid.Application.Runs;

/// <summary>Maps scoped run-pair load outcomes to buyer-safe blocked-reason copy.</summary>
public static class RunDetailPriorCompareBlockedReasonMapper
{
    public static string? Map(ScopedRunPairLoadResult loadResult) =>
        loadResult.Outcome switch
        {
            ScopedRunPairLoadOutcome.Success => null,
            ScopedRunPairLoadOutcome.LeftRunNotFound => null,
            ScopedRunPairLoadOutcome.RightRunNotFound => null,
            ScopedRunPairLoadOutcome.LeftManifestNotFound => null,
            ScopedRunPairLoadOutcome.RightManifestNotFound => null,
            ScopedRunPairLoadOutcome.PinFingerprintMismatch =>
                "Compare blocked: create-time pin fingerprints differ between the selected runs.",
            ScopedRunPairLoadOutcome.CommittedArtifactInventoryMismatch =>
                "Compare blocked: committed artifact inventory fingerprints differ between the selected runs.",
            ScopedRunPairLoadOutcome.SealedManifestHashMismatch =>
                "Compare blocked: sealed manifest hash verification failed for one or both selected runs.",
            ScopedRunPairLoadOutcome.LeftLifecycleIncomplete =>
                $"Run '{loadResult.RunId}' authority lifecycle must be Complete before compare.",
            ScopedRunPairLoadOutcome.RightLifecycleIncomplete =>
                $"Run '{loadResult.RunId}' authority lifecycle must be Complete before compare.",
            _ => throw new InvalidOperationException($"Unexpected run-pair load outcome: {loadResult.Outcome}."),
        };
}