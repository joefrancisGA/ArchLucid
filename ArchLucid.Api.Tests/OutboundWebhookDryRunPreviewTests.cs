using System.Net;
using System.Net.Http;
using System.Text;

using ArchLucid.Application.Integrations;
using ArchLucid.Host.Composition.Services;

using FluentAssertions;

namespace ArchLucid.Api.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class OutboundWebhookDryRunPreviewTests
{
    [Theory]
    [InlineData(1, false, true, false)]
    [InlineData(2, false, false, true)]
    [InlineData(2, true, true, true)]
    public async Task Preview_does_not_split_a_supplementary_character(
        int remainingUnits, bool appendTail, bool expectedTruncated, bool expectedEmoji)
    {
        string prefix = new('x', OutboundWebhookDryRunService.PreviewMaxChars - remainingUnits);
        const string emoji = "\U0001F642";
        string responseBody = prefix + emoji + (appendTail ? "tail" : string.Empty);
        using HttpClient http = new(new TextResponseHandler(responseBody));
        OutboundWebhookDryRunService service = new(http);

        OutboundWebhookDryRunResult result = await service.ProbeAsync(
            new Uri("https://subscriber.example.invalid/preview"),
            sharedSecret: null,
            CancellationToken.None);

        result.TransportSucceeded.Should().BeTrue();
        result.StatusCode.Should().Be(200);
        result.ResponseBodyTruncated.Should().Be(expectedTruncated);
        result.ResponseBodyPreview.Should().Be(prefix + (expectedEmoji ? emoji : string.Empty));
    }

    private sealed class TextResponseHandler(string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StreamContent(new MemoryStream(Encoding.UTF8.GetBytes(body))),
            });
    }
}
