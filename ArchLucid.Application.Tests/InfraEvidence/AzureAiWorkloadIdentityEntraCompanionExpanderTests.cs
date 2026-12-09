using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AzureAiWorkloadIdentityEntraCompanionExpanderTests
{
    private const string PrincipalId = "11111111-1111-1111-1111-111111111111";

    private const string GroupId = "22222222-2222-2222-2222-222222222222";

    [Fact]
    public void ListDirectEntraGroupNodeIds_returns_member_of_targets_for_principal_node()
    {
        string principalNode = AzureInventoryPrincipalNodeId.Format(PrincipalId);
        string groupNode = AzureInventoryPrincipalNodeId.Format(GroupId);

        IReadOnlyList<string> groups = AzureAiWorkloadIdentityEntraCompanionExpander.ListDirectEntraGroupNodeIds(
            principalNode,
            [
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = principalNode,
                    ToAzureResourceId = groupNode,
                    RelationshipType = GraphEdgeTypes.MemberOf,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                },
            ]);

        groups.Should().ContainSingle().Which.Should().Be(groupNode);
    }

    [Fact]
    public void ListDirectEntraGroupNodeIds_returns_empty_for_managed_identity_arm_without_companion()
    {
        const string managedIdentityArm =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/agent";

        IReadOnlyList<string> groups = AzureAiWorkloadIdentityEntraCompanionExpander.ListDirectEntraGroupNodeIds(
            managedIdentityArm,
            []);

        groups.Should().BeEmpty();
    }
}