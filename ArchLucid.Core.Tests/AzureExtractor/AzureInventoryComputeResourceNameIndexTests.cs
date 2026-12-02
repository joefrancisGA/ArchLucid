using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureInventoryComputeResourceNameIndexTests
{
    private const string CanonicalId =
        "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/app1";

    [Fact]
    public void Duplicate_rows_for_one_normalized_resource_remain_a_unique_match()
    {
        Dictionary<string, List<string>> index = AzureInventoryComputeResourceNameIndex.BuildNameToArmIds(
            [BuildResource(CanonicalId), BuildResource(CanonicalId.ToUpperInvariant() + "/")]);

        AzureInventoryComputeResourceNameIndex.TryResolveUniqueComputeArmId(index, "APP1", out string armId)
            .Should().BeTrue();
        armId.Should().Be(CanonicalId);
    }

    [Fact]
    public void Matching_names_with_distinct_resources_remain_ambiguous()
    {
        Dictionary<string, List<string>> index = AzureInventoryComputeResourceNameIndex.BuildNameToArmIds(
            [BuildResource(CanonicalId), BuildResource(CanonicalId.Replace("/rg/", "/rg-other/", StringComparison.Ordinal))]);

        AzureInventoryComputeResourceNameIndex.TryResolveUniqueComputeArmId(index, "app1", out _)
            .Should().BeFalse();
    }

    [Fact]
    public void Missing_resource_id_is_not_a_unique_match()
    {
        Dictionary<string, List<string>> index = AzureInventoryComputeResourceNameIndex.BuildNameToArmIds([BuildResource("")]);

        AzureInventoryComputeResourceNameIndex.TryResolveUniqueComputeArmId(index, "app1", out string armId)
            .Should().BeFalse();
        armId.Should().BeEmpty();
    }

    [Fact]
    public void Unnamed_managed_identity_resolves_by_arm_tail_without_joining_unrelated_types()
    {
        const string identityId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.managedidentity/userassignedidentities/import-worker";
        AzureExtractorExtendedResourceRow identity = new()
        {
            AzureResourceId = identityId,
            ResourceType = "Microsoft.ManagedIdentity/userAssignedIdentities",
        };
        AzureExtractorExtendedResourceRow unrelated = new()
        {
            AzureResourceId = "/subscriptions/sub/resourcegroups/rg/providers/microsoft.storage/storageaccounts/import-worker",
            Name = "import-worker",
            ResourceType = "Microsoft.Storage/storageAccounts",
        };

        Dictionary<string, List<string>> index = AzureInventoryComputeResourceNameIndex.BuildNameToArmIds(
            [identity, unrelated]);

        AzureInventoryComputeResourceNameIndex.TryResolveUniqueComputeArmId(index, " IMPORT-WORKER ", out string armId)
            .Should().BeTrue();
        armId.Should().Be(identityId);
    }

    private static AzureExtractorExtendedResourceRow BuildResource(string armId) => new()
    {
        AzureResourceId = armId,
        Name = "app1",
        ResourceType = "Microsoft.Web/sites",
    };
}
