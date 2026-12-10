namespace ArchLucid.Application.Analysis;

/// <summary>Optional run export assurance annex inputs (FND-147 / FND-149 offline exports).</summary>
public sealed record RunExportPackageBuildOptions
{
    public bool IncludeFnd147SecondOrderOfflineExport { get; init; }

    public bool IncludeFnd149PortfolioCompareOfflineExport { get; init; }

    public string? ReleaseSha { get; init; }

    public string Product { get; init; } = "ArchLucid";
}