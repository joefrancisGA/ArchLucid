using System.Diagnostics;
using System.Globalization;

using ArchLucid.Application.Graphviz;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ArchLucid.Application.Tests.Graphviz;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class GraphvizRenderLifetimeTests
{
    [PosixTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Cancelling_a_render_reaps_the_started_process(bool png)
    {
        if (OperatingSystem.IsWindows())
            return;

        DirectoryInfo directory = Directory.CreateTempSubdirectory("archlucid-graphviz-test-");
        string script = Path.Combine(directory.FullName, "fdp-test");
        string pidFile = script + ".pid";
        Process? child = null;
        using CancellationTokenSource caller = new();
        try
        {
            await File.WriteAllTextAsync(script, """
                #!/bin/sh
                printf '%s\n' "$$" > "$0.pid"
                exec sleep 20
                """.ReplaceLineEndings("\n") + "\n");
            File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            GraphvizFdpLayoutRenderer renderer = new(new StaticOptions(script),
                NullLogger<GraphvizFdpLayoutRenderer>.Instance);

            Task<GraphvizLayoutRenderResult> render = png
                ? renderer.RenderPngAsync("digraph G { a; }", caller.Token)
                : renderer.RenderSvgAsync("digraph G { a; }", caller.Token);

            using CancellationTokenSource startup = new(TimeSpan.FromSeconds(5));
            while (!File.Exists(pidFile)
                || string.IsNullOrWhiteSpace(await File.ReadAllTextAsync(pidFile, startup.Token)))
                await Task.Delay(20, startup.Token);

            int pid = int.Parse(await File.ReadAllTextAsync(pidFile, startup.Token), CultureInfo.InvariantCulture);
            child = Process.GetProcessById(pid);
            caller.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                async () => await render.WaitAsync(TimeSpan.FromSeconds(4)));

            Assert.True(child.HasExited, "The renderer returned before stopping its child process.");
        }
        finally
        {
            caller.Cancel();
            if (child is not null)
            {
                using (child)
                {
                    if (!child.HasExited)
                        child.Kill(entireProcessTree: true);
                }
            }
            directory.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Available_fdp_still_renders_a_small_diagram(bool png)
    {
        if (GraphvizFdpLayoutRenderer.ResolveBinaryPath("fdp") is null)
            return;

        GraphvizFdpLayoutRenderer renderer = new(new StaticOptions("fdp"),
            NullLogger<GraphvizFdpLayoutRenderer>.Instance);
        GraphvizLayoutRenderResult result = png
            ? await renderer.RenderPngAsync("digraph G { a -> b; }", CancellationToken.None)
            : await renderer.RenderSvgAsync("digraph G { a -> b; }", CancellationToken.None);

        Assert.True(result.Succeeded, result.Error);
        if (png)
            Assert.NotEmpty(Assert.IsType<byte[]>(result.Png));
        else
            Assert.Contains("<svg", result.Svg);
    }

    [PosixFact]
    public async Task Nonstandard_svg_declaration_is_still_rejected()
    {
        if (OperatingSystem.IsWindows())
            return;

        DirectoryInfo directory = Directory.CreateTempSubdirectory("archlucid-graphviz-test-");
        try
        {
            string script = Path.Combine(directory.FullName, "fdp-test");
            await File.WriteAllTextAsync(script, """
                #!/bin/sh
                printf '%s\n' '<!DOCTYPE svg>' '<svg xmlns="http://www.w3.org/2000/svg"/>'
                """.ReplaceLineEndings("\n") + "\n");
            File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            GraphvizFdpLayoutRenderer renderer = new(new StaticOptions(script),
                NullLogger<GraphvizFdpLayoutRenderer>.Instance);

            GraphvizLayoutRenderResult result = await renderer.RenderSvgAsync("digraph G { a; }");

            Assert.False(result.Succeeded);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private sealed class StaticOptions(string path) : IOptionsMonitor<GraphvizOptions>
    {
        public GraphvizOptions CurrentValue { get; } = new() { Enabled = true, FdpPath = path };

        public GraphvizOptions Get(string? name) => CurrentValue;

        public IDisposable? OnChange(Action<GraphvizOptions, string?> listener) => null;
    }

    public sealed class PosixTheoryAttribute : TheoryAttribute
    {
        public PosixTheoryAttribute()
        {
            if (OperatingSystem.IsWindows())
                Skip = "The fixture requires POSIX processes and file permissions.";
        }
    }

    public sealed class PosixFactAttribute : FactAttribute
    {
        public PosixFactAttribute()
        {
            if (OperatingSystem.IsWindows())
                Skip = "The fixture requires POSIX processes and file permissions.";
        }
    }
}
