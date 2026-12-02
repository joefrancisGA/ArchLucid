using System.IO.Compression;

namespace ArchLucid.Cli.Commands;

/// <summary>Creates proof ZIPs and stages packet ZIPs before replacing their destinations.</summary>
internal static class ProofPacketZipWriter
{
    public static async Task WriteDirectoryToZipAsync(
        string sourceDirectory,
        string zipPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(zipPath);

        if (!Directory.Exists(sourceDirectory))
            throw new DirectoryNotFoundException($"Proof packet directory not found: {sourceDirectory}");

        cancellationToken.ThrowIfCancellationRequested();
        string sourcePath = Path.GetFullPath(sourceDirectory);
        string fullZipPath = Path.GetFullPath(zipPath);
        string relativeOutput = Path.GetRelativePath(sourcePath, fullZipPath);

        if (!Path.IsPathRooted(relativeOutput)
            && relativeOutput != ".."
            && !relativeOutput.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new ArgumentException("The output ZIP must be outside the proof packet source directory.", nameof(zipPath));
        }

        await WriteArchiveSafelyAsync(fullZipPath, (archive, token) =>
            ZipFile.CreateFromDirectoryAsync(sourcePath, archive, CompressionLevel.Optimal,
                includeBaseDirectory: false, token), cancellationToken);
    }

    internal static async Task WriteArchiveSafelyAsync(
        string zipPath,
        Func<Stream, CancellationToken, Task> writeArchiveAsync,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string fullZipPath = Path.GetFullPath(zipPath);
        string zipDirectory = Path.GetDirectoryName(fullZipPath)
            ?? throw new ArgumentException("An output ZIP filename is required.", nameof(zipPath));
        Directory.CreateDirectory(zipDirectory);
        string temporaryZip = Path.Combine(zipDirectory, $".archlucid-packet-{Guid.NewGuid():N}.tmp");
        bool ownsTemporaryZip = false;

        try
        {
            await using (FileStream archive = new(temporaryZip, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, useAsync: true))
            {
                ownsTemporaryZip = true;
                await writeArchiveAsync(archive, cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporaryZip, fullZipPath, overwrite: true);
            ownsTemporaryZip = false;
        }
        finally
        {
            if (ownsTemporaryZip)
                File.Delete(temporaryZip);
        }
    }
}
