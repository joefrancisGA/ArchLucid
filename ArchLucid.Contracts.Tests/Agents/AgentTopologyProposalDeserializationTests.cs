using System.Text.Json;

using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Manifest;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Agents;

[Trait("Category", "Unit")]
public sealed class AgentTopologyProposalDeserializationTests
{
    [Fact]
    public void Deserialize_null_collection_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "proposalId": "p1",
              "sourceAgent": 1,
              "addedServices": null,
              "addedDatastores": null,
              "addedRelationships": null,
              "requiredControls": null,
              "warnings": null
            }
            """;

        AgentTopologyProposal proposal = JsonSerializer.Deserialize<AgentTopologyProposal>(json, ContractJson.Default)!;

        proposal.AddedServices.Should().NotBeNull().And.BeEmpty();
        proposal.AddedDatastores.Should().NotBeNull().And.BeEmpty();
        proposal.AddedRelationships.Should().NotBeNull().And.BeEmpty();
        proposal.RequiredControls.Should().NotBeNull().And.BeEmpty();
        proposal.Warnings.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_agent_result_preserves_proposed_dependency_direction()
    {
        const string json = """
            {
              "agentType": "Topology",
              "proposedChanges": {
                "proposalId": "proposal-1",
                "sourceAgent": "Topology",
                "addedRelationships": [{
                  "relationshipId": "orders-to-store",
                  "sourceId": "orders-api",
                  "targetId": "orders-store",
                  "relationshipType": 3
                }],
                "requiredControls": ["verify restore"]
              }
            }
            """;

        AgentResult result = JsonSerializer.Deserialize<AgentResult>(json, ContractJson.Default)!;

        result.AgentType.Should().Be(AgentType.Topology);
        result.ProposedChanges.Should().NotBeNull();
        AgentTopologyProposal proposal = result.ProposedChanges!;
        proposal.ProposalId.Should().Be("proposal-1");
        proposal.SourceAgent.Should().Be(AgentType.Topology);
        proposal.RequiredControls.Should().Equal("verify restore");
        ManifestRelationship dependency = proposal.AddedRelationships.Should().ContainSingle().Which;
        dependency.RelationshipId.Should().Be("orders-to-store");
        dependency.SourceId.Should().Be("orders-api");
        dependency.TargetId.Should().Be("orders-store");
        dependency.RelationshipType.Should().Be(RelationshipType.WritesTo);
    }
}
