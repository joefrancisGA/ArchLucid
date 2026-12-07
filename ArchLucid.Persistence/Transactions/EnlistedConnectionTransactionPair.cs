using System.Data;

namespace ArchLucid.Persistence.Transactions;

/// <summary>
///     Guards optional <see cref="IDbConnection" /> / <see cref="IDbTransaction" /> enlistment pairs
///     so callers cannot open a connection without its unit-of-work transaction (or vice versa).
/// </summary>
internal static class EnlistedConnectionTransactionPair
{
    /// <summary>
    ///     Requires both arguments null (owned connection path) or both non-null (UoW enlistment)
    ///     with <paramref name="transaction"/> belonging to <paramref name="connection"/>.
    /// </summary>
    public static void RequireBothOrNeither(IDbConnection? connection, IDbTransaction? transaction)
    {
        if (connection is null && transaction is null)
            return;

        if (connection is null)
        {
            throw new ArgumentException(
                "connection and transaction must both be provided for enlisted writes, or both omitted.",
                nameof(connection));
        }

        if (transaction is null)
        {
            throw new ArgumentException(
                "connection and transaction must both be provided for enlisted writes, or both omitted.",
                nameof(transaction));
        }

        if (!ReferenceEquals(transaction.Connection, connection))
        {
            throw new ArgumentException(
                "transaction must belong to the provided connection for enlisted writes.",
                nameof(transaction));
        }
    }
}
