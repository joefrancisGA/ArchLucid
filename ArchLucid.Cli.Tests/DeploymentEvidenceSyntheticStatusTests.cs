using System.Net;

using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class DeploymentEvidenceSyntheticStatusTests
{
    [Theory]
    [InlineData(200)]
    [InlineData(503)]
    [InlineData(0)]
    public async Task RunOnceAsync_reuses_the_version_status_for_default_synthetic_path(int status)
    {
        using ProbeHandler handler = new(status);
        using HttpClient http = new(handler, disposeHandler: false) { BaseAddress = new Uri("http://localhost/") };
        DeploymentEvidenceProbeBundle bundle = await DeploymentEvidenceProbeRunner.RunOnceAsync(
            http, "http://localhost", "/version", false, null, null, CancellationToken.None);

        DeploymentEvidenceProbeResult version = Assert.Single(bundle.Probes, p => p.Name == "GET /version");
        DeploymentEvidenceProbeResult synthetic = Assert.Single(bundle.Probes, p => p.Name == "GET /version (synthetic)");
        Assert.Equal(status, version.StatusCode);
        Assert.Equal(version.StatusCode, synthetic.StatusCode);
        Assert.Equal(version.Passed, synthetic.Passed);
        Assert.Equal(status == 200, bundle.AllRequiredPassed);
        Assert.Equal(1, handler.VersionRequests);
    }

    private sealed class ProbeHandler(int status) : HttpMessageHandler
    {
        public int VersionRequests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string? path = request.RequestUri?.AbsolutePath;
            if (path == "/version")
            {
                VersionRequests++;
                if (status == 0)
                    return Task.FromException<HttpResponseMessage>(new HttpRequestException("No response."));

                return Task.FromResult(new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent("{}") });
            }

            string body = path switch
            {
                "/health/live" => "{}",
                "/health/ready" => """{"status":"Healthy"}""",
                "/openapi/v1.json" => """{"info":{"title":"ArchLucid"}}""",
                _ => throw new InvalidOperationException("Unexpected probe path."),
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
        }
    }
}
