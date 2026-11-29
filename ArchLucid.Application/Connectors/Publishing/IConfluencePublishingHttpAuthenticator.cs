using System.Net.Http.Headers;

using ArchLucid.Core.Configuration;

namespace ArchLucid.Application.Connectors.Publishing;

/// <summary>Resolves outbound Authorization headers for Confluence Cloud publish calls (TB-600).</summary>
public interface IConfluencePublishingHttpAuthenticator
{
    Task<AuthenticationHeaderValue?> TryCreateAuthorizationHeaderAsync(
        ConfluencePublishingOptions options,
        CancellationToken cancellationToken);
}
