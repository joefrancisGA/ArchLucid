namespace ArchLucid.Persistence.Orchestration;

/// <summary>Truncates exception text for persistence on outbox telemetry columns (<c>LastAttemptError</c>).</summary>
public static class AuthorityPipelineWorkErrorSummary
{
    public const int MaxLength = 400;

    /// <summary>Returns empty when <paramref name="exception" /> is null (defensive; some callers surface a nullable fault).</summary>
    public static string From(Exception? exception)
    {
        if (exception is null)
            return string.Empty;

        string composed = $"{exception.GetType().Name}:{exception.Message}";
        return Truncate(composed);
    }

    public static string TruncateNullable(string? value)
    {
        return string.IsNullOrEmpty(value) ? string.Empty : Truncate(value);
    }

    private static string Truncate(string value)
    {
        if (value.Length <= MaxLength)
            return value;

        int prefixLength = MaxLength - 3;
        if (char.IsSurrogatePair(value, prefixLength - 1))
            prefixLength--;

        return $"{value[..prefixLength]}...";
    }
}
