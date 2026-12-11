using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class CloudResourceEvidenceHubResponseDeserializationTests
{
    private const string PopulatedStreamsJson = """
        {
          "operationalSecurityFindings": {
            "streamKind": "OperationalSecurity", "page": 2, "pageSize": 1, "totalCount": 3, "hasMore": true,
            "items": [{ "id": "operational-2", "streamKind": "OperationalSecurity" }]
          },
          "architectureReviewFindings": {
            "streamKind": "ArchitectureReview", "page": 1, "pageSize": 1, "totalCount": 1, "hasMore": false,
            "items": [{ "id": "review-1", "streamKind": "ArchitectureReview" }]
          }
        }
        """;

    [Fact]
    public void Deserialize_null_hub_list_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "rbacAssignments": null,
              "networkRelationships": null,
              "recentChanges": null,
              "evidencePointers": null
            }
            """;

        CloudResourceEvidenceHubResponse? response =
            JsonSerializer.Deserialize<CloudResourceEvidenceHubResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.RbacAssignments.Should().NotBeNull().And.BeEmpty();
        response.NetworkRelationships.Should().NotBeNull().And.BeEmpty();
        response.RecentChanges.Should().NotBeNull().And.BeEmpty();
        response.EvidencePointers.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_hub_nested_sections_yields_non_null_defaults()
    {
        const string json = """
            {
              "operationalSecurityFindings": null,
              "architectureReviewFindings": null,
              "remediationInstances": null,
              "auditLineageLink": null
            }
            """;

        CloudResourceEvidenceHubResponse? response =
            JsonSerializer.Deserialize<CloudResourceEvidenceHubResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.OperationalSecurityFindings.Should().NotBeNull();
        response.ArchitectureReviewFindings.Should().NotBeNull();
        response.RemediationInstances.Should().NotBeNull();
        response.AuditLineageLink.Should().NotBeNull();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_hub_defaults()
    {
        const string json = "{}";

        CloudResourceEvidenceHubResponse? response =
            JsonSerializer.Deserialize<CloudResourceEvidenceHubResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        // Omitted properties never call setters, so field initializers remain.
        response!.CloudResourceId.Should().Be(Guid.Empty);
        response.ExternalResourceId.Should().BeEmpty();
        response.ResourceType.Should().BeNull();
        response.CurrentConfiguration.Should().BeNull();
        response.AiWorkloadExposure.Should().BeNull();
        response.TerraformAddress.Should().BeNull();
        response.TerraformGenerationMethod.Should().BeNull();
        response.DiagramCorrespondence.Should().BeNull();
        response.OperationalSecurityFindings.Should().NotBeNull();
        response.ArchitectureReviewFindings.Should().NotBeNull();
        response.RemediationInstances.Should().NotBeNull();
        response.RbacAssignments.Should().NotBeNull().And.BeEmpty();
        response.NetworkRelationships.Should().NotBeNull().And.BeEmpty();
        response.RecentChanges.Should().NotBeNull().And.BeEmpty();
        response.AuditLineageLink.Should().NotBeNull();
        response.EvidencePointers.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_populated_finding_streams_keeps_items_and_pagination_with_their_source()
    {
        CloudResourceEvidenceHubResponse? response =
            JsonSerializer.Deserialize<CloudResourceEvidenceHubResponse>(PopulatedStreamsJson, ContractJson.Default);

        response.Should().NotBeNull();
        AssertPopulatedStreams(response!);
    }

    [Fact]
    public void Deserialize_round_trips_populated_finding_streams()
    {
        CloudResourceEvidenceHubResponse? response =
            JsonSerializer.Deserialize<CloudResourceEvidenceHubResponse>(PopulatedStreamsJson, ContractJson.Default);

        response.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);
        CloudResourceEvidenceHubResponse? restored =
            JsonSerializer.Deserialize<CloudResourceEvidenceHubResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedStreams(restored!);
    }

    private static void AssertPopulatedStreams(CloudResourceEvidenceHubResponse response)
    {
        response.OperationalSecurityFindings.Should().BeEquivalentTo(new
        {
            StreamKind = CloudResourceEvidenceFindingStreamKinds.OperationalSecurity,
            Page = 2,
            PageSize = 1,
            TotalCount = 3,
            HasMore = true,
        });
        response.OperationalSecurityFindings.Items.Should().ContainSingle().Which.Id.Should().Be("operational-2");
        response.ArchitectureReviewFindings.Should().BeEquivalentTo(new
        {
            StreamKind = CloudResourceEvidenceFindingStreamKinds.ArchitectureReview,
            Page = 1,
            PageSize = 1,
            TotalCount = 1,
            HasMore = false,
        });
        response.ArchitectureReviewFindings.Items.Should().ContainSingle().Which.Id.Should().Be("review-1");
    }
}
