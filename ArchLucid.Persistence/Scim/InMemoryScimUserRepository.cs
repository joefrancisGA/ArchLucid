using System.Collections.Concurrent;
using System.Data;

using ArchLucid.Core.Scim;
using ArchLucid.Core.Scim.Filtering;
using ArchLucid.Core.Scim.Models;
using ArchLucid.Persistence.Transactions;

namespace ArchLucid.Persistence.Scim;

public sealed class InMemoryScimUserRepository : IScimUserRepository
{
    private readonly ConcurrentDictionary<Guid, ScimUserRecord> _byId = new();

    /// <inheritdoc />
    public Task<(IReadOnlyList<ScimUserRecord> items, int totalCount)> ListAsync(
        Guid tenantId,
        ScimFilterNode? filter,
        int startIndex1Based,
        int count,
        CancellationToken cancellationToken)
    {
        _ = cancellationToken;

        List<ScimUserRecord> all = _byId.Values.Where(u => u.TenantId == tenantId && u.DirectoryRemovedUtc is null).ToList();
        IEnumerable<ScimUserRecord> filtered = all.Where(u => ScimFilterInMemoryEvaluator.Matches(u, filter)).ToList();
        int total = filtered.Count();
        int offset = Math.Max(0, startIndex1Based - 1);
        List<ScimUserRecord> page = filtered.Skip(offset).Take(Math.Clamp(count, 0, 200)).ToList();

        return Task.FromResult<(IReadOnlyList<ScimUserRecord> items, int totalCount)>((page, total));
    }

    /// <inheritdoc />
    public Task<ScimUserRecord?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken cancellationToken)
    {
        _ = cancellationToken;

        return Task.FromResult(
            _byId.TryGetValue(id, out ScimUserRecord? u) && u.TenantId == tenantId ? u : null);
    }

    /// <inheritdoc />
    public Task<ScimUserRecord?> GetByExternalIdAsync(Guid tenantId, string externalId, CancellationToken cancellationToken)
    {
        _ = cancellationToken;

        ScimUserRecord? found = _byId.Values.FirstOrDefault(u =>
            u.TenantId == tenantId && string.Equals(u.ExternalId, externalId, StringComparison.Ordinal));

        return Task.FromResult(found);
    }

    /// <inheritdoc />
    public Task<ScimUserRecord?> GetByUserNameAsync(Guid tenantId, string userName, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);

        // Live rows only. Directory-removed users stay out of list results, so a later user may reuse that userName.
        ScimUserRecord? found = _byId.Values.FirstOrDefault(u =>
            u.TenantId == tenantId
            && u.DirectoryRemovedUtc is null
            && string.Equals(u.UserName, userName, StringComparison.OrdinalIgnoreCase));

        return Task.FromResult(found);
    }

    /// <inheritdoc />
    public Task<ScimUserRecord> InsertAsync(
        Guid tenantId,
        string externalId,
        string userName,
        string? displayName,
        bool active,
        string? resolvedRole,
        ScimResolvedRoleOrigin resolvedRoleOrigin,
        CancellationToken cancellationToken)
    {
        _ = cancellationToken;

        DateTimeOffset now = TimeProvider.System.GetUtcNow();
        ScimUserRecord u = new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ExternalId = externalId,
            UserName = userName,
            DisplayName = displayName,
            Active = active,
            ResolvedRole = resolvedRole,
            ResolvedRoleOrigin = resolvedRoleOrigin,
            DirectoryRemovedUtc = null,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        _byId[u.Id] = u;

        return Task.FromResult(u);
    }

    /// <inheritdoc />
    public Task ReplaceAsync(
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
        _ = cancellationToken;
        EnlistedConnectionTransactionPair.RequireBothOrNeither(connection, transaction);

        if (!_byId.TryGetValue(id, out ScimUserRecord? existing) || existing.TenantId != tenantId)
        {
            return Task.CompletedTask;
        }

        DateTimeOffset now = TimeProvider.System.GetUtcNow();
        _byId[id] = new ScimUserRecord
        {
            Id = id,
            TenantId = tenantId,
            ExternalId = externalId,
            UserName = userName,
            DisplayName = displayName,
            Active = active,
            ResolvedRole = resolvedRole,
            ResolvedRoleOrigin = resolvedRoleOrigin,
            DirectoryRemovedUtc = existing.DirectoryRemovedUtc,
            CreatedUtc = existing.CreatedUtc,
            UpdatedUtc = now
        };

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task PatchAsync(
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
        _ = cancellationToken;
        EnlistedConnectionTransactionPair.RequireBothOrNeither(connection, transaction);

        if (!_byId.TryGetValue(id, out ScimUserRecord? e) || e.TenantId != tenantId)
        {
            return Task.CompletedTask;
        }

        ScimUserRecord u = new()
        {
            Id = id,
            TenantId = tenantId,
            ExternalId = externalId ?? e.ExternalId,
            UserName = userName ?? e.UserName,
            DisplayName = displayName is null
                ? e.DisplayName
                : string.IsNullOrWhiteSpace(displayName)
                    ? null
                    : displayName,
            Active = active ?? e.Active,
            ResolvedRole = resolvedRole ?? e.ResolvedRole,
            ResolvedRoleOrigin = resolvedRoleOrigin,
            DirectoryRemovedUtc = e.DirectoryRemovedUtc,
            CreatedUtc = e.CreatedUtc,
            UpdatedUtc = TimeProvider.System.GetUtcNow()
        };

        _byId[id] = u;

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task DeactivateAsync(Guid tenantId, Guid id, CancellationToken cancellationToken)
    {
        _ = cancellationToken;

        if (!_byId.TryGetValue(id, out ScimUserRecord? e) || e.TenantId != tenantId)
            return Task.CompletedTask;

        DateTimeOffset now = TimeProvider.System.GetUtcNow();
        _byId[id] = new ScimUserRecord
        {
            Id = id,
            TenantId = tenantId,
            ExternalId = e.ExternalId,
            UserName = e.UserName,
            DisplayName = e.DisplayName,
            Active = false,
            ResolvedRole = e.ResolvedRole,
            ResolvedRoleOrigin = e.ResolvedRoleOrigin,
            DirectoryRemovedUtc = e.DirectoryRemovedUtc ?? now,
            CreatedUtc = e.CreatedUtc,
            UpdatedUtc = now
        };

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<ScimUserRecord> ReactivateAsync(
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
        _ = cancellationToken;

        if (!_byId.TryGetValue(id, out ScimUserRecord? existing) || existing.TenantId != tenantId)
            throw new InvalidOperationException($"SCIM user '{id:D}' was not found for tenant '{tenantId:D}'.");

        DateTimeOffset now = TimeProvider.System.GetUtcNow();
        ScimUserRecord u = new()
        {
            Id = id,
            TenantId = tenantId,
            ExternalId = externalId,
            UserName = userName,
            DisplayName = displayName,
            Active = active,
            ResolvedRole = resolvedRole,
            ResolvedRoleOrigin = resolvedRoleOrigin,
            DirectoryRemovedUtc = null,
            CreatedUtc = existing.CreatedUtc,
            UpdatedUtc = now
        };

        _byId[id] = u;

        return Task.FromResult(u);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<(string DisplayName, string ExternalId)>> ListGroupKeysForUserAsync(
        Guid tenantId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        _ = cancellationToken;

        return Task.FromResult<IReadOnlyList<(string DisplayName, string ExternalId)>>([]);
    }
}
