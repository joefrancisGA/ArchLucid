using System.Net.Http.Headers;

using ArchLucid.Application.Connectors.Publishing;
using ArchLucid.Application.Integrations.Itsm.OAuth;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Integrations.Itsm;
using ArchLucid.Core.Persistence.ApplicationPorts.Integrations;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Connectors.Publishing;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConfluencePublishingHttpAuthenticatorTests
{
    [Fact]
    public async Task TryCreateAuthorizationHeaderAsync_basic_mode_returns_basic_header()
    {
        ConfluencePublishingOptions options = new()
        {
            AuthMode = ItsmConnectorAuthMode.BasicApiToken,
            ServiceAccountEmail = "bot@example.com",
            ApiToken = "secret-token"
        };

        ConfluencePublishingHttpAuthenticator sut = new(
            Mock.Of<IItsmConnectorOAuthTokenExchanger>(),
            new ItsmConnectorOAuthAccessTokenCache());

        AuthenticationHeaderValue? header =
            await sut.TryCreateAuthorizationHeaderAsync(options, CancellationToken.None);

        header.Should().NotBeNull();
        header!.Scheme.Should().Be("Basic");
    }

    [Fact]
    public async Task TryCreateAuthorizationHeaderAsync_oauth_refresh_uses_exchanger_and_caches()
    {
        ConfluencePublishingOptions options = new()
        {
            CloudBaseUrl = "https://example.atlassian.net",
            AuthMode = ItsmConnectorAuthMode.OAuth2RefreshToken,
            OAuthClientId = "client",
            OAuthClientSecret = "secret",
            OAuthRefreshToken = "refresh"
        };

        Mock<IItsmConnectorOAuthTokenExchanger> exchanger = new();
        exchanger
            .Setup(e => e.TryExchangeAsync(
                TenantItsmConnectorProvider.Jira,
                ItsmConnectorAuthMode.OAuth2RefreshToken,
                "https://example.atlassian.net",
                "client",
                "secret",
                "refresh",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ItsmConnectorOAuthTokenExchangeResult
            {
                AccessToken = "access-1",
                ExpiresAtUtc = TimeProvider.System.GetUtcNow().AddMinutes(30)
            });

        ItsmConnectorOAuthAccessTokenCache cache = new();
        ConfluencePublishingHttpAuthenticator sut = new(exchanger.Object, cache);

        AuthenticationHeaderValue? first =
            await sut.TryCreateAuthorizationHeaderAsync(options, CancellationToken.None);

        AuthenticationHeaderValue? second =
            await sut.TryCreateAuthorizationHeaderAsync(options, CancellationToken.None);

        first!.Scheme.Should().Be("Bearer");
        second!.Parameter.Should().Be("access-1");
        exchanger.Verify(
            e => e.TryExchangeAsync(
                TenantItsmConnectorProvider.Jira,
                ItsmConnectorAuthMode.OAuth2RefreshToken,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData("destination")]
    [InlineData("client")]
    [InlineData("secret")]
    [InlineData("refresh")]
    public async Task Changed_publishing_configuration_does_not_reuse_previous_bearer(string changedField)
    {
        ConfluencePublishingOptions initial = new()
        {
            CloudBaseUrl = "https://before.example.com",
            AuthMode = ItsmConnectorAuthMode.OAuth2RefreshToken,
            OAuthClientId = "before-client",
            OAuthClientSecret = "before-secret",
            OAuthRefreshToken = "before-refresh",
        };
        ConfluencePublishingOptions updated = new()
        {
            CloudBaseUrl = changedField == "destination" ? "https://after.example.com" : initial.CloudBaseUrl,
            AuthMode = initial.AuthMode,
            OAuthClientId = changedField == "client" ? "after-client" : initial.OAuthClientId,
            OAuthClientSecret = changedField == "secret" ? "after-secret" : initial.OAuthClientSecret,
            OAuthRefreshToken = changedField == "refresh" ? "after-refresh" : initial.OAuthRefreshToken,
        };
        Mock<IItsmConnectorOAuthTokenExchanger> exchanger = new(MockBehavior.Strict);
        SetupExchange(initial, "initial-token");
        SetupExchange(updated, "updated-token");
        ConfluencePublishingHttpAuthenticator sut = new(exchanger.Object, new ItsmConnectorOAuthAccessTokenCache());

        Assert.Equal("initial-token", (await sut.TryCreateAuthorizationHeaderAsync(initial, default))?.Parameter);
        Assert.Equal("updated-token", (await sut.TryCreateAuthorizationHeaderAsync(updated, default))?.Parameter);
        Assert.Equal("updated-token", (await sut.TryCreateAuthorizationHeaderAsync(updated, default))?.Parameter);
        Assert.Equal(2, exchanger.Invocations.Count);

        void SetupExchange(ConfluencePublishingOptions options, string token) => exchanger.Setup(e => e.TryExchangeAsync(
            TenantItsmConnectorProvider.Jira, options.AuthMode, options.CloudBaseUrl, options.OAuthClientId,
            options.OAuthClientSecret, options.OAuthRefreshToken, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ItsmConnectorOAuthTokenExchangeResult
            {
                AccessToken = token,
                ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(30),
            });
    }
}
