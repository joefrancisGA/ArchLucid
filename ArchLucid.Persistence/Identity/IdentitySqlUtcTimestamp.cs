namespace ArchLucid.Persistence.Identity;

/// <summary>Restores the UTC interpretation of timezone-free SQL datetime2 identity columns.</summary>
internal static class IdentitySqlUtcTimestamp
{
    public static DateTimeOffset Read(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    public static DateTimeOffset? Read(DateTime? value) =>
        value.HasValue ? Read(value.Value) : null;
}
