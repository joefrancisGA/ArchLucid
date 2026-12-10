using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Read-through for succeeded analysis-recovery checkpoints inside an active fence.</summary>
public sealed class AttackerSecurityStateBoundedReachabilityRecoveryCheckpointReader
{
    private readonly IAnalysisRecoveryRepository _checkpoints;

    public AttackerSecurityStateBoundedReachabilityRecoveryCheckpointReader(IAnalysisRecoveryRepository checkpoints)
    {
        ArgumentNullException.ThrowIfNull(checkpoints);
        _checkpoints = checkpoints;
    }

    public bool TryRead(
        ProjectScopeKey scope,
        Guid snapshotId,
        Guid pathId,
        string executionDigest,
        out AttackerSecurityStateBoundedReachabilityResponse? response)
    {
        ArgumentNullException.ThrowIfNull(executionDigest);

        response = null;

        if (snapshotId == Guid.Empty || pathId == Guid.Empty)
        {
            return false;
        }

        AnalysisRecoveryFenceContext? fence = AnalysisRecoveryFenceContext.Current;

        if (fence is null || !fence.Key.Scope.Equals(scope))
        {
            return false;
        }

        AnalysisRecoveryStageKey stageKey = new(
            scope,
            AttackerSecurityStateBoundedReachabilityRecoveryStages.Pipeline,
            snapshotId,
            AttackerSecurityStateBoundedReachabilityRecoveryStages.BoundedReachability(pathId));

        AnalysisRecoveryClaim? claim = _checkpoints
            .ReadAsync(stageKey, CancellationToken.None)
            .ConfigureAwait(false)
            .GetAwaiter()
            .GetResult();

        if (claim is not { State: "succeeded", ResultReference: { } reference }
            || !string.Equals(claim.InputVersion, executionDigest, StringComparison.Ordinal))
        {
            return false;
        }

        AttackerSecurityStateBoundedReachabilityResponse? deserialized =
            AttackerSecurityStateBoundedReachabilityCheckpointCodec.TryDeserialize(reference);

        if (deserialized is null)
        {
            return false;
        }

        response = AttackerSecurityStateBoundedReachabilitySearcher.CloneForIncrementalStorage(deserialized);

        return true;
    }
}