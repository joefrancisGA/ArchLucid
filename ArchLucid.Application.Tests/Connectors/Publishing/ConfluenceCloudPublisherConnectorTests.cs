using ArchLucid.Application.Connectors.Publishing;
using ArchLucid.Core.Connectors.Publishing;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Integrations.Itsm;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Connectors.Publishing;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConfluenceCloudPublisherConnectorTests
{
    private sealed class ThrowOnSendHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("HTTP should not be invoked for this scenario.");
        }
    }

    private sealed class QueueHandler : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> _responses = new();

        public void Enqueue(HttpResponseMessage response) => _responses.Enqueue(response);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(_responses.Dequeue());
        }
    }

    private static PublishRequest SampleRequest()
    {
        Guid z = Guid.Empty;

        return new PublishRequest(z, z, z, z, z, "1.0.0", "ok", "hello world", "ArchLucid page", null);
    }

    private static Mock<IConfluencePublishingHttpAuthenticator> AuthenticatorReturningBasic()
    {
        Mock<IConfluencePublishingHttpAuthenticator> authenticator = new();
        authenticator
            .Setup(a => a.TryCreateAuthorizationHeaderAsync(It.IsAny<ConfluencePublishingOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", "dGVzdA=="));

        return authenticator;
    }

    [Fact]
    public async Task PublishAsync_when_disabled_skips_http_and_returns_configuration_error()
    {
        ThrowOnSendHandler handler = new();
        using HttpClient http = new(handler);
        Mock<IOptionsMonitor<ConfluencePublishingOptions>> monitor = new();
        monitor.Setup(m => m.CurrentValue).Returns(new ConfluencePublishingOptions { Enabled = false, SpaceKey = "S" });
        ConfluenceCloudPublisherConnector sut =
            new(http, monitor.Object, AuthenticatorReturningBasic().Object, NullLogger<ConfluenceCloudPublisherConnector>.Instance);

        PublishOutcome outcome = await sut.PublishDocumentAsync(SampleRequest(), CancellationToken.None);

        outcome.Succeeded.Should().BeFalse();
        outcome.FailureReason.Should().Be(ConfluencePublishFailureReason.BadResponse);
        outcome.ErrorMessage.Should().Contain("disabled");
    }

    [Fact]
    public async Task PublishAsync_when_enabled_but_space_missing_skips_http()
    {
        ThrowOnSendHandler handler = new();
        using HttpClient http = new(handler);
        Mock<IOptionsMonitor<ConfluencePublishingOptions>> monitor = new();
        monitor
            .Setup(m => m.CurrentValue)
            .Returns(new ConfluencePublishingOptions { Enabled = true, SpaceKey = "   " });
        ConfluenceCloudPublisherConnector sut =
            new(http, monitor.Object, AuthenticatorReturningBasic().Object, NullLogger<ConfluenceCloudPublisherConnector>.Instance);

        PublishOutcome outcome = await sut.PublishDocumentAsync(SampleRequest(), CancellationToken.None);

        outcome.Succeeded.Should().BeFalse();
        outcome.FailureReason.Should().Be(ConfluencePublishFailureReason.BadResponse);
        outcome.ErrorMessage.Should().Contain("space key");
    }

    [Fact]
    public async Task PublishAsync_when_api_returns_429_maps_to_rate_limited()
    {
        QueueHandler handler = new();
        handler.Enqueue(new HttpResponseMessage(System.Net.HttpStatusCode.TooManyRequests));
        using HttpClient http = new(handler);
        Mock<IOptionsMonitor<ConfluencePublishingOptions>> monitor = new();
        ConfluencePublishingOptions options = new()
        {
            Enabled = true,
            SpaceKey = "DOC",
            CloudBaseUrl = "https://example.atlassian.net"
        };
        monitor.Setup(m => m.CurrentValue).Returns(options);
        Mock<IConfluencePublishingHttpAuthenticator> authenticator = AuthenticatorReturningBasic();
        ConfluenceCloudPublisherConnector sut =
            new(http, monitor.Object, authenticator.Object, NullLogger<ConfluenceCloudPublisherConnector>.Instance);

        PublishOutcome outcome = await sut.PublishDocumentAsync(SampleRequest(), CancellationToken.None);

        outcome.Succeeded.Should().BeFalse();
        outcome.FailureReason.Should().Be(ConfluencePublishFailureReason.RateLimited);
        authenticator.Verify(a => a.TryCreateAuthorizationHeaderAsync(options, It.IsAny<CancellationToken>()), Times.Once);
        monitor.VerifyGet(m => m.CurrentValue, Times.Once);
    }
}
