using System.Data;

namespace ArchLucid.Persistence.Transactions;

/// <summary>
///     Guards optional <see cref="IDbConnection" /> / <see cref="IDbTransaction" /> enlistment pairs
///     so callers cannot open a connection without its unit-of-work transaction (or vice versa).
/// </summary>
internal static class EnlistedConnectionTransactionPair
{
    /// <summary>
    ///     Requires both arguments null (owned connection path) or both non-null (UoW enlistment).
    /// </summary>
    public static void RequireBothOrNeither(IDbConnection? connection, IDbTransaction? transaction)
    {
        if ((connection is null) == (transaction is null))
            return;

        throw new ArgumentException(
            "connection and transaction must both be provided for enlisted writes, or both omitted.");
    }
}
