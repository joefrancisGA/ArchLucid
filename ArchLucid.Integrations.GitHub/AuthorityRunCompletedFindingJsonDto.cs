namespace ArchLucid.Integrations.GitHub;

internal sealed class AuthorityRunCompletedFindingJsonDto
{
    public string FindingId { get; init; } = "";

    public string DeepLinkUrl { get; init; } = "";

    public string? Severity { get; init; }
}