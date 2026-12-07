using System.Data;

using ArchLucid.Core.Scim.Filtering;
using ArchLucid.Core.Scim.Models;

namespace ArchLucid.Core.Scim;

public interface IScimUserRepository
{
    Task<(IReadOnlyList<ScimUserRecord> items, int totalCount)> ListAsync(
        Guid tenantId,
        ScimFilterNode? filter,
        int startIndex1Based,
        int count,
        CancellationToken cancellationToken);

    Task<ScimUserRecord?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken cancellationToken);

    Task<ScimUserRecord?> GetByExternalIdAsync(Guid tenantId, string externalId, CancellationToken cancellationToken);

    /// <summary>Reads the current directory record without a cache when evaluating revocable worker access.</summary>
    Task<ScimUserRecord?> GetByExternalIdForAuthorizationAsync(
        Guid tenantId, string externalId, CancellationToken cancellationToken) =>
        GetByExternalIdAsync(tenantId, externalId, cancellationToken);

    Task<ScimUserRecord?> GetByUserNameAsync(Guid tenantId, string userName, CancellationToken cancellationToken);

    Task<ScimUserRecord> InsertAsync(
        Guid tenantId,
        string externalId,
        string userName,
        string? displayName,
        bool active,
        string? resolvedRole,
        ScimResolvedRoleOrigin resolvedRoleOrigin,
        CancellationToken cancellationToken);

    /// <summary>
    ///     Replaces the directory row. Pass both <paramref name="connection" /> and
    ///     <paramref name="transaction" /> to enlist, or omit both to use an owned connection.
    /// </summary>
    Task ReplaceAsync(
        Guid tenantId,
        Guid id,
        string externalId,
        string userName,
        string? displayName,
        bool active,
        string? resolvedRole,
        ScimResolvedRoleOrigin resolvedRoleOrigin,
        CancellationToken cancellationToken,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null);

    /// <summary>
    ///     Patches the directory row. Pass both <paramref name="connection" /> and
    ///     <paramref name="transaction" /> to enlist, or omit both to use an owned connection.
    /// </summary>
    Task PatchAsync(
        Guid tenantId,
        Guid id,
        string? externalId,
        string? userName,
        string? displayName,
        bool? active,
        string? resolvedRole,
        ScimResolvedRoleOrigin resolvedRoleOrigin,
        CancellationToken cancellationToken,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null);

    Task DeactivateAsync(Guid tenantId, Guid id, CancellationToken cancellationToken);

    Task<ScimUserRecord> ReactivateAsync(
        Guid tenantId,
        Guid id,
        string externalId,
        string userName,
        string? displayName,
        bool active,
        string? resolvedRole,
        ScimResolvedRoleOrigin resolvedRoleOrigin,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<(string DisplayName, string ExternalId)>> ListGroupKeysForUserAsync(
        Guid tenantId,
        Guid userId,
        CancellationToken cancellationToken);
}
