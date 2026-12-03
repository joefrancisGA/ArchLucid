using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using ArchLucid.Contracts.Abstractions.Integrations;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Integrations.GitHub;

public sealed class GitHubCheckRunPublisher(
    HttpClient httpClient,
    IOptions<GitHubIntegrationOptions> options,
    ILogger<GitHubCheckRunPublisher> logger) : IGitHubCheckRunPublisher
{
    public const string HttpClientName = nameof(GitHubCheckRunPublisher);

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, };

    private readonly HttpClient _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));

    private readonly IOptions<GitHubIntegrationOptions> _options =
        options ?? throw new ArgumentNullException(nameof(options));

    private readonly ILogger<GitHubCheckRunPublisher> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    public async Task PublishAuthorityRunCompletedAsync(
        GitHubAuthorityRunCheckRunRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        GitHubIntegrationOptions o = _options.Value;

        if (string.IsNullOrWhiteSpace(o.Owner)
            || string.IsNullOrWhiteSpace(o.Repo)
            || string.IsNullOrWhiteSpace(o.AccessToken)
            || string.IsNullOrWhiteSpace(o.HeadCommitSha))
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("GitHub check run skipped: owner, repo, token, or head SHA not configured.");
            }

            return;
        }

        string summary = GitHubAuthorityRunSummaryMarkdown.Format(
            request.RunId,
            request.ManifestId,
            request.Findings,
            o.StatusTargetUrl);

        string checkName = string.IsNullOrWhiteSpace(o.CheckRunName) ? "ArchLucid architecture review" : o.CheckRunName.Trim();

        object body = new
        {
            name = checkName,
            head_sha = o.HeadCommitSha.Trim(),
            status = "completed",
            conclusion = "success",
            output = new
            {
                title = "ArchLucid authority run completed",
                summary,
            },
        };

        string json = JsonSerializer.Serialize(body, JsonOptions);
        string path =
            $"repos/{Uri.EscapeDataString(o.Owner.Trim())}/{Uri.EscapeDataString(o.Repo.Trim())}/check-runs";

        using HttpRequestMessage message = new(HttpMethod.Post, path);
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", o.AccessToken.Trim());
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        message.Headers.TryAddWithoutValidation("X-GitHub-Api-Version", "2022-11-28");
        message.Content = new StringContent(json, Encoding.UTF8, "application/json");

        using HttpResponseMessage response =
            await _httpClient.SendAsync(message, cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            string responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            _logger.LogWarning(
                "GitHub check run failed with status {StatusCode}: {Body}",
                (int)response.StatusCode,
                responseBody);
        }
    }
}