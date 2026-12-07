using ArchLucid.Application.Analysis;
using ArchLucid.Application.Findings;
using ArchLucid.ArtifactSynthesis.Classifiers;
using ArchLucid.Contracts.Findings.Payloads;
using ArchLucid.Core.Findings;
using ArchLucid.KnowledgeGraph.Models;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class ApimIssuerRotationRecommendationBuilderTests
{
    [Fact]
    public void ToFinding_emits_named_value_rotation_actions_without_secret_values()
    {
        InventorySecurityBaselineFinding gap = new(
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ApiManagement/service/apim1",
            "Microsoft.ApiManagement/service",
            "API Management stores named values that may include inline secrets.",
            "api-management-credential-posture",
            ["issuer-token", "partner-key"]);

        Finding finding = InventorySecurityBaselineFindingMapper.ToFinding(
            gap,
            "azure-inventory-security-baseline",
            "AzureInventorySecurityBaseline",
            "Azure",
            InventoryTopologyResourceNodeIndex.Build(new GraphSnapshot(), InventoryTopologyCloudProvider.Azure));

        finding.RecommendedActions.Should().HaveCount(2);
        finding.RecommendedActions[0].Should().Contain("issuer-token");
        finding.RecommendedActions[1].Should().Contain("partner-key");
        finding.RecommendedActions.Should().OnlyContain(action =>
            action.Contains("Key Vault reference", StringComparison.Ordinal)
            && !action.Contains("inline", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ToFinding_skips_recommendations_for_non_apim_families()
    {
        InventorySecurityBaselineFinding gap = new(
            "/id",
            "Microsoft.Storage/storageAccounts",
            "Storage account allows blob public access.",
            "data-protection");

        Finding finding = InventorySecurityBaselineFindingMapper.ToFinding(
            gap,
            "azure-inventory-security-baseline",
            "AzureInventorySecurityBaseline",
            "Azure",
            InventoryTopologyResourceNodeIndex.Build(new GraphSnapshot(), InventoryTopologyCloudProvider.Azure));

        finding.RecommendedActions.Should().BeEmpty();
        finding.Payload.Should().BeOfType<RequirementFindingPayload>();
    }

    [Fact]
    public void ToFinding_sanitizes_control_characters_and_bounds_named_value_display_names()
    {
        string hostile = "issuer\r\ntoken\u0000";
        string oversized = new('a', ApimIssuerRotationRecommendationBuilder.MaxDisplayNameLength + 40);

        InventorySecurityBaselineFinding gap = new(
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ApiManagement/service/apim1",
            "Microsoft.ApiManagement/service",
            "API Management stores named values that may include inline secrets.",
            "api-management-credential-posture",
            [hostile, "   ", oversized]);

        Finding finding = InventorySecurityBaselineFindingMapper.ToFinding(
            gap,
            "azure-inventory-security-baseline",
            "AzureInventorySecurityBaseline",
            "Azure",
            InventoryTopologyResourceNodeIndex.Build(new GraphSnapshot(), InventoryTopologyCloudProvider.Azure));

        finding.RecommendedActions.Should().HaveCount(2);
        finding.RecommendedActions[0].Should().Contain("issuer__token_");
        finding.RecommendedActions[0].Should().NotContain("\n");
        finding.RecommendedActions[0].Should().NotContain("\r");
        finding.RecommendedActions[1].Should().Contain(new string('a', ApimIssuerRotationRecommendationBuilder.MaxDisplayNameLength));
        finding.RecommendedActions[1].Should().NotContain(oversized);
    }

    [Fact]
    public void ToFinding_deduplicates_actions_on_sanitized_display_name()
    {
        string prefix = new('b', ApimIssuerRotationRecommendationBuilder.MaxDisplayNameLength);
        string truncatedCollision = prefix + "-extra";

        InventorySecurityBaselineFinding gap = new(
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ApiManagement/service/apim1",
            "Microsoft.ApiManagement/service",
            "API Management stores named values that may include inline secrets.",
            "api-management-credential-posture",
            ["issuer-token", " issuer-token ", truncatedCollision, prefix]);

        Finding finding = InventorySecurityBaselineFindingMapper.ToFinding(
            gap,
            "azure-inventory-security-baseline",
            "AzureInventorySecurityBaseline",
            "Azure",
            InventoryTopologyResourceNodeIndex.Build(new GraphSnapshot(), InventoryTopologyCloudProvider.Azure));

        finding.RecommendedActions.Should().HaveCount(2);
        finding.RecommendedActions[0].Should().Contain("issuer-token");
        finding.RecommendedActions[1].Should().Contain(prefix);
        finding.RecommendedActions.Should().OnlyHaveUniqueItems();
    }
}