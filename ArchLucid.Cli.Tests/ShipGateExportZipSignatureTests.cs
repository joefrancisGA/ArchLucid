using System.IO.Compression;
using System.Net;

using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ShipGateExportZipSignatureTests
{
    [Fact]
    public async Task Incomplete_signature_does_not_count_as_zip_evidence()
    {
        ShipGateExportMatrixProbeResult result = await ProbeAsync([0x50, 0x4B, 0x00, 0x00]);
        Assert.False(result.Success);
        Assert.Contains("missing ZIP magic bytes", result.Detail, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Detects_ordinary_and_empty_zip_signatures(bool withEntry)
    {
        using MemoryStream stream = new();
        using (ZipArchive archive = new(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            if (withEntry)
                archive.CreateEntry("evidence.txt");
        }

        ShipGateExportMatrixProbeResult result = await ProbeAsync(stream.ToArray());
        Assert.True(result.Success, result.Detail);
    }

    private static async Task<ShipGateExportMatrixProbeResult> ProbeAsync(byte[] responseBody)
    {
        using HttpClient http = new(new ZipResponseHandler(responseBody)) { BaseAddress = new Uri("https://example.test") };
        ShipGateExportMatrixContract contract = new()
        {
            AcceptableStatusCodes = [200],
            Probes =
            [
                new() { Id = "zip", Format = "zip", PathTemplate = "/evidence/{runId}", RequireZipMagicBytes = true },
            ],
        };

        return Assert.Single(await ShipGateExportMatrixProbe.ProbeAsync(http, "run-a", contract));
    }

    private sealed class ZipResponseHandler(byte[] body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(body) });
    }
}
