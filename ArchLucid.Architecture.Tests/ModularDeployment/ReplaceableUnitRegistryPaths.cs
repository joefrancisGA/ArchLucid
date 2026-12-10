namespace ArchLucid.Architecture.Tests.ModularDeployment;

internal static class ReplaceableUnitRegistryPaths
{
    internal static string RegistryFilePath =>
        Path.Combine(RepoRoot, "docs", "architecture", "data", "replaceable-unit-registry.v1.json");

    internal static string RepoRoot => ProductCapability.ProductCapabilityMapPaths.RepoRoot;
}