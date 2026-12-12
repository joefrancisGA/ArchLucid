using System.Net.Http.Headers;

using Azure.Core;
using Azure.Identity;

using Microsoft.Extensions.Configuration;

namespace ArchLucid.Host.Composition.Startup.Modules.Agents;

/// <summary>
///     Adds an Azure AD bearer token for Cognitive Services when <c>AzureOpenAI:AuthenticationMode</c> is ManagedIdentity.
/// </summary>
internal sealed class AzureCognitiveServicesBearerTokenHandler : DelegatingHandler
{
    private static readonly string[] CognitiveServicesScopes = ["https://cognitiveservices.azure.com/.default"];

    private readonly TokenCredential _credential;
    private readonly IConfiguration _configuration;

    public AzureCognitiveServicesBearerTokenHandler(IConfiguration configuration)
        : this(configuration, new DefaultAzureCredential())
    {
    }

    internal AzureCognitiveServicesBearerTokenHandler(IConfiguration configuration, TokenCredential credential)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _credential = credential ?? throw new ArgumentNullException(nameof(credential));
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        string authenticationMode = _configuration["AzureOpenAI:AuthenticationMode"]?.Trim() ?? "ApiKey";

        if (string.Equals(authenticationMode, "ManagedIdentity", StringComparison.OrdinalIgnoreCase))
        {
            AccessToken token = await _credential
                .GetTokenAsync(new TokenRequestContext(CognitiveServicesScopes), cancellationToken)
                .ConfigureAwait(false);

            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        }

        return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }
}