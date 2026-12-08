using ArchLucid.Api.Models;
using ArchLucid.Api.Validators;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

using FluentValidation.Results;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class CreateGovernancePromotionRequestValidatorTests
{
    private readonly CreateGovernancePromotionRequestValidator _validator = new();

    [Fact]
    public void Validate_accepts_property_initializer_defaults_for_standard_dev_to_test_promotion()
    {
        CreateGovernancePromotionRequest request = new()
        {
            RunId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            ManifestVersion = "1.0.0",
        };

        request.SourceEnvironment.Should().Be(GovernanceEnvironment.Dev);
        request.TargetEnvironment.Should().Be(GovernanceEnvironment.Test);

        ValidationResult result = _validator.Validate(request);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_fails_when_environments_are_identical()
    {
        CreateGovernancePromotionRequest request = new()
        {
            RunId = "run-1",
            ManifestVersion = "v1",
            SourceEnvironment = GovernanceEnvironment.Dev,
            TargetEnvironment = GovernanceEnvironment.Dev,
        };

        ValidationResult result = _validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.ErrorMessage.Contains("must be different", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_passes_when_promoted_by_omitted_because_controller_uses_actor_context()
    {
        CreateGovernancePromotionRequest request = new()
        {
            RunId = "run-1",
            ManifestVersion = "v1",
            SourceEnvironment = GovernanceEnvironment.Dev,
            TargetEnvironment = GovernanceEnvironment.Test,
            PromotedBy = string.Empty,
        };

        ValidationResult result = _validator.Validate(request);

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("", nameof(CreateGovernancePromotionRequest.RunId))]
    [InlineData("", nameof(CreateGovernancePromotionRequest.ManifestVersion))]
    public void Validate_fails_when_required_field_empty(string emptyValue, string propertyName)
    {
        CreateGovernancePromotionRequest request = new()
        {
            RunId = propertyName == nameof(CreateGovernancePromotionRequest.RunId) ? emptyValue : "run-1",
            ManifestVersion = propertyName == nameof(CreateGovernancePromotionRequest.ManifestVersion) ? emptyValue : "v1",
            SourceEnvironment = GovernanceEnvironment.Dev,
            TargetEnvironment = GovernanceEnvironment.Test,
        };

        ValidationResult result = _validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == propertyName);
    }

    [Theory]
    [InlineData(64, 64, null)]
    [InlineData(65, 64, nameof(CreateGovernancePromotionRequest.SourceEnvironment))]
    [InlineData(64, 65, nameof(CreateGovernancePromotionRequest.TargetEnvironment))]
    public void Validate_checks_custom_environment_slug_length_boundary(
        int sourceLength, int targetLength, string? invalidProperty)
    {
        CreateGovernancePromotionRequest request = new()
        {
            RunId = "run-1",
            ManifestVersion = "v1",
            SourceEnvironment = new string('a', sourceLength),
            TargetEnvironment = new string('b', targetLength),
        };

        ValidationResult result = _validator.Validate(request);

        result.IsValid.Should().Be(invalidProperty is null);

        if (invalidProperty is not null)
        {
            ValidationFailure failure = Assert.Single(result.Errors);
            Assert.Equal(invalidProperty, failure.PropertyName);
            Assert.Contains("64 characters", failure.ErrorMessage);
        }
    }

    [Fact]
    public void Validate_fails_when_promoted_by_exceeds_max_length()
    {
        CreateGovernancePromotionRequest request = new()
        {
            RunId = "run-1",
            ManifestVersion = "v1",
            SourceEnvironment = GovernanceEnvironment.Dev,
            TargetEnvironment = GovernanceEnvironment.Test,
            PromotedBy = new string('p', 201),
        };

        ValidationResult result = _validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.PropertyName == nameof(CreateGovernancePromotionRequest.PromotedBy));
    }
}