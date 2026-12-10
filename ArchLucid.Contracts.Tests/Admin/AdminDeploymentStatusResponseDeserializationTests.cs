using System.Text.Json;

using ArchLucid.Contracts.Admin;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Admin;

[Trait("Category", "Unit")]
public sealed class AdminDeploymentStatusResponseDeserializationTests
{
    private const string PopulatedJson = """
        {
          "environment": "production",
          "releaseBuildId": "rel-2026.12.09",
          "sourceCommit": "a25db51252",
          "frontendBuildId": "fe-14",
          "apiBuildId": "api-14",
          "workerBuildId": "wk-14",
          "deploymentTimeUtc": "2026-12-09T22:00:00Z",
          "activePlatformRevision": "rev-9",
          "healthStatus": "Healthy",
          "readinessStatus": "Ready",
          "databaseMigrationVersion": "2026.12.09.1",
          "latestSmokeTestResult": "Passed",
          "lastKnownGoodBuildId": "rel-2026.12.08",
          "componentAgreement": "Match",
          "componentAgreementDetail": "frontend, api, and worker match",
          "overallStatus": "Healthy",
          "overallStatusLabel": "Healthy",
          "links": [
            {
              "kind": "runbook",
              "label": "Deploy runbook",
              "url": "https://example.invalid/runbook"
            }
          ],
          "generatedAtUtc": "2026-12-09T22:15:00+00:00"
        }
        """;

    [Fact]
    public void Deserialize_null_links_yields_empty_list_not_null()
    {
        const string json = """
            {
              "links": null
            }
            """;

        AdminDeploymentStatusResponse? result =
            JsonSerializer.Deserialize<AdminDeploymentStatusResponse>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.Links.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_uses_unknown_defaults_and_empty_links()
    {
        const string json = "{}";

        AdminDeploymentStatusResponse? result =
            JsonSerializer.Deserialize<AdminDeploymentStatusResponse>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.Environment.Should().Be(AdminDeploymentStatusValues.Unknown);
        result.ReleaseBuildId.Should().Be(AdminDeploymentStatusValues.Unknown);
        result.SourceCommit.Should().Be(AdminDeploymentStatusValues.Unknown);
        result.FrontendBuildId.Should().Be(AdminDeploymentStatusValues.Unknown);
        result.ApiBuildId.Should().Be(AdminDeploymentStatusValues.Unknown);
        result.WorkerBuildId.Should().Be(AdminDeploymentStatusValues.Unknown);
        result.DeploymentTimeUtc.Should().Be(AdminDeploymentStatusValues.Unknown);
        result.ActivePlatformRevision.Should().Be(AdminDeploymentStatusValues.Unknown);
        result.HealthStatus.Should().Be(AdminDeploymentStatusValues.Unknown);
        result.ReadinessStatus.Should().Be(AdminDeploymentStatusValues.Unknown);
        result.DatabaseMigrationVersion.Should().Be(AdminDeploymentStatusValues.Unknown);
        result.LatestSmokeTestResult.Should().Be(AdminDeploymentStatusValues.Unknown);
        result.LastKnownGoodBuildId.Should().Be(AdminDeploymentStatusValues.Unknown);
        result.ComponentAgreement.Should().Be(AdminDeploymentStatusValues.Unknown);
        result.ComponentAgreementDetail.Should().Be(AdminDeploymentStatusValues.Unknown);
        result.OverallStatus.Should().Be(AdminDeploymentStatusValues.Unknown);
        result.OverallStatusLabel.Should().Be(AdminDeploymentStatusValues.Unknown);
        result.Links.Should().NotBeNull().And.BeEmpty();
        result.GeneratedAtUtc.Should().Be(default);
    }

    [Fact]
    public void Deserialize_preserves_build_identity_status_and_link()
    {
        AdminDeploymentStatusResponse? result =
            JsonSerializer.Deserialize<AdminDeploymentStatusResponse>(PopulatedJson, ContractJson.Default);

        result.Should().NotBeNull();
        result!.Environment.Should().Be("production");
        result.ReleaseBuildId.Should().Be("rel-2026.12.09");
        result.SourceCommit.Should().Be("a25db51252");
        result.FrontendBuildId.Should().Be("fe-14");
        result.ApiBuildId.Should().Be("api-14");
        result.WorkerBuildId.Should().Be("wk-14");
        result.DeploymentTimeUtc.Should().Be("2026-12-09T22:00:00Z");
        result.HealthStatus.Should().Be("Healthy");
        result.ReadinessStatus.Should().Be("Ready");
        result.DatabaseMigrationVersion.Should().Be("2026.12.09.1");
        result.ComponentAgreement.Should().Be("Match");
        result.OverallStatus.Should().Be("Healthy");
        result.Links.Should().ContainSingle();
        result.Links[0].Kind.Should().Be("runbook");
        result.Links[0].Label.Should().Be("Deploy runbook");
        result.Links[0].Url.Should().Be("https://example.invalid/runbook");
        result.GeneratedAtUtc.Should().Be(DateTimeOffset.Parse("2026-12-09T22:15:00+00:00"));
    }

    [Fact]
    public void Deserialize_round_trips_build_identity_and_link()
    {
        AdminDeploymentStatusResponse? result =
            JsonSerializer.Deserialize<AdminDeploymentStatusResponse>(PopulatedJson, ContractJson.Default);

        result.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        AdminDeploymentStatusResponse? restored =
            JsonSerializer.Deserialize<AdminDeploymentStatusResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.Environment.Should().Be(result!.Environment);
        restored.ReleaseBuildId.Should().Be(result.ReleaseBuildId);
        restored.SourceCommit.Should().Be(result.SourceCommit);
        restored.ApiBuildId.Should().Be(result.ApiBuildId);
        restored.WorkerBuildId.Should().Be(result.WorkerBuildId);
        restored.OverallStatus.Should().Be(result.OverallStatus);
        restored.ComponentAgreementDetail.Should().Be(result.ComponentAgreementDetail);
        restored.GeneratedAtUtc.Should().Be(result.GeneratedAtUtc);
        restored.Links.Should().ContainSingle();
        restored.Links[0].Kind.Should().Be(result.Links[0].Kind);
        restored.Links[0].Label.Should().Be(result.Links[0].Label);
        restored.Links[0].Url.Should().Be(result.Links[0].Url);
    }
}
