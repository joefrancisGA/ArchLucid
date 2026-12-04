namespace ArchLucid.Architecture.Tests.ProductCapability;

/// <summary>Deserialized TB-2401 catalog integration contract (subset used by architecture tests).</summary>
internal sealed class ProductLineCatalogSplitContractDocument
{
    public int Version { get; init; }

    public string? ContractId { get; init; }

    public string? Tb2401Phase { get; init; }

    public bool PhysicalCatalogSplitAuthorized { get; init; }

    public IReadOnlyList<ProductLineCatalogTableBand> TableBands { get; init; } = [];

    public IReadOnlyList<ProductLineCatalogMigrationPhase> MigrationPhases { get; init; } = [];
}

internal sealed class ProductLineCatalogTableBand
{
    public string? BandId { get; init; }

    public string? SurvivesSplit { get; init; }
}

internal sealed class ProductLineCatalogMigrationPhase
{
    public int Phase { get; init; }

    public bool DualWriteFk { get; init; }
}