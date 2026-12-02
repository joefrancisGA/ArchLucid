using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class CloudResourceEvidenceHubResponseDeserializationTests
{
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
            JsonSerializer.Deserialize<CloudResourceEvidenceHubResponse>(json, ContractJson.CamelCaseCompact);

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
            JsonSerializer.Deserialize<CloudResourceEvidenceHubResponse>(json, ContractJson.CamelCaseCompact);

        response.Should().NotBeNull();
        response!.OperationalSecurityFindings.Should().NotBeNull();
        response.ArchitectureReviewFindings.Should().NotBeNull();
        response.RemediationInstances.Should().NotBeNull();
        response.AuditLineageLink.Should().NotBeNull();
    }

    [Fact]
    public void Deserialize_populated_finding_streams_keeps_items_and_pagination_with_their_source()
    {
        const string json = """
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

        CloudResourceEvidenceHubResponse response =
            JsonSerializer.Deserialize<CloudResourceEvidenceHubResponse>(json, ContractJson.CamelCaseCompact)!;

        response.OperationalSecurityFindings.Should().BeEquivalentTo(new
        {
            StreamKind = CloudResourceEvidenceFindingStreamKinds.OperationalSecurity,
            Page = 2,
            TotalCount = 3,
            HasMore = true
        });
        response.OperationalSecurityFindings.Items.Should().ContainSingle().Which.Id.Should().Be("operational-2");
        response.ArchitectureReviewFindings.Should().BeEquivalentTo(new
        {
            StreamKind = CloudResourceEvidenceFindingStreamKinds.ArchitectureReview,
            Page = 1,
            TotalCount = 1,
            HasMore = false
        });
        response.ArchitectureReviewFindings.Items.Should().ContainSingle().Which.Id.Should().Be("review-1");
    }
}
