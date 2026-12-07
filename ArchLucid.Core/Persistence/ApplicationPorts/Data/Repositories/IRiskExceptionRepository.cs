using System.Data;

using ArchLucid.Contracts.Governance;

namespace ArchLucid.Persistence.Data.Repositories;

public interface IRiskExceptionRepository
{
    Task CreateAsync(
        RiskExceptionRecord record,
        CancellationToken cancellationToken = default,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null);

    Task<RiskExceptionRecord?> GetByIdAsync(Guid tenantId, Guid riskExceptionId, CancellationToken cancellationToken = default);

    Task<RiskExceptionRecord?> GetActiveForScopeFindingAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        string findingId,
        DateTimeOffset asOfUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RiskExceptionRecord>> ListActiveForTenantAsync(
        Guid tenantId,
        Guid? projectId,
        CancellationToken cancellationToken = default);

    Task RevokeAsync(
        Guid tenantId,
        Guid riskExceptionId,
        string revokedByUserId,
        DateTimeOffset revokedAtUtc,
        CancellationToken cancellationToken = default,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null);

    Task<IReadOnlyList<RiskExceptionRecord>> MarkExpiredAsync(
        Guid tenantId,
        DateTimeOffset asOfUtc,
        CancellationToken cancellationToken = default,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null);

    Task RenewAsync(
        Guid tenantId,
        Guid riskExceptionId,
        DateTimeOffset expiresAtUtc,
        string renewedByUserId,
        string? rationale,
        string? evidenceRef,
        CancellationToken cancellationToken = default,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null);

    Task<IReadOnlyList<RiskExceptionRecord>> ListRetiredSinceUtcAsync(
        Guid tenantId,
        Guid? projectId,
        DateTimeOffset sinceUtc,
        CancellationToken cancellationToken = default);
}
