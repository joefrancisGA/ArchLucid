namespace ArchLucid.Persistence.Sql;

/// <summary>
///     Escapes operator text for SQL Server <c>LIKE</c> so <c>%</c>, <c>_</c>, and <c>[</c>
///     are literals. Pair the result with <c>ESCAPE '\'</c> in the SQL.
/// </summary>
internal static class SqlLikePattern
{
    internal static string Escape(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        // Escape the escape character first so later \% / \_ replacements stay intact.
        // '[' starts a LIKE character class and is not covered by ESCAPE '\'.
        return value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal)
            .Replace("[", "[[]", StringComparison.Ordinal);
    }
}
