namespace ArchLucid.Application.Analysis;

/// <summary>Optional run export annex inputs (FND-147 offline second-order export).</summary>
public sealed record RunExportPackageBuildOptions
{
    public bool IncludeFnd147SecondOrderOfflineExport { get; init; }

    public string? ReleaseSha { get; init; }

    public string Product { get; init; } = "ArchLucid";
}