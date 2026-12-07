using System.Data;

using ArchLucid.Core.Scim;
using ArchLucid.Core.Scim.Filtering;
using ArchLucid.Core.Scim.Models;
using ArchLucid.Persistence.Caching;

namespace ArchLucid.Persistence.Scim;

/// <summary>
///     Decorates <see cref="IScimUserRepository" /> for claims-transform lookups
///     (<see cref="IScimUserRepository.GetByExternalIdAsync" />).
/// </summary>
public sealed class CachingScimUserRepository(IScimUserRepository inner, IHotPathReadCache hotPathReadCache)
    : IScimUserRepository
{
    private readonly IHotPathReadCache _hotPathReadCache =
        hotPathReadCache ?? throw new ArgumentNullException(nameof(hotPathReadCache));

    private readonly IScimUserRepository _inner = inner ?? throw new ArgumentNullException(nameof(inner));

    /// <inheritdoc />
    public Task<(IReadOnlyList<ScimUserRecord> items, int totalCount)> ListAsync(
        Guid tenantId,
        ScimFilterNode? filter,
        int startIndex1Based,
        int count,
        CancellationToken cancellationToken)
    {
        return _inner.ListAsync(tenantId, filter, startIndex1Based, count, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ScimUserRecord?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken cancellationToken)
    {
        return _hotPathReadCache.GetOrCreateAsync(
            HotPathCacheKeys.ScimUserById(tenantId, id),
            innerCt => _inner.GetByIdAsync(tenantId, id, innerCt),
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<ScimUserRecord?> GetByExternalIdAsync(
        Guid tenantId,
        string externalId,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(externalId);

        return _hotPathReadCache.GetOrCreateAsync(
            HotPathCacheKeys.ScimUserByExternalId(tenantId, externalId),
            innerCt => _inner.GetByExternalIdAsync(tenantId, externalId, innerCt),
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<ScimUserRecord?> GetByUserNameAsync(
        Guid tenantId,
        string userName,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);

        // Uniqueness checks must see the latest row. A cached miss would allow a second live userName.
        return _inner.GetByUserNameAsync(tenantId, userName, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ScimUserRecord?> GetByExternalIdForAuthorizationAsync(
        Guid tenantId, string externalId, CancellationToken cancellationToken) =>
        _inner.GetByExternalIdForAuthorizationAsync(tenantId, externalId, cancellationToken);

    // After a successful write, eviction must finish even if the caller has disconnected.
    /// <inheritdoc />
    public async Task<ScimUserRecord> InsertAsync(
        Guid tenantId,
        string externalId,
        string userName,
        string? displayName,
        bool active,
        string? resolvedRole,
        ScimResolvedRoleOrigin resolvedRoleOrigin,
        CancellationToken cancellationToken)
    {
        ScimUserRecord created = await _inner.InsertAsync(
            tenantId,
            externalId,
            userName,
            displayName,
            active,
            resolvedRole,
            resolvedRoleOrigin,
            cancellationToken);

        await HotPathCacheEviction.RemoveScimUserAsync(
            _hotPathReadCache,
            tenantId,
            created.Id,
            created.ExternalId,
            CancellationToken.None);

        return created;
    }

    /// <inheritdoc />
    public async Task ReplaceAsync(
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
        IDbTransaction? transaction = null)
    {
        ScimUserRecord? prior = await _inner.GetByIdAsync(tenantId, id, cancellationToken);

        await _inner.ReplaceAsync(
            tenantId,
            id,
            externalId,
            userName,
            displayName,
            active,
            resolvedRole,
            resolvedRoleOrigin,
            cancellationToken,
            connection,
            transaction);

        await HotPathCacheEviction.RemoveScimUserAsync(
            _hotPathReadCache,
            tenantId,
            id,
            prior?.ExternalId,
            CancellationToken.None);

        await HotPathCacheEviction.RemoveScimUserAsync(
            _hotPathReadCache,
            tenantId,
            id,
            externalId,
            CancellationToken.None);
    }

    /// <inheritdoc />
    public async Task PatchAsync(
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
        IDbTransaction? transaction = null)
    {
        ScimUserRecord? prior = await _inner.GetByIdAsync(tenantId, id, cancellationToken);

        await _inner.PatchAsync(
            tenantId,
            id,
            externalId,
            userName,
            displayName,
            active,
            resolvedRole,
            resolvedRoleOrigin,
            cancellationToken,
            connection,
            transaction);

        await HotPathCacheEviction.RemoveScimUserAsync(
            _hotPathReadCache,
            tenantId,
            id,
            prior?.ExternalId,
            CancellationToken.None);

        if (!string.IsNullOrWhiteSpace(externalId))
        {
            await HotPathCacheEviction.RemoveScimUserAsync(
                _hotPathReadCache,
                tenantId,
                id,
                externalId,
                CancellationToken.None);
        }
    }

    /// <inheritdoc />
    public async Task DeactivateAsync(Guid tenantId, Guid id, CancellationToken cancellationToken)
    {
        ScimUserRecord? prior = await _inner.GetByIdAsync(tenantId, id, cancellationToken);

        await _inner.DeactivateAsync(tenantId, id, cancellationToken);

        await HotPathCacheEviction.RemoveScimUserAsync(
            _hotPathReadCache,
            tenantId,
            id,
            prior?.ExternalId,
            CancellationToken.None);
    }

    /// <inheritdoc />
    public async Task<ScimUserRecord> ReactivateAsync(
        Guid tenantId,
        Guid id,
        string externalId,
        string userName,
        string? displayName,
        bool active,
        string? resolvedRole,
        ScimResolvedRoleOrigin resolvedRoleOrigin,
        CancellationToken cancellationToken)
    {
        ScimUserRecord? prior = await _inner.GetByIdAsync(tenantId, id, cancellationToken);

        ScimUserRecord reactivated = await _inner.ReactivateAsync(
            tenantId,
            id,
            externalId,
            userName,
            displayName,
            active,
            resolvedRole,
            resolvedRoleOrigin,
            cancellationToken);

        await HotPathCacheEviction.RemoveScimUserAsync(
            _hotPathReadCache,
            tenantId,
            id,
            prior?.ExternalId,
            CancellationToken.None);

        await HotPathCacheEviction.RemoveScimUserAsync(
            _hotPathReadCache,
            tenantId,
            id,
            externalId,
            CancellationToken.None);

        return reactivated;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<(string DisplayName, string ExternalId)>> ListGroupKeysForUserAsync(
        Guid tenantId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return _inner.ListGroupKeysForUserAsync(tenantId, userId, cancellationToken);
    }
}
