using ArchLucid.Api.Models;
using ArchLucid.Api.Validators;

using FluentAssertions;

using FluentValidation.Results;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class CreateGovernancePreviewRequestValidatorTests
{
    private readonly CreateGovernancePreviewRequestValidator _validator = new();

    [Fact]
    public void Valid_request_passes()
    {
        CreateGovernancePreviewRequest request = new()
        {
            RunId = Guid.NewGuid().ToString("D"),
            ManifestVersion = "1.0.0",
            Environment = "dev",
        };

        ValidationResult result = _validator.Validate(request);

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(" dev ")]
    [InlineData("PROD")]
    public void Environment_with_surrounding_whitespace_or_different_casing_passes(string environment)
    {
        CreateGovernancePreviewRequest request = new()
        {
            RunId = Guid.NewGuid().ToString("D"),
            ManifestVersion = "1.0.0",
            Environment = environment,
        };

        ValidationResult result = _validator.Validate(request);

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("staging")]
    [InlineData("")]
    public void Invalid_environment_fails(string environment)
    {
        CreateGovernancePreviewRequest request = new()
        {
            RunId = Guid.NewGuid().ToString("D"),
            ManifestVersion = "1.0.0",
            Environment = environment,
        };

        ValidationResult result = _validator.Validate(request);

        result.IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Missing_environment_returns_the_required_field_error(string? environment)
    {
#pragma warning disable CS8601 // Possible null reference assignment - intentionally passing null to validate required-field behavior.
        CreateGovernancePreviewRequest request = new()
        {
            RunId = Guid.NewGuid().ToString("D"),
            ManifestVersion = "1.0.0",
            Environment = environment,
        };
#pragma warning restore CS8601 // Possible null reference assignment

        ValidationResult result = _validator.Validate(request);

        ValidationFailure error = Assert.Single(result.Errors);
        Assert.Equal(nameof(request.Environment), error.PropertyName);
        Assert.Equal("Environment is required.", error.ErrorMessage);
    }

    [Fact]
    public void Missing_manifest_version_fails()
    {
        CreateGovernancePreviewRequest request = new()
        {
            RunId = Guid.NewGuid().ToString("D"),
            ManifestVersion = "",
            Environment = "prod",
        };

        ValidationResult result = _validator.Validate(request);

        result.IsValid.Should().BeFalse();
    }
}
