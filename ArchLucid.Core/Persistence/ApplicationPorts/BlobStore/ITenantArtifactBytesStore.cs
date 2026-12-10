namespace ArchLucid.Core.Persistence.ApplicationPorts.BlobStore;

/// <summary>Reads and writes binary artifacts within the active tenant's storage namespace.</summary>
public interface ITenantArtifactBytesStore
{
    /// <summary>Writes an object by relative logical name and returns its storage URI.</summary>
    Task<string> WriteAsync(
        string containerName,
        string logicalName,
        byte[] content,
        string contentType,
        CancellationToken cancellationToken);

    /// <summary>Reads an object by relative logical name; returns null when the object is absent.</summary>
    Task<byte[]?> TryReadAsync(string containerName, string logicalName, CancellationToken cancellationToken);
}
