using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Integrations.GitHub;

public sealed class GitHubCheckRunPublisherFactory(
    IHttpClientFactory httpClientFactory,
    IOptions<GitHubIntegrationOptions> options,
    ILogger<GitHubCheckRunPublisher> logger) : IGitHubCheckRunPublisherFactory
{
    private readonly IHttpClientFactory _httpClientFactory =
        httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));

    private readonly IOptions<GitHubIntegrationOptions> _options =
        options ?? throw new ArgumentNullException(nameof(options));

    private readonly ILogger<GitHubCheckRunPublisher> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    public IGitHubCheckRunPublisher Create()
    {
        HttpClient client = _httpClientFactory.CreateClient(GitHubCheckRunPublisher.HttpClientName);
        return new GitHubCheckRunPublisher(client, _options, _logger);
    }
}