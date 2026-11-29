using ArchLucid.Api.Validators;
using ArchLucid.Application.Drafts;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Requests;

using FluentValidation.Results;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Api")]
public sealed class ArchitectureRequestDraftProjectionValidatorTests
{
    private static readonly Guid DraftId = Guid.Parse("25db1e6b-ea2a-4cfd-8d2e-2ee674509f8d");

    [Fact]
    public async Task Validate_accepts_a_server_projected_draft_without_inventing_an_environment()
    {
        ArchitectureRequest request = DraftRequest();
        ValidationResult result = await new ArchitectureRequestValidator().ValidateAsync(
            DraftProjectedArchitectureRequestValidation.CreateContext(request, DraftId));

        Assert.True(result.IsValid, result.ToString());
        Assert.Equal(string.Empty, request.Environment);
        Assert.Equal("draft-intake", request.RequestSource);
    }

    [Fact]
    public async Task Validate_a_direct_request_cannot_claim_draft_provenance()
    {
        ArchitectureRequest request = DraftRequest();
        ValidationResult result = await new ArchitectureRequestValidator().ValidateAsync(request);

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(ArchitectureRequest.RequestSource));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(ArchitectureRequest.Environment));
    }

    [Fact]
    public async Task Validate_a_server_projection_still_enforces_all_other_request_limits()
    {
        ArchitectureRequest request = DraftRequest();
        request.Description = new string('a', ArchitectureRequestFieldLimits.MaxDescriptionLength + 1);
        request.Environment = new string('b', 51);

        ValidationResult result = await new ArchitectureRequestValidator().ValidateAsync(
            DraftProjectedArchitectureRequestValidation.CreateContext(request, DraftId));

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(ArchitectureRequest.Description));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(ArchitectureRequest.Environment));
    }

    [Fact]
    public void CreateContext_rejects_a_request_that_does_not_match_the_loaded_draft()
    {
        ArchitectureRequest request = DraftRequest();
        Guid differentDraftId = Guid.Parse("734c86cd-3c67-44d3-b21e-7cc00461418d");

        Assert.Throws<InvalidOperationException>(
            () => DraftProjectedArchitectureRequestValidation.CreateContext(request, differentDraftId));
    }

    private static ArchitectureRequest DraftRequest() => new()
    {
        RequestId = DraftSpawnedArchitectureRequestId.FromDraftId(DraftId),
        SystemName = "Scoped document search",
        Description = "Help authorized employees find internal documents without broadening access.",
        RequestSource = "draft-intake",
        Environment = string.Empty,
        CloudProvider = CloudProvider.Azure,
        IntakeTransparencyTrail = new TransparencyTrail
        {
            Asserted = [new AssertedTrailEntry { Key = "businessOutcome", Value = "Reduce search time." }],
        },
    };
}
