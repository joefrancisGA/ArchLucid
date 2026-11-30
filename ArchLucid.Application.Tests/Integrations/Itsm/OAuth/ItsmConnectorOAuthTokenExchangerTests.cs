using System.Net;
using System.Net.Http.Json;

using ArchLucid.Application.Integrations.Itsm.OAuth;
using ArchLucid.Core.Integrations.Itsm;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

namespace ArchLucid.Application.Tests.Integrations.Itsm.OAuth;

[Trait("Category", "Unit")]
public sealed class ItsmConnectorOAuthTokenExchangerTests
{
    [Fact]
    public async Task TryExchangeAsync_ServiceNow_client_credentials_returns_bearer_token()
    {
        StubHandler handler = new(static (_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new { access_token = "snow-access", expires_in = 3600 })
        });

        ItsmConnectorOAuthTokenExchanger sut = new(new HttpClient(handler), NullLogger<ItsmConnectorOAuthTokenExchanger>.Instance);

        ItsmConnectorOAuthTokenExchangeResult? result = await sut.TryExchangeAsync(
            TenantItsmConnectorProvider.ServiceNow,
            ItsmConnectorAuthMode.OAuth2ClientCredentials,
            "https://tenant.service-now.com",
            "client-id",
            "client-secret",
            oauthRefreshToken: null,
            CancellationToken.None);

        result.Should().NotBeNull();
        result!.AccessToken.Should().Be("snow-access");
        handler.LastRequestUri.Should().Be("https://tenant.service-now.com/oauth_token.do");
    }

    [Fact]
    public async Task TryExchangeAuthorizationCodeAsync_atlassian_returns_refresh_token()
    {
        StubHandler handler = new(static (_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new { access_token = "atl-access", expires_in = 3600, refresh_token = "atl-refresh" })
        });

        ItsmConnectorOAuthTokenExchanger sut = new(new HttpClient(handler), NullLogger<ItsmConnectorOAuthTokenExchanger>.Instance);

        ItsmConnectorOAuthTokenExchangeResult? result = await sut.TryExchangeAuthorizationCodeAsync(
            "client-id",
            "client-secret",
            "auth-code",
            "https://app.example.com/callback",
            "verifier",
            CancellationToken.None);

        result.Should().NotBeNull();
        result!.AccessToken.Should().Be("atl-access");
        result.RefreshToken.Should().Be("atl-refresh");
        handler.LastRequestUri.Should().Be("https://auth.atlassian.com/oauth/token");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Caller_cancellation_during_send_propagates(bool exchangeAuthorizationCode)
    {
        using CancellationTokenSource caller = new();
        using HttpClient client = new(new StubHandler((_, token) =>
        {
            caller.Cancel();
            token.ThrowIfCancellationRequested();
            throw new InvalidOperationException("Expected cancellation to reach the transport.");
        }));
        ItsmConnectorOAuthTokenExchanger sut = new(client, NullLogger<ItsmConnectorOAuthTokenExchanger>.Instance);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            ExchangeForTestAsync(sut, exchangeAuthorizationCode, caller.Token));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Independent_transport_failure_is_still_reported_as_no_token(
        bool exchangeAuthorizationCode,
        bool independentCancellation)
    {
        using HttpClient client = new(new StubHandler((_, _) =>
        {
            if (independentCancellation)
                throw new TaskCanceledException("Simulated transport timeout.");

            throw new HttpRequestException("Simulated transport failure.");
        }));
        ItsmConnectorOAuthTokenExchanger sut = new(client, NullLogger<ItsmConnectorOAuthTokenExchanger>.Instance);

        (await ExchangeForTestAsync(sut, exchangeAuthorizationCode, CancellationToken.None)).Should().BeNull();
    }

    private static Task<ItsmConnectorOAuthTokenExchangeResult?> ExchangeForTestAsync(
        ItsmConnectorOAuthTokenExchanger sut,
        bool exchangeAuthorizationCode,
        CancellationToken cancellationToken) =>
        exchangeAuthorizationCode
            ? sut.TryExchangeAuthorizationCodeAsync(
                "client-id", "client-secret", "auth-code", "https://app.example.test/callback", "verifier", cancellationToken)
            : sut.TryExchangeAsync(
                TenantItsmConnectorProvider.ServiceNow,
                ItsmConnectorAuthMode.OAuth2ClientCredentials,
                "https://tenant.example.test",
                "client-id",
                "client-secret",
                oauthRefreshToken: null,
                cancellationToken);

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> _handler;

        public StubHandler(Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> handler) =>
            _handler = handler ?? throw new ArgumentNullException(nameof(handler));

        public Uri? LastRequestUri
        {
            get;
            private set;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequestUri = request.RequestUri;

            return Task.FromResult(_handler(request, cancellationToken));
        }
    }
}
