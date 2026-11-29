using System.IO.Compression;
using System.Net;
using System.Text;

using ArchLucid.Application.Analysis;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Analysis;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class TerraformGitHubPrServiceTests
{
    [Fact]
    public async Task CreatePrAsync_malformed_archive_leaves_no_GitHub_branch()
    {
        using RecordingHandler handler = new();
        using HttpClient client = new(handler);
        TerraformGitHubPrService service = BuildService(client);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => service.CreatePrAsync(Guid.NewGuid(), "not a ZIP archive"u8.ToArray()));

        Assert.Empty(handler.Methods);
    }

    [Fact]
    public async Task CreatePrAsync_valid_archive_preserves_GitHub_request_order()
    {
        using RecordingHandler handler = new();
        using HttpClient client = new(handler);
        TerraformGitHubPrService service = BuildService(client);
        using MemoryStream zip = new();

        using (ZipArchive archive = new(zip, ZipArchiveMode.Create, leaveOpen: true))
        {
            using Stream entry = archive.CreateEntry("main.tf").Open();
            await entry.WriteAsync(Encoding.UTF8.GetBytes("# advisory only"));
        }

        TerraformPrCreationResult outcome = await service.CreatePrAsync(Guid.NewGuid(), zip.ToArray());

        Assert.Equal(new[] { HttpMethod.Get, HttpMethod.Post, HttpMethod.Put, HttpMethod.Post }, handler.Methods);
        Assert.Equal(42, outcome.PullRequestNumber);
    }

    private static TerraformGitHubPrService BuildService(HttpClient client)
    {
        Mock<IHttpClientFactory> factory = new();
        factory.Setup(x => x.CreateClient(TerraformGitHubPrService.HttpClientName)).Returns(client);
        Mock<IOptionsMonitor<TerraformGitHubPrOptions>> options = new();
        options.SetupGet(x => x.CurrentValue).Returns(new TerraformGitHubPrOptions
        {
            Enabled = true,
            Owner = "example",
            Repo = "advisory",
            PersonalAccessToken = "unit-test-placeholder",
        });
        return new TerraformGitHubPrService(factory.Object, options.Object, NullLogger<TerraformGitHubPrService>.Instance);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public List<HttpMethod> Methods { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Methods.Add(request.Method);
            string json = request.Method == HttpMethod.Get
                ? """{"object":{"sha":"test-base-sha"}}"""
                : """{"number":42}""";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) });
        }
    }
}
