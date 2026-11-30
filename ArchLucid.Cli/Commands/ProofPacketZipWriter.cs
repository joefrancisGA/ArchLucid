using System.IO.Compression;

namespace ArchLucid.Cli.Commands;

/// <summary>ZIP helper for <c>archlucid proof-packet</c>.</summary>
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

        string zipDirectory = Path.GetDirectoryName(fullZipPath)
            ?? throw new ArgumentException("An output ZIP filename is required.", nameof(zipPath));
        Directory.CreateDirectory(zipDirectory);
        string temporaryZip = Path.Combine(zipDirectory, $".archlucid-proof-{Guid.NewGuid():N}.tmp");
        bool ownsTemporaryZip = false;

        try
        {
            await using (FileStream archive = new(temporaryZip, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, useAsync: true))
            {
                ownsTemporaryZip = true;
                await ZipFile.CreateFromDirectoryAsync(sourcePath, archive, CompressionLevel.Optimal,
                    includeBaseDirectory: false, cancellationToken);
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
