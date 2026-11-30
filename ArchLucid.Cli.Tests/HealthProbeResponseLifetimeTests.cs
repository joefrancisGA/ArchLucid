using System.Net;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class HealthProbeResponseLifetimeTests
{
    [Fact]
    public async Task CheckHealthAsync_disposes_response_content()
    {
        TrackingContent content = new("live");
        using DelegateHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        using HttpClient http = new(handler) { BaseAddress = new Uri("http://stub.local") };
        ArchLucidApiClient client = new(http);

        Assert.True(await client.CheckHealthAsync());
        Assert.True(content.Disposed);
    }

    [Fact]
    public async Task GetHealthProbeAsync_returns_status_and_body_before_disposing()
    {
        TrackingContent content = new("not ready");
        using DelegateHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
        {
            Content = content,
        });
        using HttpClient http = new(handler) { BaseAddress = new Uri("http://stub.local") };
        ArchLucidApiClient client = new(http);

        Assert.Equal((503, "not ready"), await client.GetHealthProbeAsync("health/ready"));
        Assert.True(content.Disposed);
    }

    [Fact]
    public async Task GetBoundedUtf8BodyAsync_preserves_bounded_preview_and_disposal()
    {
        TrackingContent content = new("abcdef");
        using DelegateHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        using HttpClient http = new(handler) { BaseAddress = new Uri("http://stub.local") };
        ArchLucidApiClient client = new(http);

        Assert.Equal((200, "abc", true), await client.GetBoundedUtf8BodyAsync("/version", maxBytes: 3));
        Assert.True(content.Disposed);
    }

    private sealed class TrackingContent(string payload) : StringContent(payload)
    {
        public bool Disposed { get; private set; }

        protected override void Dispose(bool disposing)
        {
            Disposed |= disposing;
            base.Dispose(disposing);
        }
    }

    private sealed class DelegateHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(responseFactory(request));
    }
}
