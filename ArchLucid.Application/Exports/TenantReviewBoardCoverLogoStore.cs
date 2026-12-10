using ArchLucid.Application.Exports.ArchitectureReviewBoard;
using ArchLucid.Core.Persistence.ApplicationPorts.BlobStore;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Persistence.ApplicationPorts.BlobStore;
using ArchLucid.Persistence.BlobStore;

namespace ArchLucid.Application.Exports;

/// <summary>
///     Stores cover logos under <see cref="TenantReviewBoardCoverLogoBlobPaths.ContainerName" /> with tenant path prefixing.
/// </summary>
public sealed class TenantReviewBoardCoverLogoStore : ITenantReviewBoardCoverLogoStore
{
    private readonly IScopeContextProvider? _scopeProvider;
    private readonly ITenantRegionalArtifactBlobClients? _regionalClients;
    private readonly ITenantArtifactBytesStore? _bytesStore;
    private readonly string? _localRootPath;

    public TenantReviewBoardCoverLogoStore(ITenantArtifactBytesStore bytesStore)
    {
        _bytesStore = bytesStore ?? throw new ArgumentNullException(nameof(bytesStore));
    }

    public TenantReviewBoardCoverLogoStore(
        IScopeContextProvider scopeProvider,
        ITenantRegionalArtifactBlobClients regionalClients)
    {
        _scopeProvider = scopeProvider ?? throw new ArgumentNullException(nameof(scopeProvider));
        _regionalClients = regionalClients ?? throw new ArgumentNullException(nameof(regionalClients));
    }

    public TenantReviewBoardCoverLogoStore(IScopeContextProvider scopeProvider, string localBlobRootPath)
    {
        _scopeProvider = scopeProvider ?? throw new ArgumentNullException(nameof(scopeProvider));

        if (string.IsNullOrWhiteSpace(localBlobRootPath))
            throw new ArgumentException("Local blob root is required.", nameof(localBlobRootPath));

        _localRootPath = Path.GetFullPath(localBlobRootPath);
    }

    /// <inheritdoc />
    public async Task UploadAsync(byte[] logoBytes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(logoBytes);
        ArchitectureReviewBoardCoverLogoValidator.ValidateLogo(logoBytes);

        string logicalPath = TenantReviewBoardCoverLogoBlobPaths.CoverLogoRelativePath;

        if (_bytesStore is not null)
        {
            string contentType = IsPng(logoBytes) ? "image/png" : "image/jpeg";
            await _bytesStore.WriteAsync(
                    TenantReviewBoardCoverLogoBlobPaths.ContainerName,
                    logicalPath,
                    logoBytes,
                    contentType,
                    cancellationToken)
                .ConfigureAwait(false);
            return;
        }

        if (_regionalClients is not null)
        {
            await UploadAzureAsync(logicalPath, logoBytes, cancellationToken).ConfigureAwait(false);
            return;
        }

        if (_localRootPath is not null)
        {
            await UploadLocalAsync(logicalPath, logoBytes, cancellationToken).ConfigureAwait(false);
            return;
        }

        throw new InvalidOperationException("Tenant review-board cover logo storage is not configured.");
    }

    /// <inheritdoc />
    public async Task<byte[]?> TryGetBytesAsync(CancellationToken cancellationToken)
    {
        string currentPath = TenantReviewBoardCoverLogoBlobPaths.CoverLogoRelativePath;
        byte[]? current = await TryReadLogicalPathAsync(currentPath, cancellationToken).ConfigureAwait(false);

        // A current object, even if corrupt, is authoritative. Do not resurrect superseded branding.
        if (current is not null)
            return ValidateStoredLogo(current);

        foreach (string suffix in new[] { ".png", ".jpg", ".jpeg" })
        {
            byte[]? legacy = await TryReadLogicalPathAsync(currentPath + suffix, cancellationToken).ConfigureAwait(false);
            if (legacy is { Length: > 0 })
                return ValidateStoredLogo(legacy);
        }

        return null;
    }

    private static byte[]? ValidateStoredLogo(byte[] bytes)
    {
        try
        {
            ArchitectureReviewBoardCoverLogoValidator.ValidateLogo(bytes);
            return bytes;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private async Task UploadAzureAsync(string logicalPath, byte[] logoBytes, CancellationToken cancellationToken)
    {
        Guid tenantId = _scopeProvider!.GetCurrentScope().TenantId;
        ITenantRegionalArtifactBlobClient blobClient =
            await _regionalClients!.GetArtifactsBlobClientAsync(tenantId, cancellationToken).ConfigureAwait(false);
        string scopedBlobName = ArtifactBlobTenantPaths.PrefixWithTenant(_scopeProvider!, logicalPath);
        string contentType = IsPng(logoBytes) ? "image/png" : "image/jpeg";

        await blobClient.UploadAsync(
                TenantReviewBoardCoverLogoBlobPaths.ContainerName,
                scopedBlobName,
                new BinaryData(logoBytes),
                contentType,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task UploadLocalAsync(string logicalPath, byte[] logoBytes, CancellationToken cancellationToken)
    {
        string fullPath = ResolveLocalFullPath(logicalPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await File.WriteAllBytesAsync(fullPath, logoBytes, cancellationToken).ConfigureAwait(false);
    }

    private async Task<byte[]?> TryReadLogicalPathAsync(string logicalPath, CancellationToken cancellationToken)
    {
        if (_bytesStore is not null)
        {
            return await _bytesStore.TryReadAsync(
                    TenantReviewBoardCoverLogoBlobPaths.ContainerName,
                    logicalPath,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        if (_regionalClients is not null)
            return await TryReadAzureAsync(logicalPath, cancellationToken).ConfigureAwait(false);

        if (_localRootPath is null)
            return null;

        string fullPath = ResolveLocalFullPath(logicalPath);

        if (!File.Exists(fullPath))
            return null;

        return await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
    }

    private string ResolveLocalFullPath(string logicalPath)
    {
        string safeContainer = SanitizeSegment(TenantReviewBoardCoverLogoBlobPaths.ContainerName);
        string scopedLogical = ArtifactBlobTenantPaths.PrefixWithTenant(_scopeProvider!, logicalPath);
        string safeName = SanitizeBlobName(scopedLogical);

        return Path.Combine(_localRootPath!, safeContainer, safeName);
    }

    private async Task<byte[]?> TryReadAzureAsync(string logicalPath, CancellationToken cancellationToken)
    {
        Guid tenantId = _scopeProvider!.GetCurrentScope().TenantId;
        ITenantRegionalArtifactBlobClient blobClient =
            await _regionalClients!.GetArtifactsBlobClientAsync(tenantId, cancellationToken).ConfigureAwait(false);
        string scopedBlobName = ArtifactBlobTenantPaths.PrefixWithTenant(_scopeProvider!, logicalPath);

        return await blobClient.TryDownloadAsync(
                TenantReviewBoardCoverLogoBlobPaths.ContainerName,
                scopedBlobName,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private static bool IsPng(byte[] logoBytes) =>
        logoBytes.Length >= 8 && logoBytes[0] == 0x89 && logoBytes[1] == 0x50;

    private static string SanitizeSegment(string segment) =>
        Path.GetInvalidFileNameChars().Aggregate(segment, (current, c) => current.Replace(c, '_')).Trim();

    private static string SanitizeBlobName(string blobName)
    {
        blobName = blobName.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        List<string> parts = blobName.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries)
            .Select(SanitizeSegment)
            .Where(static s => s.Length > 0)
            .ToList();

        return parts.Count > 0 ? Path.Combine(parts.ToArray()) : "cover-logo.bin";
    }
}
