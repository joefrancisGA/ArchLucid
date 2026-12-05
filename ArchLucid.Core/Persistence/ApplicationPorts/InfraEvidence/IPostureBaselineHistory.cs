using ArchLucid.Core.Scoping;

namespace ArchLucid.Core.InfraEvidence;

public interface IPostureBaselineHistory
{
    /// <summary>Returns the latest unambiguous acceptance in this scope and subscription, as of the requested time.</summary>
    Task<PostureLedger.Accepted?> ReadLatestAcceptanceAsync(ProjectScopeKey scope, Guid subscriptionId, DateTime asOfUtc,
        CancellationToken ct);
}
