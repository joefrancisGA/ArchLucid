using System.Collections.Concurrent;
using System.Data;

using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.Repositories;

public sealed class InMemoryArchitectureShareRepository : IArchitectureShareRepository
{
    // Share records do not carry scope identifiers, so scope must be part of the storage key.
    // This mirrors the tenant/workspace/project predicates used by the SQL repository.
    private readonly ConcurrentDictionary<
        (Guid TenantId, Guid WorkspaceId, Guid ProjectId, Guid ArchitectureId, string ActorOid),
        ArchitectureShareRecord> _byKey = new();

    public Task<IReadOnlyList<ArchitectureShareRecord>> ListByArchitectureIdAsync(
        ScopeContext scope,
        Guid architectureId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        cancellationToken.ThrowIfCancellationRequested();

        List<ArchitectureShareRecord> shares = _byKey
            .Where(entry => IsInScope(entry.Key, scope, architectureId))
            .Select(entry => entry.Value)
            .OrderBy(record => record.ActorOid, StringComparer.Ordinal)
            .Select(Clone)
            .ToList();

        return Task.FromResult<IReadOnlyList<ArchitectureShareRecord>>(shares);
    }

    public Task<ArchitectureShareRecord?> TryGetAsync(
        ScopeContext scope,
        Guid architectureId,
        string actorOid,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorOid);
        cancellationToken.ThrowIfCancellationRequested();

        if (!_byKey.TryGetValue(Key(scope, architectureId, actorOid), out ArchitectureShareRecord? record))
            return Task.FromResult<ArchitectureShareRecord?>(null);

        return Task.FromResult<ArchitectureShareRecord?>(Clone(record));
    }

    public Task UpsertAsync(
        ScopeContext scope,
        ArchitectureShareRecord record,
        CancellationToken cancellationToken = default,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(record);
        ArgumentException.ThrowIfNullOrWhiteSpace(record.ActorOid);
        cancellationToken.ThrowIfCancellationRequested();

        // InMemory has no ADO enlistment; optional connection/transaction are ignored.
        _ = connection;
        _ = transaction;

        _byKey[Key(scope, record.ArchitectureId, record.ActorOid)] = Clone(record);

        return Task.CompletedTask;
    }

    public Task<bool> TryDeleteAsync(
        ScopeContext scope,
        Guid architectureId,
        string actorOid,
        CancellationToken cancellationToken = default,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorOid);
        cancellationToken.ThrowIfCancellationRequested();

        // InMemory has no ADO enlistment; optional connection/transaction are ignored.
        _ = connection;
        _ = transaction;

        return Task.FromResult(_byKey.TryRemove(Key(scope, architectureId, actorOid), out _));
    }

    public Task<int> CountByArchitectureIdAsync(
        ScopeContext scope,
        Guid architectureId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        cancellationToken.ThrowIfCancellationRequested();

        int count = _byKey.Keys.Count(key => IsInScope(key, scope, architectureId));

        return Task.FromResult(count);
    }

    private static (Guid TenantId, Guid WorkspaceId, Guid ProjectId, Guid ArchitectureId, string ActorOid)
        Key(ScopeContext scope, Guid architectureId, string actorOid) =>
        (scope.TenantId, scope.WorkspaceId, scope.ProjectId, architectureId, actorOid.Trim());

    private static bool IsInScope(
        (Guid TenantId, Guid WorkspaceId, Guid ProjectId, Guid ArchitectureId, string ActorOid) key,
        ScopeContext scope,
        Guid architectureId) =>
        key.TenantId == scope.TenantId
        && key.WorkspaceId == scope.WorkspaceId
        && key.ProjectId == scope.ProjectId
        && key.ArchitectureId == architectureId;

    private static ArchitectureShareRecord Clone(ArchitectureShareRecord record) =>
        new()
        {
            ArchitectureId = record.ArchitectureId,
            ActorOid = record.ActorOid,
            Role = record.Role,
            GrantedBy = record.GrantedBy,
            GrantedUtc = record.GrantedUtc,
            RowVersion = record.RowVersion?.ToArray(),
        };
}
