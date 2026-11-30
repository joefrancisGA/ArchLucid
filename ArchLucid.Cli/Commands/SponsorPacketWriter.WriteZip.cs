using System.IO.Compression;

namespace ArchLucid.Cli.Commands;

internal static partial class SponsorPacketWriter
{
    internal static async Task<int> WriteZipAsync(
        string sourceDirectory,
        string zipPath,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(zipPath);

        string fullSource = Path.GetFullPath(sourceDirectory);

        if (!Directory.Exists(fullSource))
            throw new DirectoryNotFoundException(fullSource);

        cancellationToken.ThrowIfCancellationRequested();
        string fullZipPath = Path.GetFullPath(zipPath);
        StringComparison pathComparison = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        string[] files = Directory.GetFiles(fullSource)
            .Where(file => !string.Equals(file, fullZipPath, pathComparison))
            .ToArray();
        Array.Sort(files, StringComparer.Ordinal);

        await ProofPacketZipWriter.WriteArchiveSafelyAsync(fullZipPath, async (zipStream, token) =>
        {
            using ZipArchive archive = new(zipStream, ZipArchiveMode.Create, leaveOpen: true);

            foreach (string filePath in files)
            {
                token.ThrowIfCancellationRequested();
                ZipArchiveEntry entry = archive.CreateEntry(Path.GetFileName(filePath), CompressionLevel.Optimal);

                await using Stream entryStream = entry.Open();
                await using FileStream input = new(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                await input.CopyToAsync(entryStream, token);
            }
        }, cancellationToken);

        return CliExitCode.Success;
    }
}
