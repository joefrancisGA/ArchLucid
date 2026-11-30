using ArchLucid.Contracts.Governance;

namespace ArchLucid.Application.Governance;

public interface IFinalizeReadinessService
{
    /// <summary>Returns a status-only blocked view for an exact, still-unsealed pre-seal review pause.</summary>
    Task<FinalizeReadinessResult?> TryBuildPendingPreSealAsync(Guid runId, CancellationToken cancellationToken);

    Task<FinalizeReadinessResult> BuildAsync(
        string runId,
        IReadOnlyList<string>? requestAcknowledgedAssumptionIds = null,
        CancellationToken cancellationToken = default);
}
