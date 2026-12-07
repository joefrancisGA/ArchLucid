using System.Data;

using ArchLucid.Core.Scoping;

namespace ArchLucid.Core.Persistence.ApplicationPorts.Architecture;

public interface IArchitectureInventoryBindingRepository
{
    Task<ArchitectureInventoryBindingRecord?> TryGetByArchitectureIdAsync(
        ScopeContext scope,
        Guid architectureId,
        CancellationToken cancellationToken = default);

    /// <param name="connection">
    ///     Optional UoW connection. When set, <paramref name="transaction"/> must also be set (and vice versa).
    /// </param>
    /// <param name="transaction">
    ///     Optional UoW transaction paired with <paramref name="connection"/> for same-TX Required audit.
    /// </param>
    Task UpsertAsync(
        ArchitectureInventoryBindingRecord record,
        CancellationToken cancellationToken = default,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null);

    /// <param name="connection">
    ///     Optional UoW connection. When set, <paramref name="transaction"/> must also be set (and vice versa).
    /// </param>
    /// <param name="transaction">
    ///     Optional UoW transaction paired with <paramref name="connection"/> for same-TX Required audit.
    /// </param>
    Task<bool> TryDeleteByArchitectureIdAsync(
        ScopeContext scope,
        Guid architectureId,
        CancellationToken cancellationToken = default,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null);
}
