namespace ArchLucid.Core.Tests.AzureExtractor;

internal static class InventoryFloorDataFlowOracleAssuranceFixtureReader
{
    private const string InventoryFloorFolder = "inventory-floor";
    private const string OracleCaseGlobPrefix = "fnd190-data-flow-floor-oracle-";
    private const string OracleCaseGlobSuffix = "-case.json";

    public static IReadOnlyList<string> ListOracleCaseFilenames()
    {
        string folder = LocateInventoryFloorFolder();

        return Directory
            .EnumerateFiles(folder, $"{OracleCaseGlobPrefix}*{OracleCaseGlobSuffix}")
            .Select(Path.GetFileName)
            .Where(filename => !string.IsNullOrWhiteSpace(filename))
            .OrderBy(filename => filename, StringComparer.Ordinal)
            .Select(filename => filename!)
            .ToList();
    }

    public static string ReadText(string filename)
    {
        string path = Path.Combine(LocateInventoryFloorFolder(), filename);

        return File.ReadAllText(path);
    }

    private static string LocateInventoryFloorFolder()
    {
        const string relativeFolder = $"tests/assurance/{InventoryFloorFolder}";

        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            string candidate = Path.Combine(directory.FullName, relativeFolder);

            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new DirectoryNotFoundException($"Folder '{relativeFolder}' was not found.");
    }
}