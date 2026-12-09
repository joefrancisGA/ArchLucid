using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

public interface ISystemicRootCauseCandidateQueryService
{
    Task<SystemicRootCauseCandidateResponse?> TryGetByRunIdAsync(
        string runId,
        CancellationToken cancellationToken = default);
}