using System.Text.Json;

namespace ArchLucid.Architecture.Tests.ProductCapability;

/// <summary>Loads the TB-2401 product-line catalog integration contract JSON.</summary>
internal static class ProductLineCatalogSplitContractLoader
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    internal static ProductLineCatalogSplitContractDocument Load()
    {
        string path = ProductLineCatalogSplitContractPaths.ContractJsonPath;

        if (!File.Exists(path))
            throw new FileNotFoundException("Product-line catalog split contract is missing.", path);

        string json = ArchitectureSourceProbe.ReadPathWithPartials(path);
        ProductLineCatalogSplitContractDocument? document =
            JsonSerializer.Deserialize<ProductLineCatalogSplitContractDocument>(json, SerializerOptions);

        if (document is null)
            throw new InvalidOperationException($"Failed to deserialize catalog split contract: {path}");

        return document;
    }
}