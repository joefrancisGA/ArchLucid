namespace ArchLucid.Contracts.Common;

/// <summary>
///     Normalizes timestamps whose storage or wire contract already specifies UTC.
///     Use only for such fields, not for unspecified user-entered local clock times.
/// </summary>
public static class StoredUtcTimestamp
{
    /// <summary>Preserves offset-free UTC ticks and converts explicitly local values to UTC.</summary>
    public static DateTime Normalize(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };
}
