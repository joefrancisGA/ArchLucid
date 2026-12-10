using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.InfraEvidence;

public interface IOperationalSecurityFindingIngestService
{
    Task<OperationalSecurityFindingBatchIngestResult> IngestBatchAsync(
        ScopeContext scope,
        IReadOnlyList<OperationalSecurityFindingIngestItem> items,
        string actorId,
        CancellationToken cancellationToken = default);

    Task<OperationalSecurityFindingDetailResult> TryGetDetailAsync(
        ScopeContext scope,
        Guid findingId,
        CancellationToken cancellationToken = default);
}