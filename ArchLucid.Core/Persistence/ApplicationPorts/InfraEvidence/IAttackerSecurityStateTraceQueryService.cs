using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Core.Persistence.ApplicationPorts.InfraEvidence;

public interface IAttackerSecurityStateTraceQueryService
{
    Task<AttackerSecurityStateTraceResponse?> TryGetTraceAsync(
        ScopeContext scope,
        Guid pathId,
        CancellationToken cancellationToken = default);
}