using ArchLucid.Contracts.Integrations;
using ArchLucid.Core.Integration;
using ArchLucid.Core.Notifications.Teams;
using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Persistence.Tests.Data;

[Trait("Category", "Unit")]
[Trait("Suite", "Persistence")]
public sealed class InMemoryTenantTeamsIncomingWebhookConnectionRepositoryTests
{
    [Fact]
    public async Task Explicit_opt_out_survives_a_read_and_an_update_that_omits_the_selection()
    {
        InMemoryTenantTeamsIncomingWebhookConnectionRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        CancellationToken ct = CancellationToken.None;

        TeamsIncomingWebhookConnectionResponse? initial = await repository.UpsertAsync(
            tenantId, "sample-webhook-ref", null, null, ct);
        Assert.NotNull(initial);
        Assert.Equal(TeamsNotificationTriggerCatalog.All, initial.EnabledTriggers);

        TeamsIncomingWebhookConnectionResponse? optedOut = await repository.UpsertAsync(
            tenantId, "sample-webhook-ref", null, [], ct);
        Assert.NotNull(optedOut);
        Assert.Empty(optedOut.EnabledTriggers);

        await repository.UpsertAsync(tenantId, "sample-webhook-ref", "Renamed", null, ct);
        TeamsIncomingWebhookConnectionResponse? fetched = await repository.GetAsync(tenantId, ct);
        Assert.NotNull(fetched);
        Assert.Equal("Renamed", fetched.Label);
        Assert.Empty(fetched.EnabledTriggers);

        TeamsIncomingWebhookConnectionResponse? reenabled = await repository.UpsertAsync(
            tenantId, "sample-webhook-ref", "Renamed", [IntegrationEventTypes.AuthorityRunCompletedV1], ct);
        Assert.NotNull(reenabled);
        Assert.Equal(IntegrationEventTypes.AuthorityRunCompletedV1, Assert.Single(reenabled.EnabledTriggers));
    }
}
