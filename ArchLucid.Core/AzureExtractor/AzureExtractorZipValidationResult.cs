namespace ArchLucid.Core.AzureExtractor;

/// <summary>Outcome of local Azure extractor package ZIP structure validation.</summary>
public sealed class AzureExtractorZipValidationResult
{
    public bool IsValid
    {
        get;

        init;
    }

    public string? ErrorDetail
    {
        get;

        init;
    }

    /// <summary>True when the archive cannot be read or fails ZIP safety validation.</summary>
    public bool IsInvalidArchive
    {
        get;

        init;
    }

    /// <summary>True when a required manifest is missing or a checked JSON entry fails schema validation.</summary>
    public bool IsSchemaRejection
    {
        get;

        init;
    }

    public int FileEntryCount
    {
        get;

        init;
    }
}
