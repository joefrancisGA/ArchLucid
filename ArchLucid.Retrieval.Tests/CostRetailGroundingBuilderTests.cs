using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Requests;
using ArchLucid.Retrieval.Pricing;

using FluentAssertions;

namespace ArchLucid.Retrieval.Tests;

[Trait("Category", "Unit")]
public sealed class CostRetailGroundingBuilderTests
{
    private static CostRetailGroundingLookups CreateLookups(
        IEnumerable<AzureRetailPriceRow>? azureRows = null,
        IEnumerable<AwsRetailPriceRow>? awsRows = null,
        IEnumerable<GcpRetailPriceRow>? gcpRows = null)
    {
        return new CostRetailGroundingLookups(
            new InMemoryAzureRetailPriceStructuredLookup(azureRows),
            new InMemoryAwsRetailPriceStructuredLookup(awsRows),
            new InMemoryGcpRetailPriceStructuredLookup(gcpRows));
    }

    [Theory]
    [InlineData("mx-central-1", "mx-central-1")]
    [InlineData("IL-CENTRAL-1", "il-central-1")]
    [InlineData("eu-west-1", "eu-west-1")]
    [InlineData("a regional deployment", "us-east-1")]
    public void Build_aws_uses_explicit_region_before_defaulting(string location, string expectedRegion)
    {
        ArchitectureRequest request = new()
        {
            Description = $"AWS preview for t3.medium in {location}.",
            SystemName = "test-system",
            CloudProvider = CloudProvider.Aws,
        };
        List<AwsRetailPriceRow> rows = [new("AmazonEC2", expectedRegion, "t3.medium", 100m, "USD")];

        if (expectedRegion != "us-east-1")
            rows.Add(new("AmazonEC2", "us-east-1", "t3.medium", 20m, "USD"));

        CostRetailGroundingResult result = CostRetailGroundingBuilder.Build(
            request, new AgentEvidencePackage(), CreateLookups(awsRows: rows));

        CostRetailCitationRow citation = result.CitedRows.Should().ContainSingle().Subject;
        citation.Region.Should().Be(expectedRegion);
        citation.EstimatedMonthlyUsd.Should().Be(100m);
    }

    [Theory]
    [InlineData("europe-west12", "europe-west12")]
    [InlineData("africa-south1-a", "africa-south1")]
    [InlineData("ME-CENTRAL2", "me-central2")]
    [InlineData("asia-east1", "asia-east1")]
    [InlineData("a regional deployment", "us-central1")]
    public void Build_gcp_uses_explicit_region_before_defaulting(string location, string expectedRegion)
    {
        ArchitectureRequest request = new()
        {
            Description = $"GCP preview for e2-standard-2 in {location}.",
            SystemName = "test-system",
            CloudProvider = CloudProvider.Gcp,
        };
        List<GcpRetailPriceRow> rows = [new("Compute Engine", expectedRegion, "e2-standard-2", 100m, "USD")];

        if (expectedRegion != "us-central1")
            rows.Add(new("Compute Engine", "us-central1", "e2-standard-2", 20m, "USD"));

        CostRetailGroundingResult result = CostRetailGroundingBuilder.Build(
            request, new AgentEvidencePackage(), CreateLookups(gcpRows: rows));

        CostRetailCitationRow citation = result.CitedRows.Should().ContainSingle().Subject;
        citation.Region.Should().Be(expectedRegion);
        citation.EstimatedMonthlyUsd.Should().Be(100m);
    }

    [Fact]
    public void Build_none_provider_skips_retail_attribution()
    {
        ArchitectureRequest request = new()
        {
            Description = "0123456789 evidence-only review",
            SystemName = "sys",
            CloudProvider = CloudProvider.None,
        };

        AgentEvidencePackage evidence = new();

        CostRetailGroundingResult result = CostRetailGroundingBuilder.Build(request, evidence, CreateLookups());

        result.SkippedRetailGrounding.Should().BeTrue();
        result.GroundingMissing.Should().BeFalse();
        result.CitedRows.Should().BeEmpty();
    }

    [Fact]
    public void Build_azure_catalog_hit_includes_retail_row_in_prompt_block()
    {
        ArchitectureRequest request = new()
        {
            Description = "0123456789 Azure app service footprint in eastus using Standard_D2s_v5",
            SystemName = "sys",
            CloudProvider = CloudProvider.Azure,
        };

        AgentEvidencePackage evidence = new()
        {
            CloudProvider = "Azure",
        };

        CostRetailGroundingResult result = CostRetailGroundingBuilder.Build(request, evidence, CreateLookups());

        result.SkippedRetailGrounding.Should().BeFalse();
        result.GroundedProvider.Should().Be(CloudProvider.Azure);
        result.GroundingMissing.Should().BeFalse();
        result.CitedRows.Should().NotBeEmpty();
        result.PromptBlock.Should().Contain("Standard_D2s_v5");
        result.PromptBlock.Should().Contain("groundingMissing: false");
    }

    [Fact]
    public void Build_azure_managed_disk_is_not_also_grounded_as_a_virtual_machine()
    {
        ArchitectureRequest request = new()
        {
            Description = "Azure deployment in eastus with a P10 managed disk and a Standard_D2s_v5 VM.",
            SystemName = "sys",
            CloudProvider = CloudProvider.Azure,
        };

        CostRetailGroundingResult result = CostRetailGroundingBuilder.Build(
            request,
            new AgentEvidencePackage(),
            new CostRetailGroundingLookups(
                new AzureFallbackLookup(),
                new InMemoryAwsRetailPriceStructuredLookup(),
                new InMemoryGcpRetailPriceStructuredLookup()));

        result.CitedRows.Select(row => (row.ServiceName, row.Sku)).Should().BeEquivalentTo(
            new[] { ("Storage", "P10"), ("Virtual Machines", "Standard_D2s_v5") });
        result.CitedRows.Should().OnlyContain(row => row.IsHeuristicFallback);
    }

    private sealed class AzureFallbackLookup : IAzureRetailPriceStructuredLookup
    {
        public bool TryLookup(string serviceName, string region, string? sku, out AzureRetailPriceRow row)
        {
            if (sku is not null && AzureRetailPricesHeuristicFallback.TryGetMonthlyUsd(serviceName, sku, out decimal monthly))
            {
                row = new AzureRetailPriceRow(serviceName, sku, region, sku, monthly, "USD", IsHeuristicFallback: true);
                return true;
            }

            row = null!;
            return false;
        }

        public string FormatForPrompt(AzureRetailPriceRow row) => row.Sku;
    }

    [Fact]
    public void Build_azure_catalog_miss_sets_groundingMissing()
    {
        ArchitectureRequest request = new()
        {
            Description = "0123456789 Azure footprint in westeurope",
            SystemName = "sys",
            CloudProvider = CloudProvider.Azure,
            Constraints = ["SKU: Standard_UnknownSku_xyz"],
        };

        AgentEvidencePackage evidence = new()
        {
            CloudProvider = "Azure",
        };

        CostRetailGroundingResult result = CostRetailGroundingBuilder.Build(
            request,
            evidence,
            CreateLookups(azureRows: []));

        result.GroundingMissing.Should().BeTrue();
        result.PromptBlock.Should().Contain("groundingMissing: true");
    }

    [Fact]
    public void Build_aws_evidence_uses_price_list_grounding()
    {
        ArchitectureRequest request = new()
        {
            Description = "0123456789 AWS landing zone with m5.large in us-east-1",
            SystemName = "sys",
            CloudProvider = CloudProvider.Azure,
        };

        AgentEvidencePackage evidence = new()
        {
            CloudProvider = "AWS",
        };

        CostRetailGroundingResult result = CostRetailGroundingBuilder.Build(request, evidence, CreateLookups());

        result.SkippedRetailGrounding.Should().BeFalse();
        result.GroundedProvider.Should().Be(CloudProvider.Aws);
        result.GroundingMissing.Should().BeFalse();
        result.CitedRows.Should().Contain(row => row.CloudProvider == CloudProvider.Aws);
        result.PromptBlock.Should().Contain("AWS Price List grounding");
        result.PromptBlock.Should().Contain("m5.large");
        result.PromptBlock.Should().Contain("groundingMissing: false");
    }

    [Fact]
    public void Build_effective_cloud_target_overrides_request_and_evidence()
    {
        ArchitectureRequest request = new()
        {
            Description = "0123456789 Azure footprint Standard_D2s_v5 in eastus",
            SystemName = "sys",
            CloudProvider = CloudProvider.Azure,
        };

        AgentEvidencePackage evidence = new()
        {
            CloudProvider = "Azure",
        };

        CostRetailGroundingResult result = CostRetailGroundingBuilder.Build(
            request,
            evidence,
            CreateLookups(),
            CloudProvider.Aws);

        result.SkippedRetailGrounding.Should().BeFalse();
        result.GroundedProvider.Should().Be(CloudProvider.Aws);
        result.PromptBlock.Should().Contain("AWS Price List grounding");
        result.PromptBlock.Should().NotContain("Azure Retail Prices grounding");
    }

    [Fact]
    public void Build_effective_cloud_neutral_skips_evidence_provider_hints()
    {
        ArchitectureRequest request = new()
        {
            Description = "0123456789 evidence-only review",
            SystemName = "sys",
            CloudProvider = CloudProvider.Azure,
        };

        AgentEvidencePackage evidence = new()
        {
            CloudProvider = "AWS",
        };

        CostRetailGroundingResult result = CostRetailGroundingBuilder.Build(
            request,
            evidence,
            CreateLookups(),
            CloudProvider.None);

        result.SkippedRetailGrounding.Should().BeTrue();
        result.GroundedProvider.Should().BeNull();
        result.CitedRows.Should().BeEmpty();
    }

    [Fact]
    public void Build_azure_evidence_with_dr_aws_substring_prefers_azure_not_aws()
    {
        ArchitectureRequest request = new()
        {
            Description = "0123456789 Azure app service footprint in eastus using Standard_D2s_v5",
            SystemName = "sys",
            CloudProvider = CloudProvider.Azure,
        };

        AgentEvidencePackage evidence = new()
        {
            CloudProvider = "Azure primary (DR on AWS us-east-1)",
        };

        CostRetailGroundingResult result = CostRetailGroundingBuilder.Build(request, evidence, CreateLookups());

        result.GroundedProvider.Should().Be(CloudProvider.Azure);
        result.PromptBlock.Should().Contain("Azure Retail Prices grounding");
        result.PromptBlock.Should().NotContain("AWS Price List grounding");
    }

    [Fact]
    public void Build_gcp_request_uses_billing_catalog_grounding()
    {
        ArchitectureRequest request = new()
        {
            Description = "0123456789 GCP footprint with n1-standard-2 in us-central1",
            SystemName = "sys",
            CloudProvider = CloudProvider.Gcp,
        };

        AgentEvidencePackage evidence = new()
        {
            CloudProvider = "GCP",
        };

        CostRetailGroundingResult result = CostRetailGroundingBuilder.Build(request, evidence, CreateLookups());

        result.SkippedRetailGrounding.Should().BeFalse();
        result.GroundedProvider.Should().Be(CloudProvider.Gcp);
        result.GroundingMissing.Should().BeFalse();
        result.CitedRows.Should().Contain(row => row.CloudProvider == CloudProvider.Gcp);
        result.PromptBlock.Should().Contain("GCP Cloud Billing Catalog grounding");
        result.PromptBlock.Should().Contain("n1-standard-2");
    }
}
