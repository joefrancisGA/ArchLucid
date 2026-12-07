using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Connections;

/// <summary>
///     Identifies transient SQL Server error codes that are safe to retry.
///     Shared by <c>SqlConnectionHealthCheck</c> and <c>ResilientSqlConnectionFactory</c>.
/// </summary>
/// <remarks>
///     Error numbers: <c>-2</c> = timeout; <c>1204</c> = lock resource pressure; <c>1205</c> = deadlock victim; <c>1222</c> = lock request timeout (safe to retry when the UoW rolled back);
///     <c>3960</c> / <c>41301</c> / <c>41302</c> = snapshot or memory-optimized update conflicts under RCSI (safe to retry after the UoW rolled back);
///     <c>40613</c> / <c>40645</c> = Azure SQL DB unavailable; <c>40197</c> / <c>40501</c> = service / elastic pool capacity pressure;
///     <c>49918–49920</c> = Azure throttling; <c>10928</c> / <c>10929</c> = resource throttling;
///     <c>233</c> / <c>10053</c> / <c>10054</c> / <c>10060</c> = network-layer connection failures under CI SQL pressure.
/// </remarks>
public static class SqlTransientDetector
{
    /// <summary>
    ///     Returns <see langword="true" /> when the <see cref="SqlException" /> represents a transient, retriable
    ///     condition.
    /// </summary>
    public static bool IsTransient(SqlException? ex) => IsTransient((Exception?)ex);

    private static bool IsTransientSqlException(SqlException ex)
    {
        if (IsSnapshotOrUpdateConflict(ex))
            return true;

        return ex.Number is -2
            or 1204
            or 1205
            or 1222
            or 233
            or 40613
            or 40645
            or 40197
            or 40501
            or 10053
            or 10054
            or 10060
            or 10928
            or 10929
            or 49918
            or 49919
            or 49920;
    }

    /// <summary>
    ///     Returns <see langword="true" /> when the exception or any nested <see cref="Exception.InnerException" /> is a
    ///     transient SQL or timeout error.
    /// </summary>
    /// <remarks>
    ///     Dapper and repository layers may wrap <see cref="SqlException" /> more than one level deep; parallel commits
    ///     can surface deadlock (<c>1205</c>) inside wrappers — walking the full chain keeps commit retries effective.
    /// </remarks>
    public static bool IsTransient(Exception? ex)
    {
        if (ex is null)
            return false;

        var sawSqlException = false;
        for (Exception? e = ex; e is not null; e = e.InnerException)
        {
            if (e is not SqlException sqlEx)
                continue;

            sawSqlException = true;
            if (IsTransientSqlException(sqlEx))
                return true;
        }

        if (sawSqlException)
            return false;

        for (Exception? e = ex; e is not null; e = e.InnerException)
        {
            if (e is TimeoutException)
                return true;
        }

        return false;
    }

    /// <summary>
    ///     Snapshot isolation / RCSI update conflicts and memory-optimized table snapshot conflicts are retriable
    ///     when the caller transaction was aborted and the unit of work will be replayed.
    /// </summary>
    private static bool IsSnapshotOrUpdateConflict(SqlException ex) =>
        ex.Number is 3960 or 41301 or 41302;
}
