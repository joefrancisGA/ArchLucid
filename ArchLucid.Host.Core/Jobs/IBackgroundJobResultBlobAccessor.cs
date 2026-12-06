using ArchLucid.Application.Jobs;

namespace ArchLucid.Host.Core.Jobs;

public interface IBackgroundJobResultBlobAccessor
{
    /// <summary>Uploads to a new immutable key for this invocation, not a shared key for the job.</summary>
    Task<string> UploadAsync(string jobId, BackgroundJobFile file, CancellationToken cancellationToken = default);

    /// <summary>Removes a known-unpublished upload. Missing blobs are ignored.</summary>
    Task DeleteIfExistsAsync(string blobName, CancellationToken cancellationToken = default);

    Task<BackgroundJobFile?> DownloadAsync(
        string blobName,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default);
}
