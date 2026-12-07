using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Runs.Async;

/// <summary>
///     Moves a Failed run to Retrying as soon as execute is admitted so polls do not keep
///     projecting the previous Failed operation while the async worker is still queued.
/// </summary>
public interface IFailedRunRetryAdmission
{
    /// <summary>Routes a failed queued Authority run back to its original retained work instead of the agent executor.</summary>
    Task<bool> TryRequeueAuthorityAsync(ScopeContext scope, Guid runId, string actor, CancellationToken cancellationToken);

    Task TryMarkRetryingAsync(
        ScopeContext scope,
        Guid runId,
        CancellationToken cancellationToken = default);
}
