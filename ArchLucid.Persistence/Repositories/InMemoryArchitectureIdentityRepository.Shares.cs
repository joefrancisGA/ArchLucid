using System.Data;

using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.Repositories;

public sealed partial class InMemoryArchitectureIdentityRepository
{
    public Task<bool> TrySetRestrictToSharesAsync(
        ScopeContext scope,
        Guid architectureId,
        bool restrictToShares,
        CancellationToken cancellationToken = default,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        cancellationToken.ThrowIfCancellationRequested();

        // InMemory has no ADO enlistment; optional connection/transaction are ignored.
        _ = connection;
        _ = transaction;

        return Task.FromResult(UpdateScopedRecord(
            scope, architectureId, null, record => record.RestrictToShares = restrictToShares));
    }

    private async Task<List<ArchitectureIdentityRecord>> FilterByShareVisibilityAsync(
        ScopeContext scope,
        List<ArchitectureIdentityRecord> identities,
        string? actorOidForShareFilter,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(actorOidForShareFilter) || _shareRepository is null)
            return identities;

        string actorOid = actorOidForShareFilter.Trim();
        List<ArchitectureIdentityRecord> visible = [];

        foreach (ArchitectureIdentityRecord identity in identities)
        {
            if (!identity.RestrictToShares)
            {
                visible.Add(identity);

                continue;
            }

            ArchitectureShareRecord? share = await _shareRepository.TryGetAsync(
                scope,
                identity.ArchitectureId,
                actorOid,
                cancellationToken);

            if (share is not null)
                visible.Add(identity);
        }

        return visible;
    }
}
