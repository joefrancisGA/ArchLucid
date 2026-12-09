using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

public interface ISystemicRootCauseDurableRemediationQueryService
{
    Task<SystemicRootCauseDurableRemediationResponse?> TryGetByRunIdAsync(
        string runId,
        CancellationToken cancellationToken = default);
}