using ArchLucid.Api.Contracts;
using ArchLucid.Application.Replay.Historical.Campaigns;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArchLucid.Api.Controllers.Authority;

/// <summary>Operator maintenance of global product defects used by selective historical revalidation (FND-108).</summary>
[ApiController]
[Authorize(Policy = ArchLucidPolicies.RequireOperatorRole)]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/internal/historical-product-defects")]
[EnableRateLimiting("fixed")]
public sealed class HistoricalProductDefectController(HistoricalProductDefectRegistry registry) : ControllerBase
{
    // idempotency-posture: operator-documented-safe-retry
    // The catalog serializes creation by DefectId and returns conflict for an existing draft.
    [HttpPost]
    [MutatingAuditExcluded("System-catalog defect row stores CreatedBy. There is no tenant scope for IAuditService.")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateDraftAsync(
        HistoricalProductDefectDraftRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        HistoricalProductDefectWriteOutcome outcome = await registry.CreateDraftAsync(
            request.DefectId,
            request.ComponentKind,
            request.ComponentId,
            request.AffectedVersions,
            request.AffectedSha256Digests,
            request.Severity,
            request.CorrectedVersion,
            request.CorrectedSha256,
            cancellationToken);

        if (outcome == HistoricalProductDefectWriteOutcome.Conflict)
            return Conflict();

        return CreatedAtAction(nameof(ReadAsync), new { defectId = request.DefectId }, null);
    }

    // idempotency-posture: operator-documented-safe-retry
    // The catalog serializes changes on the parent and rejects a duplicate product binding.
    [HttpPost("{defectId:guid}/images")]
    [MutatingAuditExcluded("Image binding is stored on the system-catalog defect. There is no tenant scope for IAuditService.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddImageAsync(
        Guid defectId,
        HistoricalProductDefectImageRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        HistoricalProductDefectWriteOutcome outcome = await registry.AddImageAsync(defectId, request.ToBinding(), cancellationToken);
        return Map(outcome);
    }

    // idempotency-posture: operator-documented-safe-retry
    // The catalog serializes confirmation and never rewrites an already confirmed defect.
    [HttpPost("{defectId:guid}/confirm")]
    [MutatingAuditExcluded("Confirmation stores ConfirmedBy and ConfirmedUtc on the system-catalog defect.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ConfirmAsync(Guid defectId, CancellationToken cancellationToken)
    {
        HistoricalProductDefectWriteOutcome outcome = await registry.ConfirmAsync(defectId, cancellationToken);
        return Map(outcome);
    }

    [HttpGet("{defectId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReadAsync(Guid defectId, CancellationToken cancellationToken)
    {
        ArchLucid.Core.Analysis.HistoricalRevalidation.HistoricalProductDefectRecord? row =
            await registry.ReadAsync(defectId, cancellationToken);

        if (row is null)
            return NotFound();

        return Ok(row);
    }

    private IActionResult Map(HistoricalProductDefectWriteOutcome outcome) => outcome switch
    {
        HistoricalProductDefectWriteOutcome.Updated or HistoricalProductDefectWriteOutcome.Confirmed => NoContent(),
        HistoricalProductDefectWriteOutcome.NotFound => NotFound(),
        HistoricalProductDefectWriteOutcome.AlreadyConfirmed or HistoricalProductDefectWriteOutcome.Conflict
            or HistoricalProductDefectWriteOutcome.ImageRequired => Conflict(),
        _ => BadRequest(),
    };
}
