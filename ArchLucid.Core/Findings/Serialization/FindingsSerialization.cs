using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Contracts.Findings;

namespace ArchLucid.Core.Findings.Serialization;

/// <summary>
///     Round-trip serialization for findings snapshots with typed payload rehydration.
/// </summary>
public static class FindingsSerialization
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private static readonly JsonSerializerOptions RepositoryStorageOptions = CreateOptions(includeEvidenceMetadata: true);

    public static JsonSerializerOptions CreateOptions() => CreateOptions(includeEvidenceMetadata: false);

    private static JsonSerializerOptions CreateOptions(bool includeEvidenceMetadata)
    {
        JsonSerializerOptions o = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };
        o.Converters.Add(new FindingJsonConverter(includeEvidenceMetadata));
        return o;
    }

    /// <summary>Preserves the existing byte projection used for committed artifact hashing and recovery.</summary>
    public static string SerializeSnapshot(FindingsSnapshot snapshot)
    {
        return JsonSerializer.Serialize(snapshot, Options);
    }

    /// <summary>Preserves evidence metadata for repository round trips without changing committed artifact bytes.</summary>
    public static string SerializeSnapshotForRepositoryStorage(FindingsSnapshot snapshot) =>
        JsonSerializer.Serialize(snapshot, RepositoryStorageOptions);

    public static FindingsSnapshot DeserializeSnapshot(string json)
    {
        FindingsSnapshot s = JsonSerializer.Deserialize<FindingsSnapshot>(json, Options) ?? new FindingsSnapshot { TotalEstimatedSavings = 0m };
        FindingsSnapshotMigrator.Apply(s);
        return s;
    }
}
