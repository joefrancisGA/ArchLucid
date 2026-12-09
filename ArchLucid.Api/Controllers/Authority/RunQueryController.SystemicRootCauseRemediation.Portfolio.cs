using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;

using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.Authority;

public sealed partial class RunQueryController
{
    /// <summary>FND-143 slice 3: prerequisite-aware Pareto compare over reviewed portfolio graph bindings.</summary>
    [HttpPost("reviews/{runId}/systemic-root-cause-remediation-advisory/portfolio-compare")]
    [ProducesResponseType(typeof(SystemicRootCausePortfolioCompareResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CompareSystemicRootCausePortfolioOptions(
        [FromRoute] string runId,
        [FromBody] SystemicRootCausePortfolioCompareRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        try
        {
            IActionResult? sealedGuardResult = await EnsureRunReadBoundaryAsync(runId, cancellationToken);

            if (sealedGuardResult is not null)
            {
                return sealedGuardResult;
            }

            SystemicRootCausePortfolioCompareResponse? response =
                await systemicRootCauseRemediationPortfolioCompareService
                    .TryCompareAsync(runId, request, cancellationToken)
                    .ConfigureAwait(false);

            return response is null ? NotFound() : Ok(response);
        }
        catch (ConflictException ex)
        {
            return MapProductRunQuerySealedManifestConflict(ex);
        }
    }

    /// <summary>FND-145 product receipt projection from FND-141–143 read models (checkpoints incomplete).</summary>
    [HttpGet("reviews/{runId}/systemic-remediation-assurance-receipt")]
    [ProducesResponseType(typeof(SystemicRemediationAssuranceReceiptResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(SystemicRemediationAssuranceReceiptWithHarnessShapeValidationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetSystemicRemediationAssuranceReceipt(
        [FromRoute] string runId,
        [FromQuery] string product = "ArchLucid",
        [FromQuery] bool harnessShapeValidation = false,
        CancellationToken cancellationToken = default)
    {
        try
        {
            IActionResult? sealedGuardResult = await EnsureRunReadBoundaryAsync(runId, cancellationToken);

            if (sealedGuardResult is not null)
            {
                return sealedGuardResult;
            }

            SystemicRemediationAssuranceReceiptResponse? receipt =
                await systemicRemediationAssuranceReceiptQueryService
                    .TryBuildAsync(runId, product, cancellationToken)
                    .ConfigureAwait(false);

            if (receipt is null)
            {
                return NotFound();
            }

            if (!harnessShapeValidation)
            {
                return Ok(receipt);
            }

            return Ok(new SystemicRemediationAssuranceReceiptWithHarnessShapeValidationResponse
            {
                Receipt = receipt,
                HarnessShapeValidation = SystemicRemediationAssuranceHarnessShapeValidator.Validate(receipt),
            });
        }
        catch (ConflictException ex)
        {
            return MapProductRunQuerySealedManifestConflict(ex);
        }
    }

    /// <summary>FND-143: validate systemic attachment digest against current advisory (no spool write).</summary>
    [HttpPost("reviews/{runId}/systemic-remediation-reviewed-capture-attachment/validate")]
    [ProducesResponseType(typeof(SystemicRemediationReviewedCaptureAttachmentValidationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ValidateSystemicRemediationReviewedCaptureAttachment(
        [FromRoute] string runId,
        [FromBody] SystemicRemediationReviewedCaptureAttachment attachment,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(attachment);

        SystemicRootCauseRemediationAdvisoryResponse? advisory =
            await systemicRootCauseRemediationAdvisoryService.TryGetByRunIdAsync(runId, cancellationToken)
                .ConfigureAwait(false);

        if (advisory is null)
        {
            return NotFound();
        }

        bool valid = SystemicRemediationReviewedCaptureAttachmentValidator.TryValidate(
            runId,
            attachment,
            advisory,
            out string? failure);

        return Ok(new SystemicRemediationReviewedCaptureAttachmentValidationResponse
        {
            IsValid = valid,
            FailureReasons = valid || failure is null ? [] : [failure],
            AuthorizesExecution = false,
        });
    }
}