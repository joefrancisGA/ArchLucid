namespace ArchLucid.Api.Controllers.Authority;

/// <summary>Request body for <c>POST /v1/artifacts/runs/{runId}/export/push</c>.</summary>
public sealed class RunExportBlobPushRequest
{
    /// <summary>
    ///     Azure Blob Storage SAS URL with <c>Write</c> or <c>Create</c> permission.
    ///     The ZIP is uploaded via HTTP PUT as a <c>BlockBlob</c>.
    /// </summary>
    public string DestinationSasUrl { get; init; } = string.Empty;

    /// <summary>
    ///     When true, the pushed ZIP includes <c>assurance/fnd147-second-order-architecture-run-export.json</c>
    ///     (requires owner config <c>ArchLucid:Assurance:RunExport:AllowFnd147SecondOrderOfflineExport</c>).
    /// </summary>
    public bool IncludeFnd147SecondOrderOfflineExport { get; init; }

    /// <summary>40-character git revision for the offline export harness (required when annex is requested).</summary>
    public string? ReleaseSha { get; init; }

    /// <summary>Optional product label on the export envelope (defaults to ArchLucid).</summary>
    public string? Product { get; init; }

    /// <summary>
    ///     When true, the pushed ZIP includes <c>assurance/fnd149-portfolio-compare-per-option-export.json</c>
    ///     (requires owner config <c>ArchLucid:Assurance:RunExport:AllowFnd149PortfolioCompareOfflineExport</c>).
    /// </summary>
    public bool IncludeFnd149PortfolioCompareOfflineExport { get; init; }
}
