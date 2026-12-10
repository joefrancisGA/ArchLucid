using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.RemediationPrioritization;

public interface IRemediationPrioritizationService
{
    Task<IReadOnlyList<RemediationPrioritizedFinding>> RankOpenFindingsAsync(
        ScopeContext scope,
        string actorKey,
        CancellationToken cancellationToken = default);

    Task<RemediationPrioritizationExplanation?> GetExplanationAsync(
        ScopeContext scope,
        Guid findingId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<RemediationRiskFactor, decimal>> GetWeightsAsync(
        ScopeContext scope,
        CancellationToken cancellationToken = default);

    Task UpdateWeightsAsync(
        ScopeContext scope,
        IReadOnlyDictionary<RemediationRiskFactor, decimal> weights,
        string actorKey,
        CancellationToken cancellationToken = default);
}