using System.Data;

using ArchLucid.Contracts.Advisory.Workflow;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Core.Persistence.Ports;

/// <summary>Persists <see cref="RecommendationRecord" /> rows scoped by tenant, workspace, project, and run.</summary>
public interface IRecommendationRepository
{
    Task UpsertAsync(RecommendationRecord recommendation, CancellationToken ct);

    /// <summary>Enlists the write in the caller's transaction without opening a second connection.</summary>
    Task UpsertInTransactionAsync(RecommendationRecord recommendation, IDbConnection connection, IDbTransaction transaction, CancellationToken ct) =>
        throw new NotSupportedException("This recommendation store does not support caller-owned transactions.");

    Task<RecommendationRecord?> GetByIdAsync(ScopeContext scope, Guid recommendationId, CancellationToken ct);

    Task<IReadOnlyList<RecommendationRecord>> ListByRunAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        Guid runId,
        CancellationToken ct);

    Task<IReadOnlyList<RecommendationRecord>> ListByScopeAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        string? status,
        int take,
        CancellationToken ct);
}
