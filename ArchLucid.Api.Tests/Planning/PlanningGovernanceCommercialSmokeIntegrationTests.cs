using System.Net;

using FluentAssertions;

namespace ArchLucid.Api.Tests.Planning;

/// <summary>
///     Covers authenticated Planning (<see cref="ArchLucid.Api.Controllers.Planning.GraphController" />) and Governance
///     (<see cref="ArchLucid.Api.Controllers.Governance.GovernanceController" />) commercial-tier gated routes —
///     complements <see cref="CommercialTenantTierFilterTests" /> against the default DevelopmentBypass scoped host.
/// </summary>
[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
public sealed class PlanningGovernanceCommercialSmokeIntegrationTests(ArchLucidApiFactory factory) : IClassFixture<ArchLucidApiFactory>
{
    [SkippableFact]
    public async Task Get_graph_run_returns_404_when_no_snapshot_exists()
    {
        HttpClient client = factory.CreateClient();
        IntegrationTestBase.WireDefaultSqlIntegrationScopeHeaders(client);

        Guid fakeRunId = HarnessWellKnownGuids.UnknownRunForStoredEvidenceFiles;

        using HttpResponseMessage response =
            await client.GetAsync($"/v1/evidence-graph/reviews/{fakeRunId:D}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync()).Should().NotBeNullOrWhiteSpace();
    }

    [SkippableFact]
    public async Task Get_governance_dashboard_returns_200_when_tenant_meets_standard_tier()
    {
        HttpClient client = factory.CreateClient();
        IntegrationTestBase.WireDefaultSqlIntegrationScopeHeaders(client);

        using HttpResponseMessage response =
            await client.GetAsync("/v1/governance/dashboard");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Contain("json");
    }
}
