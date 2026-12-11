using System.Net;
using System.Text.Json;

using ArchLucid.Application.Runs;
using ArchLucid.Contracts.Runs;
using ArchLucid.TestSupport;

using FluentAssertions;

namespace ArchLucid.Api.Tests.Contracts;

/// <summary>
///     TB-283 / assessment #9: live buyer-summary JSON must stay on the proof surface (#34).
/// </summary>
[Trait("Category", "Integration")]
[Trait("Suite", "Core")]
[Trait("Category", "Slow")]
public sealed class BuyerSummaryProofSurfaceIntegrationTests
{
    private const string SqlUnavailable =
        "SQL integration env not configured. Set "
        + TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable
        + " or "
        + TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable
        + " (see docs/BUILD.md).";

    [SkippableFact]
    public async Task Buyer_summary_200_response_has_no_forbidden_proof_wire_properties()
    {
        Skip.IfNot(Security.AuditTrailCommitIntegrityIntegrationTestsHelpers.IsSqlReachable(), SqlUnavailable);

        await using ArchLucidApiFactory factory = new();
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory);

        JsonSerializerOptions jsonOptions = IntegrationTestBase.CreateApiJsonOptions();
        FinalizedRun finalized = await HarnessArrange.FinalizedAsync(
            client,
            factory,
            jsonOptions,
            nameof(BuyerSummaryProofSurfaceIntegrationTests),
            nameof(Buyer_summary_200_response_has_no_forbidden_proof_wire_properties));

        HttpResponseMessage response = await client.GetAsync(
            $"/v1/authority/reviews/{finalized.RunGuid:D}/buyer-summary");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        string json = await response.Content.ReadAsStringAsync();
        BuyerRunDetailSummaryDto? summary =
            JsonSerializer.Deserialize<BuyerRunDetailSummaryDto>(json, jsonOptions);

        summary.Should().NotBeNull();
        BuyerProofSurfaceJsonPropertyGuard.AssertBuyerSummaryWireSafe(summary!, jsonOptions);
    }
}