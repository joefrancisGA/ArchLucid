using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Requests;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Requests;

[Trait("Category", "Unit")]
public sealed class PolicyPackCloudTargetMismatchEvaluatorTests
{
    [Fact]
    public void Evaluate_returns_null_when_policy_references_empty()
    {
        PolicyPackCloudTargetMismatchEvaluator
            .Evaluate(CloudProvider.Aws, [])
            .Should()
            .BeNull();
    }

    [Fact]
    public void Evaluate_blocks_azure_pack_on_aws_target()
    {
        PolicyPackCloudTargetMismatchEvaluator
            .Evaluate(CloudProvider.Aws, ["cis-azure-baseline"])
            .Should()
            .Contain("AWS");
    }

    [Fact]
    public void Evaluate_allows_matching_cloud_pack()
    {
        PolicyPackCloudTargetMismatchEvaluator
            .Evaluate(CloudProvider.Aws, ["aws-foundational-security"])
            .Should()
            .BeNull();
    }

    [Fact]
    public void Evaluate_blocks_cloud_specific_pack_on_none_target()
    {
        PolicyPackCloudTargetMismatchEvaluator
            .Evaluate(CloudProvider.None, ["azure-security-baseline"])
            .Should()
            .Contain("cloud-neutral");
    }

    [Fact]
    public void Evaluate_rejects_null_policy_reference()
    {
        PolicyPackCloudTargetMismatchEvaluator
            .Evaluate(CloudProvider.Aws, [null!])
            .Should().Contain("null entries");
    }

    [Fact]
    public void Evaluate_rejects_null_reference_even_with_valid_matching_pack()
    {
        PolicyPackCloudTargetMismatchEvaluator
            .Evaluate(CloudProvider.Aws, ["aws-foundational-security", null!])
            .Should().Contain("null entries");
    }

    [Theory]
    [InlineData(CloudProvider.Azure, " cis-AWS-foundations@1 ", "AWS", "Azure")]
    [InlineData(CloudProvider.Azure, "cis-gcp-foundations", "Google Cloud", "Azure")]
    [InlineData(CloudProvider.Gcp, "aws-waf", "AWS", "Google Cloud")]
    [InlineData(CloudProvider.Aws, "gcp-architecture-framework", "Google Cloud", "AWS")]
    public void Evaluate_rejects_bundled_packs_for_an_unmatched_cloud_target(
        CloudProvider target, string reference, string packLabel, string targetLabel)
    {
        PolicyPackCloudTargetMismatchEvaluator.Evaluate(target, ["soc2-tsc-architecture", reference])
            .Should().Be($"{packLabel}-focused policy packs are selected while the cloud target is {targetLabel}.");
    }

    [Theory]
    [InlineData(CloudProvider.Azure, "privacy-laws")]
    [InlineData(CloudProvider.Azure, "gcpish-custom")]
    [InlineData(CloudProvider.Aws, "cis-aws-foundations@1")]
    [InlineData(CloudProvider.Gcp, "gcp-architecture-framework")]
    public void Evaluate_keeps_compatible_and_unrelated_custom_pack_ids_valid(CloudProvider target, string reference)
    {
        PolicyPackCloudTargetMismatchEvaluator.Evaluate(target, [reference]).Should().BeNull();
    }

    [Fact]
    public void Evaluate_preserves_matching_provider_exception_for_mixed_packs()
    {
        PolicyPackCloudTargetMismatchEvaluator.Evaluate(CloudProvider.Aws, ["cis-gcp-foundations", "aws-waf"])
            .Should().BeNull();
    }
}
