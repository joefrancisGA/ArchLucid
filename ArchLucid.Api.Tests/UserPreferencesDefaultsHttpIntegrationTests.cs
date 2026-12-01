using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using ArchLucid.Contracts.User;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Api.Tests;

[Collection("ArchLucidEnvMutation")]
[Trait("Category", "Integration")]
[Trait("Suite", "Core")]
public sealed class UserPreferencesDefaultsHttpIntegrationTests(JwtLocalSigningWebAppFactory factory)
    : IClassFixture<JwtLocalSigningWebAppFactory>
{
    private const string Route = "/v1/user/preferences";
    private static readonly JsonSerializerOptions Json = IntegrationTestBase.CreateApiJsonOptions();

    [Fact]
    public async Task Putting_cloud_scope_and_working_pins_does_not_change_another_users_implicit_defaults()
    {
        using HttpClient changed = CreateClient(Guid.NewGuid());
        using HttpClient untouched = CreateClient(Guid.NewGuid());
        AssertImplicit(await ReadAsync(changed));
        AssertImplicit(await ReadAsync(untouched));

        using HttpResponseMessage cloud = await changed.PutAsJsonAsync(Route + "/cloud-platforms",
            new SetCloudPlatformScopeRequest
            {
                Scope = new() { Azure = false, EvidenceOnly = false },
            });
        Assert.Equal(HttpStatusCode.NoContent, cloud.StatusCode);
        using HttpResponseMessage continuity = await changed.PutAsJsonAsync(Route + "/working-workspace-continuity",
            new SetWorkingWorkspaceContinuityRequest
            {
                Continuity = new()
                {
                    FavoriteReviews = [new() { RunId = "test-review", PinnedAtUtc = "2026-11-01T00:00:00Z" }],
                    RecentViewEntries = [new()
                    {
                        Href = "/working", Label = "Working", Kind = "page", VisitedAtUtc = "2026-11-01T00:00:00Z",
                    }],
                },
            });
        Assert.Equal(HttpStatusCode.NoContent, continuity.StatusCode);

        AssertImplicit(await ReadAsync(untouched));
        UserPreferencesResponse saved = await ReadAsync(changed);
        Assert.True(saved.CloudPlatformScopeIsExplicit);
        Assert.False(saved.CloudPlatformScope.Azure);
        Assert.False(saved.CloudPlatformScope.EvidenceOnly);
        Assert.True(saved.WorkingWorkspaceContinuityIsExplicit);
        Assert.Equal("test-review", Assert.Single(saved.WorkingWorkspaceContinuity.FavoriteReviews).RunId);
        Assert.Equal("/working", Assert.Single(saved.WorkingWorkspaceContinuity.RecentViewEntries).Href);
    }

    private HttpClient CreateClient(Guid objectId)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", JwtLocalSigningIntegrationTestTokens.MintBearerJwt(
                factory.PrivatePemForTests,
                JwtLocalSigningWebAppFactory.JwtLocalTestIssuer,
                JwtLocalSigningWebAppFactory.JwtLocalTestAudience,
                "Shared display name",
                [ArchLucidRoles.Operator],
                ScopeIds.DefaultTenant,
                ScopeIds.DefaultWorkspace,
                ScopeIds.DefaultProject,
                objectId));
        return client;
    }

    private static async Task<UserPreferencesResponse> ReadAsync(HttpClient client)
    {
        using HttpResponseMessage response = await client.GetAsync(Route);
        return await response.ReadJsonForTestAsync<UserPreferencesResponse>(Json);
    }

    private static void AssertImplicit(UserPreferencesResponse preferences)
    {
        Assert.False(preferences.CloudPlatformScopeIsExplicit);
        Assert.True(preferences.CloudPlatformScope.Azure);
        Assert.True(preferences.CloudPlatformScope.Aws);
        Assert.True(preferences.CloudPlatformScope.Gcp);
        Assert.True(preferences.CloudPlatformScope.EvidenceOnly);
        Assert.False(preferences.WorkingWorkspaceContinuityIsExplicit);
        Assert.Empty(preferences.WorkingWorkspaceContinuity.FavoriteReviews);
        Assert.Empty(preferences.WorkingWorkspaceContinuity.RecentViewEntries);
    }
}
