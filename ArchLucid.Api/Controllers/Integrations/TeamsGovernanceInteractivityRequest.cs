namespace ArchLucid.Api.Controllers.Integrations;

/// <summary>Inbound body for Teams governance card <c>HttpPOST</c> actions.</summary>
public sealed class TeamsGovernanceInteractivityRequest
{
    public string? Token
    {
        get;
        init;
    }
}