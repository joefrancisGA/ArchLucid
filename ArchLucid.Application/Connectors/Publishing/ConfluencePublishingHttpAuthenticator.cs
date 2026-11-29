using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Application.Integrations.Itsm.OAuth;
using ArchLucid.Application.Integrations.Itsm.Outbound;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Integrations.Itsm;

namespace ArchLucid.Application.Connectors.Publishing;

/// <inheritdoc cref="IConfluencePublishingHttpAuthenticator" />
public sealed class ConfluencePublishingHttpAuthenticator(
    IItsmConnectorOAuthTokenExchanger tokenExchanger,
    ItsmConnectorOAuthAccessTokenCache tokenCache) : IConfluencePublishingHttpAuthenticator
{
    private const string DeploymentCacheKey = "confluence:publishing:deployment";

    private readonly IItsmConnectorOAuthTokenExchanger _tokenExchanger =
        tokenExchanger ?? throw new ArgumentNullException(nameof(tokenExchanger));

    private readonly ItsmConnectorOAuthAccessTokenCache _tokenCache =
        tokenCache ?? throw new ArgumentNullException(nameof(tokenCache));

    public async Task<AuthenticationHeaderValue?> TryCreateAuthorizationHeaderAsync(
        ConfluencePublishingOptions options,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.AuthMode is ItsmConnectorAuthMode.BasicApiToken)
        {
            if (string.IsNullOrWhiteSpace(options.ServiceAccountEmail) || string.IsNullOrWhiteSpace(options.ApiToken))
                return null;

            return ItsmOutboundHttpAuthorizationHeaders.CreateBasic(options.ServiceAccountEmail, options.ApiToken);
        }

        if (string.IsNullOrWhiteSpace(options.OAuthClientId) || string.IsNullOrWhiteSpace(options.OAuthClientSecret))
            return null;

        if (options.AuthMode is ItsmConnectorAuthMode.OAuth2RefreshToken
            && string.IsNullOrWhiteSpace(options.OAuthRefreshToken))
        {
            return null;
        }

        string cloudBaseUrl = options.CloudBaseUrl.Trim().TrimEnd('/');

        if (cloudBaseUrl.Length is 0)
            return null;

        // Reuse only for the exact OAuth configuration used by this publish. Keep a single cache slot.
        string configurationFingerprint = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            cloudBaseUrl,
            options.AuthMode,
            options.OAuthClientId,
            options.OAuthClientSecret,
            options.OAuthRefreshToken,
        })));

        if (_tokenCache.TryGet(DeploymentCacheKey, out string cachedAccessToken, configurationFingerprint))
            return ItsmOutboundHttpAuthorizationHeaders.CreateBearer(cachedAccessToken);

        ItsmConnectorOAuthTokenExchangeResult? exchanged = await _tokenExchanger.TryExchangeAsync(
            TenantItsmConnectorProvider.Jira,
            options.AuthMode,
            cloudBaseUrl,
            options.OAuthClientId,
            options.OAuthClientSecret,
            options.OAuthRefreshToken,
            cancellationToken).ConfigureAwait(false);

        if (exchanged is null || string.IsNullOrWhiteSpace(exchanged.AccessToken))
            return null;

        _tokenCache.Set(DeploymentCacheKey, exchanged.AccessToken, exchanged.ExpiresAtUtc, configurationFingerprint);

        return ItsmOutboundHttpAuthorizationHeaders.CreateBearer(exchanged.AccessToken);
    }
}
