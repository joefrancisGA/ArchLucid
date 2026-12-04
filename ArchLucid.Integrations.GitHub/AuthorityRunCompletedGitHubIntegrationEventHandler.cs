using System.Text.Json;

using ArchLucid.Contracts.Abstractions.Integrations;
using ArchLucid.Core.Integration;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Integrations.GitHub;

public sealed class AuthorityRunCompletedGitHubIntegrationEventHandler(
    IGitHubCheckRunPublisherFactory publisherFactory,
    IOptions<GitHubIntegrationOptions> options,
    ILogger<AuthorityRunCompletedGitHubIntegrationEventHandler> logger) : IIntegrationEventHandler
{
    private readonly IGitHubCheckRunPublisherFactory _publisherFactory =
        publisherFactory ?? throw new ArgumentNullException(nameof(publisherFactory));

    private readonly IOptions<GitHubIntegrationOptions> _options =
        options ?? throw new ArgumentNullException(nameof(options));

    private readonly ILogger<AuthorityRunCompletedGitHubIntegrationEventHandler> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    public string EventType => IntegrationEventTypes.AuthorityRunCompletedV1;

    public async Task HandleAsync(ReadOnlyMemory<byte> utf8JsonPayload, CancellationToken cancellationToken)
    {
        if (!_options.Value.Enabled)
        {
            return;
        }

        AuthorityRunCompletedPayload? payload;

        try
        {
            payload = JsonSerializer.Deserialize<AuthorityRunCompletedPayload>(
                utf8JsonPayload.Span,
                AuthorityRunCompletedGitHubPayloadJson.Options);
        }
        catch (JsonException ex)
        {
            throw new FormatException("Authority run completed payload was not valid JSON.", ex);
        }

        if (payload is null)
        {
            throw new FormatException("Authority run completed payload deserialized to null.");
        }

        IReadOnlyList<AuthorityRunCompletedFindingLink> links = MapFindingLinks(payload.Findings);

        GitHubAuthorityRunCheckRunRequest request = new(payload.RunId, payload.ManifestId, links);

        IGitHubCheckRunPublisher publisher = _publisherFactory.Create();

        await publisher.PublishAuthorityRunCompletedAsync(request, cancellationToken).ConfigureAwait(false);
    }

    private static IReadOnlyList<AuthorityRunCompletedFindingLink> MapFindingLinks(
        IReadOnlyList<AuthorityRunCompletedFindingJsonDto>? rows)
    {
        if (rows is null || rows.Count == 0)
        {
            return [];
        }

        List<AuthorityRunCompletedFindingLink> links = new(capacity: rows.Count);

        foreach (AuthorityRunCompletedFindingJsonDto row in rows)
        {
            if (row is null)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(row.FindingId) || string.IsNullOrWhiteSpace(row.DeepLinkUrl))
            {
                continue;
            }

            links.Add(new AuthorityRunCompletedFindingLink(
                row.FindingId.Trim(),
                row.DeepLinkUrl.Trim(),
                string.IsNullOrWhiteSpace(row.Severity) ? null : row.Severity.Trim()));
        }

        return links;
    }

    private sealed record AuthorityRunCompletedPayload(
        int SchemaVersion,
        Guid RunId,
        Guid ManifestId,
        Guid TenantId,
        Guid WorkspaceId,
        Guid ProjectId,
        Guid? PreviousRunId,
        IReadOnlyList<AuthorityRunCompletedFindingJsonDto>? Findings);
}

internal static class AuthorityRunCompletedGitHubPayloadJson
{
    internal static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true, };
}