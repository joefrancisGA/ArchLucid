using ArchLucid.Cli.Commands;

using FluentAssertions;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class TenantIsolationNegativeTestCommandArtifactsTests
{
    [Fact]
    public async Task WriteArtifactsAsync_writes_filename_only_json_out_to_working_directory()
    {
        string workingDirectory = Path.Combine(Path.GetTempPath(), "tenant-isolation-artifacts-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workingDirectory);
        string priorDirectory = Directory.GetCurrentDirectory();

        try
        {
            Directory.SetCurrentDirectory(workingDirectory);

            TenantIsolationNegativeTestOutputResolution outputPaths = new()
            {
                JsonPath = "tenant-isolation-negative-test.json",
            };

            await TenantIsolationNegativeTestCommand.WriteArtifactsAsync(
                outputPaths,
                """{"overallVerdict":"pass"}""",
                string.Empty,
                CancellationToken.None);

            string jsonPath = Path.Combine(workingDirectory, "tenant-isolation-negative-test.json");

            File.Exists(jsonPath).Should().BeTrue();
            (await File.ReadAllTextAsync(jsonPath)).Should().Be("""{"overallVerdict":"pass"}""");
        }
        finally
        {
            Directory.SetCurrentDirectory(priorDirectory);

            if (Directory.Exists(workingDirectory))
                Directory.Delete(workingDirectory, recursive: true);
        }
    }

    [Fact]
    public async Task WriteArtifactsAsync_writes_utf8_without_byte_order_mark()
    {
        string workingDirectory = Path.Combine(Path.GetTempPath(), "tenant-isolation-artifacts-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workingDirectory);
        string priorDirectory = Directory.GetCurrentDirectory();

        try
        {
            Directory.SetCurrentDirectory(workingDirectory);

            TenantIsolationNegativeTestOutputResolution outputPaths = new()
            {
                JsonPath = "report.json",
                MarkdownPath = "report.md",
            };

            await TenantIsolationNegativeTestCommand.WriteArtifactsAsync(
                outputPaths,
                """{"overallVerdict":"pass"}""",
                "# Tenant isolation",
                CancellationToken.None);

            byte[] jsonBytes = await File.ReadAllBytesAsync(Path.Combine(workingDirectory, "report.json"));
            byte[] markdownBytes = await File.ReadAllBytesAsync(Path.Combine(workingDirectory, "report.md"));

            jsonBytes.Should().StartWith([(byte)'{']);
            jsonBytes.Take(3).Should().NotEqual([(byte)0xEF, (byte)0xBB, (byte)0xBF]);
            markdownBytes.Should().StartWith([(byte)'#']);
            markdownBytes.Take(3).Should().NotEqual([(byte)0xEF, (byte)0xBB, (byte)0xBF]);
            (await File.ReadAllTextAsync(Path.Combine(workingDirectory, "report.md")))
                .Should()
                .Be("# Tenant isolation");
        }
        finally
        {
            Directory.SetCurrentDirectory(priorDirectory);

            if (Directory.Exists(workingDirectory))
                Directory.Delete(workingDirectory, recursive: true);
        }
    }
}
