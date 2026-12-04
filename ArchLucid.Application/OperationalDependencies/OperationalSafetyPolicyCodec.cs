using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Core.Tenancy;

namespace ArchLucid.Application.OperationalDependencies;

/// <summary>Versioned compact encoding for the existing bounded TenantSettings value column.</summary>
internal static class OperationalSafetyPolicyCodec
{
    private static readonly JsonSerializerOptions Options = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    internal static string Encode(VersionedOperationalSafetyPolicy version)
    {
        OperationalSafetyPolicy p = version.Policy;
        string value = JsonSerializer.Serialize(new Stored(OperationalSafetyPolicyRules.SchemaVersion, version.Revision,
            p.CriticalService, p.MaximumCriticalOutages, p.MinimumAvailabilityBasisPoints, p.MaximumDowntimeSeconds,
            PackWindows(p.MaintenanceWindows), PackWindows(p.ChangeFreezes), p.MaximumOperationalRisk,
            p.MinimumAvailableOperators, p.RequireRollbackEvidence, p.PreferStaffedWindow, p.PreferReversibleChange), Options);
        if (value.Length > TenantSettingsSchemaLimits.SettingValueMaxLength)
            throw new ArgumentException("The operational safety policy exceeds the supported settings size.", nameof(version));

        return value;
    }

    internal static VersionedOperationalSafetyPolicy? Decode(string? value)
    {
        if (value is null || value.Length > TenantSettingsSchemaLimits.SettingValueMaxLength)
            return null;

        try
        {
            var stored = JsonSerializer.Deserialize<Stored>(value, Options);
            if (stored is null || stored.Version != OperationalSafetyPolicyRules.SchemaVersion || stored.Revision == Guid.Empty)
                return null;

            var policy = new OperationalSafetyPolicy(stored.CriticalService, stored.MaximumCriticalOutages,
                stored.MinimumAvailabilityBasisPoints, stored.MaximumDowntimeSeconds, UnpackWindows(stored.Maintenance),
                UnpackWindows(stored.Freezes), stored.Risk, stored.Staffing, stored.Rollback, stored.PreferStaffed,
                stored.PreferReversible);
            return OperationalSafetyPolicyRules.Validate(policy).Count == 0 ? new(stored.Revision, policy) : null;
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or FormatException)
        {
            return null;
        }
    }

    private static long[]? PackWindows(IReadOnlyList<OperationalPolicyWindow>? windows) =>
        windows?.OrderBy(window => window.FromUtc).SelectMany(window => new[]
        {
            window.FromUtc.ToUnixTimeSeconds(), window.ToUtc.ToUnixTimeSeconds(),
        }).ToArray();

    private static IReadOnlyList<OperationalPolicyWindow>? UnpackWindows(long[]? seconds)
    {
        if (seconds is null)
            return null;
        if (seconds.Length % 2 != 0)
            throw new FormatException("Invalid window endpoints.");

        return Array.AsReadOnly(seconds.Chunk(2).Select(endpoints => new OperationalPolicyWindow(
            DateTimeOffset.FromUnixTimeSeconds(endpoints[0]), DateTimeOffset.FromUnixTimeSeconds(endpoints[1]))).ToArray());
    }

    private sealed record Stored(
        [property: JsonPropertyName("v")] int Version,
        [property: JsonPropertyName("rev")] Guid Revision,
        [property: JsonPropertyName("c")] bool? CriticalService,
        [property: JsonPropertyName("o")] int? MaximumCriticalOutages,
        [property: JsonPropertyName("a")] int? MinimumAvailabilityBasisPoints,
        [property: JsonPropertyName("d")] int? MaximumDowntimeSeconds,
        [property: JsonPropertyName("m")] long[]? Maintenance,
        [property: JsonPropertyName("f")] long[]? Freezes,
        [property: JsonPropertyName("r")] OperationalRiskBand? Risk,
        [property: JsonPropertyName("s")] int? Staffing,
        [property: JsonPropertyName("b")] bool? Rollback,
        [property: JsonPropertyName("ps")] bool? PreferStaffed,
        [property: JsonPropertyName("pr")] bool? PreferReversible);
}
