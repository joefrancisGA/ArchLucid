using System.Text;
using System.Text.Json.Nodes;

using ArchLucid.Application;
using ArchLucid.Application.Architecture;
using ArchLucid.Application.Assurance.Fnd149;
using ArchLucid.Application.Assurance.Fnd150;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Audit;

using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.Authority;

public sealed partial class RunQueryController
{
    /// <summary>FND-143 slice 3: prerequisite-aware Pareto compare over reviewed portfolio graph bindings.</summary>
    [MutatingAuditExcluded("Advisory portfolio compare; no tenant state mutation.")]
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

    /// <summary>FND-149 slice 10: canonical per-option concentration export for offline assurance (distinct from live compare JSON).</summary>
    [MutatingAuditExcluded("Advisory portfolio compare offline export; no tenant state mutation.")]
    [HttpPost("reviews/{runId}/systemic-root-cause-remediation-advisory/portfolio-compare/offline-export")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PostSystemicRootCausePortfolioCompareOfflineExport(
        [FromRoute] string runId,
        [FromQuery] string releaseSha,
        [FromBody] SystemicRootCausePortfolioCompareRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(releaseSha)
            || releaseSha.Length != 40
            || !releaseSha.All(Uri.IsHexDigit))
        {
            return BadRequest(new { error = "releaseSha query parameter must be a 40-character git revision." });
        }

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

            if (response is null)
            {
                return NotFound();
            }

            SystemicRootCausePortfolioCompareOfflineExportDocument export =
                SystemicRootCausePortfolioCompareExportMapper.Map(runId, releaseSha, response);

            byte[] canonical = SystemicRootCausePortfolioCompareExportMapper.CanonicalExportBytes(export);

            return Content(Encoding.UTF8.GetString(canonical), "application/json");
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (ConflictException ex)
        {
            return MapProductRunQuerySealedManifestConflict(ex);
        }
    }

    /// <summary>FND-150 candidate receipt binding FND-146–148 graph-backed outputs (offline synthetic worlds separate).</summary>
    [HttpGet("reviews/{runId}/second-order-risk-assurance-receipt")]
    [ProducesResponseType(typeof(SecondOrderRiskAssuranceReceiptResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetSecondOrderRiskAssuranceReceipt(
        [FromRoute] string runId,
        [FromQuery] string product = "ArchLucid",
        [FromQuery] string? primaryNodeId = null,
        [FromQuery] string? standbyNodeId = null,
        [FromQuery] bool includeConcentrationPreview = true,
        CancellationToken cancellationToken = default)
    {
        try
        {
            IActionResult? sealedGuardResult = await EnsureRunReadBoundaryAsync(runId, cancellationToken);

            if (sealedGuardResult is not null)
            {
                return sealedGuardResult;
            }

            SecondOrderRiskAssuranceReceiptResponse? receipt =
                await secondOrderRiskAssuranceReceiptQueryService
                    .TryBuildAsync(runId, product, primaryNodeId, standbyNodeId, includeConcentrationPreview, cancellationToken)
                    .ConfigureAwait(false);

            return receipt is null ? NotFound() : Ok(receipt);
        }
        catch (ConflictException ex)
        {
            return MapProductRunQuerySealedManifestConflict(ex);
        }
    }

    /// <summary>FND-150 batch binding for multiple failure-domain pairs and concentration options.</summary>
    [MutatingAuditExcluded("Advisory second-order assurance receipt; no tenant state mutation.")]
    [HttpPost("reviews/{runId}/second-order-risk-assurance-receipt")]
    [ProducesResponseType(typeof(SecondOrderRiskAssuranceReceiptResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PostSecondOrderRiskAssuranceReceipt(
        [FromRoute] string runId,
        [FromBody] SecondOrderRiskAssuranceReceiptRequest request,
        [FromQuery] string product = "ArchLucid",
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        try
        {
            IActionResult? sealedGuardResult = await EnsureRunReadBoundaryAsync(runId, cancellationToken);

            if (sealedGuardResult is not null)
            {
                return sealedGuardResult;
            }

            SecondOrderRiskAssuranceReceiptResponse? receipt =
                await secondOrderRiskAssuranceReceiptQueryService
                    .TryBuildAsync(runId, product, request, cancellationToken)
                    .ConfigureAwait(false);

            return receipt is null ? NotFound() : Ok(receipt);
        }
        catch (ConflictException ex)
        {
            return MapProductRunQuerySealedManifestConflict(ex);
        }
    }

    /// <summary>FND-147: canonical architecture-run export for offline <c>validate-export</c> (not synthetic worlds).</summary>
    [HttpGet("reviews/{runId}/second-order-risk-assurance-receipt/offline-export")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetSecondOrderRiskAssuranceReceiptOfflineExport(
        [FromRoute] string runId,
        [FromQuery] string releaseSha,
        [FromQuery] string product = "ArchLucid",
        [FromQuery] string? primaryNodeId = null,
        [FromQuery] string? standbyNodeId = null,
        [FromQuery] bool includeConcentrationPreview = true,
        CancellationToken cancellationToken = default)
    {
        return await BuildSecondOrderOfflineExportResponseAsync(
            runId,
            releaseSha,
            async () => await secondOrderRiskAssuranceReceiptQueryService
                .TryBuildAsync(runId, product, primaryNodeId, standbyNodeId, includeConcentrationPreview, cancellationToken)
                .ConfigureAwait(false),
            cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>FND-147: offline export using POST receipt binding options.</summary>
    [MutatingAuditExcluded("Advisory offline export; no tenant state mutation.")]
    [HttpPost("reviews/{runId}/second-order-risk-assurance-receipt/offline-export")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PostSecondOrderRiskAssuranceReceiptOfflineExport(
        [FromRoute] string runId,
        [FromQuery] string releaseSha,
        [FromBody] SecondOrderRiskAssuranceReceiptRequest request,
        [FromQuery] string product = "ArchLucid",
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await BuildSecondOrderOfflineExportResponseAsync(
            runId,
            releaseSha,
            async () => await secondOrderRiskAssuranceReceiptQueryService
                .TryBuildAsync(runId, product, request, cancellationToken)
                .ConfigureAwait(false),
            cancellationToken)
            .ConfigureAwait(false);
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

    /// <summary>FND-145: export harness-wire receipt JSON for offline <c>evaluate_systemic_remediation.py compare</c>.</summary>
    [HttpGet("reviews/{runId}/systemic-remediation-assurance-receipt/harness-wire")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSystemicRemediationAssuranceReceiptHarnessWire(
        [FromRoute] string runId,
        [FromQuery] string suiteSha256,
        [FromQuery] string releaseSha,
        [FromQuery] string product = "ArchLucid",
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(suiteSha256) || string.IsNullOrWhiteSpace(releaseSha))
        {
            return BadRequest(new { error = "suiteSha256 and releaseSha query parameters are required." });
        }

        SystemicRemediationAssuranceReceiptResponse? receipt =
            await systemicRemediationAssuranceReceiptQueryService
                .TryBuildAsync(runId, product, cancellationToken)
                .ConfigureAwait(false);

        if (receipt is null)
        {
            return NotFound();
        }

        try
        {
            JsonObject wire = SystemicRemediationAssuranceReceiptHarnessWireMapper.ToWireObject(receipt, suiteSha256, releaseSha);
            return Content(wire.ToJsonString(), "application/json");
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>FND-143: validate systemic attachment digest against current advisory (no spool write).</summary>
    [MutatingAuditExcluded("Attachment digest validation only; no spool write.")]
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

    private async Task<IActionResult> BuildSecondOrderOfflineExportResponseAsync(
        string runId,
        string releaseSha,
        Func<Task<SecondOrderRiskAssuranceReceiptResponse?>> buildReceipt,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(releaseSha)
            || releaseSha.Length != 40
            || !releaseSha.All(Uri.IsHexDigit))
        {
            return BadRequest(new { error = "releaseSha query parameter must be a 40-character git revision." });
        }

        try
        {
            IActionResult? sealedGuardResult = await EnsureRunReadBoundaryAsync(runId, cancellationToken).ConfigureAwait(false);

            if (sealedGuardResult is not null)
            {
                return sealedGuardResult;
            }

            SecondOrderRiskAssuranceReceiptResponse? receipt = await buildReceipt().ConfigureAwait(false);

            if (receipt is null)
            {
                return NotFound();
            }

            SecondOrderRiskArchitectureRunReceiptExportDocument export =
                SecondOrderRiskArchitectureRunReceiptExportMapper.Map(receipt, releaseSha);

            byte[] canonical = SecondOrderRiskArchitectureRunReceiptExportMapper.CanonicalExportBytes(export);

            return Content(Encoding.UTF8.GetString(canonical), "application/json");
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (ConflictException ex)
        {
            return MapProductRunQuerySealedManifestConflict(ex);
        }
    }
}