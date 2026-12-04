namespace ArchLucid.Integrations.GitHub;

/// <summary>Configuration for GitHub Check Runs when authority run-completed events are consumed (TB-2198).</summary>
public sealed class GitHubIntegrationOptions
{
    public const string SectionName = "GitHub";

    public bool Enabled
    {
        get;
        set;
    }

    public string Owner
    {
        get;
        set;
    } = string.Empty;

    public string Repo
    {
        get;
        set;
    } = string.Empty;

    /// <summary>Bearer token (GitHub App installation token or scoped PAT) with Checks: write.</summary>
    public string AccessToken
    {
        get;
        set;
    } = string.Empty;

    /// <summary>Commit SHA for the check run (server-side fixed-PR configuration).</summary>
    public string HeadCommitSha
    {
        get;
        set;
    } = string.Empty;

    public string CheckRunName
    {
        get;
        set;
    } = "ArchLucid architecture review";

    public string? StatusTargetUrl
    {
        get;
        set;
    }
}