using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureInventoryPublicIpAttachmentParentResolverTests
{
    [Fact]
    public void TryCollectParentArmId_reads_nat_gateway_and_load_balancer_frontend_parents()
    {
        const string loadBalancer =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/loadBalancers/lb";
        string frontend = loadBalancer + "/frontendIPConfigurations/public";
        const string nat =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/natGateways/egress";

        HashSet<string> parents = new(StringComparer.OrdinalIgnoreCase);

        AzureInventoryPublicIpAttachmentParentResolver.TryCollectParentArmId(
            "ipConfiguration.id", frontend, isRedacted: false, parents);
        AzureInventoryPublicIpAttachmentParentResolver.TryCollectParentArmId(
            "natGateway.id", nat, isRedacted: false, parents);

        parents.Should().BeEquivalentTo(
        [
            ArmResourceIdNormalizer.Normalize(loadBalancer),
            ArmResourceIdNormalizer.Normalize(nat),
        ]);
    }
}