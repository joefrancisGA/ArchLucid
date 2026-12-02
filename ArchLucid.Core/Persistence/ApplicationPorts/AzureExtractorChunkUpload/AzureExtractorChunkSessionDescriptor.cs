using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.AzureExtractorChunkUpload;

/// <summary>Immutable inputs captured when a chunked extractor upload session is created.</summary>
public sealed class AzureExtractorChunkSessionDescriptor
{
    private readonly (Guid TenantId, Guid WorkspaceId, Guid ProjectId) _scopeIds;

    public AzureExtractorChunkSessionDescriptor(
        ScopeContext scope,
        string originalFileName,
        int totalChunks,
        long? declaredTotalBytes)
    {
        ArgumentNullException.ThrowIfNull(scope);
        _scopeIds = (scope.TenantId, scope.WorkspaceId, scope.ProjectId);

        if (string.IsNullOrWhiteSpace(originalFileName))
            throw new ArgumentException("Original file name is required.", nameof(originalFileName));

        if (totalChunks < 1)
            throw new ArgumentOutOfRangeException(nameof(totalChunks), totalChunks, "Total chunks must be at least 1.");

        OriginalFileName = originalFileName.Trim();
        TotalChunks = totalChunks;
        DeclaredTotalBytes = declaredTotalBytes;
    }

    /// <summary>Returns a detached copy of the scope captured at session creation.</summary>
    public ScopeContext Scope => new()
    {
        TenantId = _scopeIds.TenantId,
        WorkspaceId = _scopeIds.WorkspaceId,
        ProjectId = _scopeIds.ProjectId,
    };

    public string OriginalFileName
    {
        get;
    }

    public int TotalChunks
    {
        get;
    }

    public long? DeclaredTotalBytes
    {
        get;
    }
}
