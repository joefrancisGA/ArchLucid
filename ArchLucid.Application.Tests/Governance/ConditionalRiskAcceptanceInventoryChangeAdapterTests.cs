using ArchLucid.Application.Governance;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceInventoryChangeAdapterTests
{
    [Fact]
    public void Failed_diff_widens_with_incomplete_lineage()
    {
        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes =
            ConditionalRiskAcceptanceInventoryChangeAdapter.FromInventoryDiff(
                new AzureInventoryDiffComputeResult { Succeeded = false, ConsumerFanOutSucceeded = false },
                atTickUtc: 1,
                currentPolicyRevision: "p1");

        changes.IncompleteLineage.Should().BeTrue();
        changes.TouchedResources.Should().BeEmpty();
    }

    [Fact]
    public void Empty_successful_diff_is_non_material_without_lineage_widen()
    {
        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes =
            ConditionalRiskAcceptanceInventoryChangeAdapter.FromInventoryDiff(
                new AzureInventoryDiffComputeResult
                {
                    Succeeded = true,
                    ConsumerFanOutSucceeded = true,
                    Changes = [],
                },
                atTickUtc: 1,
                currentPolicyRevision: null);

        changes.IncompleteLineage.Should().BeFalse();
        changes.TouchedResources.Should().BeEmpty();
    }

    [Fact]
    public void Material_diff_maps_resource_and_surface_touches()
    {
        Guid resourceId = Guid.NewGuid();

        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes =
            ConditionalRiskAcceptanceInventoryChangeAdapter.FromInventoryDiff(
                new AzureInventoryDiffComputeResult
                {
                    Succeeded = true,
                    ConsumerFanOutSucceeded = true,
                    Changes =
                    [
                        new AzureInventoryChangeRecord
                        {
                            CloudResourceId = resourceId,
                            AzureResourceId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa",
                            Property = "properties.networkAcls",
                        },
                    ],
                },
                atTickUtc: 2,
                currentPolicyRevision: "p2");

        changes.IncompleteLineage.Should().BeFalse();
        changes.TouchedResources.Should().ContainSingle().Which.Should().Be(resourceId.ToString("D"));
        changes.TouchedSurfaceTokens.Should().Contain(
        [
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa",
            "properties.networkAcls",
        ]);
    }
}