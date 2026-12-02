using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.ArchitectureIntelligence;

public interface IArchitectureIntelligenceProductRunSourceContextLoader
{
    /// <summary>
    /// Loads intake description/documents for a product authority run into a
    /// <see cref="Contracts.ArchitectureIntelligence.ClosedLoopReasoningRequest"/>-shaped payload.
    /// </summary>
    Task<ArchitectureIntelligenceProductRunSourceContextLoadResult> LoadAsync(
        string runId,
        CancellationToken cancellationToken = default);

    Task<ArchitectureIntelligenceProductRunSourceContextLoadResult> LoadForAuthorityRunAsync(
        ScopeContext scope, RunRecord run, CancellationToken cancellationToken);
}
