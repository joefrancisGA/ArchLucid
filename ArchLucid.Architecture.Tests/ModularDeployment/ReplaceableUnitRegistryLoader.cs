using System.Text.Json;

namespace ArchLucid.Architecture.Tests.ModularDeployment;

internal static class ReplaceableUnitRegistryLoader
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    internal static ReplaceableUnitRegistryDocument Load()
    {
        string json = File.ReadAllText(ReplaceableUnitRegistryPaths.RegistryFilePath);

        return JsonSerializer.Deserialize<ReplaceableUnitRegistryDocument>(json, SerializerOptions)
            ?? throw new InvalidOperationException("replaceable-unit-registry.v1.json deserialized to null.");
    }
}