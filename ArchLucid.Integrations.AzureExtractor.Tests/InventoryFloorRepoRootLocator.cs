namespace ArchLucid.Integrations.AzureExtractor.Tests;

internal static class InventoryFloorRepoRootLocator
{
    public static string Locate()
    {
        string assuranceMarker = Path.Combine("tests", "assurance", "inventory-floor");

        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, assuranceMarker)))
            {
                return dir.FullName;
            }
        }

        throw new DirectoryNotFoundException(
            $"Repository root was not found (missing '{assuranceMarker}').");
    }
}