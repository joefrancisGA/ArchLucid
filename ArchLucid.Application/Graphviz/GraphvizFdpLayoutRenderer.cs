using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

using ArchLucid.ContextIngestion.Diagram;
using ArchLucid.Core.Diagnostics;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Application.Graphviz;

[ExcludeFromCodeCoverage(Justification = "Requires external Graphviz fdp binary; integration-tested when available.")]
public sealed class GraphvizFdpLayoutRenderer(
    IOptionsMonitor<GraphvizOptions> options,
    ILogger<GraphvizFdpLayoutRenderer> logger) : IGraphvizLayoutRenderer
{
    private static readonly TimeSpan ProcessTimeout = TimeSpan.FromSeconds(10);

    private readonly IOptionsMonitor<GraphvizOptions> _options =
        options ?? throw new ArgumentNullException(nameof(options));

    private readonly ILogger<GraphvizFdpLayoutRenderer> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    public Task<GraphvizLayoutRenderResult> RenderSvgAsync(string dot, CancellationToken cancellationToken = default)
    {
        return RenderAsync(dot, cancellationToken);
    }

    public async Task<GraphvizLayoutRenderResult> RenderPngAsync(string dot, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dot);

        if (string.IsNullOrWhiteSpace(dot))
        {
            return Failed("DOT source was empty.");
        }

        GraphvizOptions settings = _options.CurrentValue;

        if (!settings.Enabled)
        {
            return Failed("Graphviz layout is disabled.");
        }

        string? binaryPath = ResolveBinaryPath(settings.FdpPath);

        if (binaryPath is null)
        {
            return Failed("Graphviz fdp binary was not found.");
        }

        using CancellationTokenSource timeoutCts = new(ProcessTimeout);
        using CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            timeoutCts.Token);

        try
        {
            return await RenderPngViaTempFileAsync(binaryPath, dot, linkedCts.Token);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Graphviz fdp PNG render failed.");
            }

            return Failed("Graphviz fdp PNG render failed.");
        }
    }

    private async Task<GraphvizLayoutRenderResult> RenderAsync(
        string dot,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dot);

        if (string.IsNullOrWhiteSpace(dot))
        {
            return Failed("DOT source was empty.");
        }

        GraphvizOptions settings = _options.CurrentValue;

        if (!settings.Enabled)
        {
            return Failed("Graphviz layout is disabled.");
        }

        string? binaryPath = ResolveBinaryPath(settings.FdpPath);

        if (binaryPath is null)
        {
            return Failed("Graphviz fdp binary was not found.");
        }

        try
        {
            ProcessStartInfo startInfo = new()
            {
                FileName = binaryPath,
                Arguments = "-Tsvg",
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            using CancellationTokenSource timeoutCts = new(ProcessTimeout);
            using CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken,
                timeoutCts.Token);

            (int exitCode, string stdout, string stderr) =
                await RunProcessAsync(startInfo, dot, linkedCts.Token);

            if (exitCode != 0)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning(
                        "Graphviz fdp exited with code {ExitCode}. DOT length {DotLength}. STDERR length {StdErrLength}",
                        exitCode,
                        dot.Length,
                        stderr.Length);
                }

                return Failed($"Graphviz fdp exited with code {exitCode}.");
            }

            return SanitizeSvg(stdout);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Graphviz fdp layout render failed.");
            }

            return Failed("Graphviz fdp layout render failed.");
        }
    }

    private async Task<GraphvizLayoutRenderResult> RenderPngViaTempFileAsync(
        string binaryPath,
        string dot,
        CancellationToken cancellationToken)
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "archlucid-graphviz", Guid.NewGuid().ToString("N"));

        try
        {
            Directory.CreateDirectory(tempDir);
            string inputPath = Path.Combine(tempDir, "diagram.dot");
            string outputPath = Path.Combine(tempDir, "diagram.png");
            await File.WriteAllTextAsync(inputPath, dot, cancellationToken);

            ProcessStartInfo startInfo = new()
            {
                FileName = binaryPath,
                Arguments = $"-Tpng -o \"{outputPath}\" \"{inputPath}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            (int exitCode, _, string stderr) =
                await RunProcessAsync(startInfo, null, cancellationToken);

            if (exitCode != 0)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning(
                        "Graphviz fdp PNG exited with code {ExitCode}. DOT length {DotLength}. STDERR length {StdErrLength}",
                        exitCode,
                        dot.Length,
                        stderr.Length);
                }

                return Failed($"Graphviz fdp PNG exited with code {exitCode}.");
            }

            if (!File.Exists(outputPath))
            {
                return Failed("Graphviz fdp PNG output file was missing.");
            }

            byte[] png = await File.ReadAllBytesAsync(outputPath, cancellationToken);

            if (png.Length == 0)
            {
                return Failed("Graphviz fdp returned empty PNG output.");
            }

            return new GraphvizLayoutRenderResult
            {
                Succeeded = true,
                Png = png,
            };
        }
        finally
        {
            try
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
            catch (Exception ex)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning(
                        ex,
                        "Failed to delete temporary Graphviz work directory '{TempDir}'.",
                        LogSanitizer.Sanitize(tempDir));
                }
            }
        }
    }

    private async Task<(int ExitCode, string Stdout, string Stderr)> RunProcessAsync(
        ProcessStartInfo startInfo, string? dot, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Graphviz fdp process did not start.");

        try
        {
            Task<string>? svg = dot is null ? null : process.StandardOutput.ReadToEndAsync(cancellationToken);
            Task output = svg is not null
                ? svg
                : process.StandardOutput.BaseStream.CopyToAsync(Stream.Null, cancellationToken);
            Task<string> error = process.StandardError.ReadToEndAsync(cancellationToken);
            Task input = dot is null ? Task.CompletedTask : WriteInputAsync(process, dot, cancellationToken);

            // Drain both pipes while the child is running, including while its input is being written.
            await Task.WhenAll(output, error, input, process.WaitForExitAsync(cancellationToken));
            return (process.ExitCode, svg is null ? string.Empty : await svg, await error);
        }
        finally
        {
            await StopProcessIfRunningAsync(process);
        }
    }

    private static async Task WriteInputAsync(Process process, string dot, CancellationToken cancellationToken)
    {
        try
        {
            await process.StandardInput.WriteAsync(dot.AsMemory(), cancellationToken);
        }
        finally
        {
            process.StandardInput.Close();
        }
    }

    private async Task StopProcessIfRunningAsync(Process process)
    {
        try
        {
            if (process.HasExited)
                return;

            process.Kill(entireProcessTree: true);
            using CancellationTokenSource stopTimeout = new(TimeSpan.FromSeconds(1));
            await process.WaitForExitAsync(stopTimeout.Token);
        }
        catch (InvalidOperationException) when (process.HasExited)
        {
            // The child exited before the termination request.
        }
        catch (Exception ex) when (ex is Win32Exception or NotSupportedException or OperationCanceledException)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
                _logger.LogWarning(ex, "Graphviz fdp process cleanup did not finish.");
        }
    }

    private GraphvizLayoutRenderResult SanitizeSvg(string svg)
    {
        SvgDiagramSanitizeResult sanitized = SvgDiagramSanitizer.Sanitize(RemoveStandardGraphvizSvgDeclaration(svg));

        if (string.IsNullOrWhiteSpace(sanitized.SanitizedContent))
        {
            return Failed("Graphviz SVG failed sanitization.");
        }

        return new GraphvizLayoutRenderResult
        {
            Succeeded = true,
            Svg = sanitized.SanitizedContent,
        };
    }

    private static string RemoveStandardGraphvizSvgDeclaration(string svg)
    {
        const string declaration = "<!DOCTYPE svg PUBLIC \"-//W3C//DTD SVG 1.1//EN\"";
        const string systemIdentifier = "\"http://www.w3.org/Graphics/SVG/1.1/DTD/svg11.dtd\">";
        ReadOnlySpan<char> remaining = svg.AsSpan().TrimStart();

        if (remaining.StartsWith("<?xml ", StringComparison.Ordinal))
        {
            int prologueEnd = remaining.IndexOf("?>", StringComparison.Ordinal);
            if (prologueEnd < 0)
                return svg;

            remaining = remaining[(prologueEnd + 2)..].TrimStart();
        }

        // The shared sanitizer still rejects all other declarations and never resolves the DTD.
        if (!remaining.StartsWith(declaration, StringComparison.Ordinal))
            return svg;

        ReadOnlySpan<char> afterPublicId = remaining[declaration.Length..];
        ReadOnlySpan<char> identifier = afterPublicId.TrimStart();
        if (identifier.Length == afterPublicId.Length
            || !identifier.StartsWith(systemIdentifier, StringComparison.Ordinal))
            return svg;

        int start = svg.Length - remaining.Length;
        int end = svg.Length - identifier.Length + systemIdentifier.Length;
        return svg.Remove(start, end - start);
    }

    private static GraphvizLayoutRenderResult Failed(string error)
    {
        return new GraphvizLayoutRenderResult
        {
            Succeeded = false,
            Error = error,
        };
    }

    internal static string? ResolveBinaryPath(string configuredPath)
    {
        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            return null;
        }

        if (Path.IsPathRooted(configuredPath) && File.Exists(configuredPath))
        {
            return configuredPath;
        }

        string? pathEnv = Environment.GetEnvironmentVariable("PATH");

        if (string.IsNullOrWhiteSpace(pathEnv))
        {
            return null;
        }

        foreach (string directory in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            string candidate = Path.Combine(directory.Trim(), configuredPath);

            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }
}
