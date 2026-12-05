using ArchLucid.Core.Scoping;

namespace ArchLucid.Core.InfraEvidence;

/// <summary>Explicitly accepts an exact, existing SecureNow observation and records its authenticated designation.</summary>
public interface IPostureBaselineAdoption
{
    /// <returns>The original or newly created designation, or null when eligible scoped evidence is unavailable.</returns>
    Task<Guid?> AdoptAsync(ProjectScopeKey scope, Guid captureId, string projectionSha256, string actor, string? notes,
        CancellationToken ct);
}
