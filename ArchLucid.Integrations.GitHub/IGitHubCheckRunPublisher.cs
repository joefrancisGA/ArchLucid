using ArchLucid.Contracts.Abstractions.Integrations;

namespace ArchLucid.Integrations.GitHub;

public interface IGitHubCheckRunPublisher
{
    Task PublishAuthorityRunCompletedAsync(
        GitHubAuthorityRunCheckRunRequest request,
        CancellationToken cancellationToken);
}

public sealed record GitHubAuthorityRunCheckRunRequest(
    Guid RunId,
    Guid ManifestId,
    IReadOnlyList<AuthorityRunCompletedFindingLink> Findings);