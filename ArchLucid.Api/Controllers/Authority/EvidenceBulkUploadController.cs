using ArchLucid.Api.ProblemDetails;
using ArchLucid.Application.Evidence;
using ArchLucid.Core.Authorization;
using ArchLucid.Api.Startup;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Evidence;
using ArchLucid.Host.Core.ProblemDetails;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Api.Controllers.Authority;

/// <summary>
/// Handles bulk uploading of evidence files for architecture review runs.
/// </summary>
[ApiController]
[Authorize(Policy = ArchLucidPolicies.ExecuteAuthority)]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/architecture/review/{runId:guid}/evidence")]
[EnableRateLimiting("evidenceBulkUpload")]
[ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status429TooManyRequests)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class EvidenceBulkUploadController(
    IBulkEvidenceUploadService uploadService,
    IOptions<EvidenceBulkUploadOptions> bulkUploadOptions,
    IOptions<EvidenceBulkUploadAnomalyOptions> anomalyOptions,
    IEvidenceBulkUploadAnomalyTracker anomalyTracker,
    ILogger<EvidenceBulkUploadController> logger) : ControllerBase
{
    /// <summary>
    /// Bulk uploads evidence files for a given review run, up to <see cref="EvidenceBulkUploadOptions.EvidenceBulkUploadMaxFiles" />.
    /// </summary>
    // idempotency-posture: operator-documented-safe-retry
    [HttpPost("bulk")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    [RequestSizeLimit(100 * 1024 * 1024)] // 100MB batch limit
    [RequestFormLimits(ValueCountLimit = EvidenceBulkUploadOptions.FormValueCountLimit)]
    public async Task<IActionResult> UploadBulkEvidenceAsync(
        Guid runId,
        CancellationToken cancellationToken)
    {
        // Bind files from the parsed form: [FromForm] IFormFileCollection can surface as empty for multi-part
        // multipart/integration clients even when parts are present (ReadFormAsync is authoritative).
        IFormCollection form = await Request.ReadFormAsync(cancellationToken);
        IFormFileCollection allFiles = form.Files;
        EvidenceBulkUploadOptions uploadOptions = bulkUploadOptions.Value;
        int declaredFileCount = allFiles.Count;

        if (declaredFileCount == 0)
        {
            return this.BadRequestProblem("At least 1 file is required.", ProblemTypes.ValidationFailed);
        }

        if (declaredFileCount > uploadOptions.EvidenceBulkUploadMaxFiles)
        {
            return this.EvidenceBulkUploadLimitProblem(uploadOptions.EvidenceBulkUploadMaxFiles, declaredFileCount);
        }

        long declaredBytes = BulkEvidenceUploadBatchSelector.SumDeclaredBytes(allFiles);

        if (declaredBytes > uploadOptions.EvidenceBulkUploadMaxTotalBytes)
        {
            return this.PayloadTooLargeProblem(
                $"Bulk evidence upload exceeds the maximum total size of {uploadOptions.EvidenceBulkUploadMaxTotalBytes} bytes.",
                ProblemTypes.RequestPayloadTooLarge);
        }

        string? paginationToken = form["paginationToken"].FirstOrDefault();
        IReadOnlyList<IFormFile> batchFiles = BulkEvidenceUploadBatchSelector.SelectBatch(
            allFiles,
            paginationToken,
            uploadOptions.EvidenceBulkUploadBatchSize,
            out int fileIndexOffset);
        BulkEvidenceUploadFormFileCollection files = new(batchFiles);

        string partitionKey = RateLimitingRolePartitionBuilder.ResolveClientPartitionKey(HttpContext);

        if (anomalyTracker.RecordAndEvaluate(partitionKey, batchFiles.Count))
        {
            int throttleMinutes = Math.Max(1, anomalyOptions.Value.ThrottleDurationMinutes);

            logger.LogWarning(
                "Evidence bulk upload anomaly detected for partition {EvidenceBulkUploadPartitionKey}; applying stricter rate limit for {EvidenceBulkUploadThrottleMinutes} minute(s).",
                partitionKey,
                throttleMinutes);
        }

        BulkEvidenceUploadResult result = await uploadService.UploadBulkEvidenceAsync(
            runId,
            files,
            cancellationToken,
            HttpContext.TraceIdentifier);

        BulkEvidenceUploadInputOutcome[] fileOutcomes = result.FileOutcomes
            .Select(outcome => outcome with { FileIndex = outcome.FileIndex + fileIndexOffset })
            .ToArray();

        if (result.Succeeded)
        {
            return Ok(new { evidenceItemIds = result.UploadedEvidenceItemIds, fileOutcomes });
        }

        if (result.ErrorCode == ProblemErrorCodes.RunNotFound)
        {
            return this.NotFoundProblem(result.FailureDetail ?? "Run not found.");
        }

        if (result.ErrorCode == ProblemErrorCodes.EvidenceBulkUploadLimitExceeded)
        {
            return this.EvidenceBulkUploadLimitProblem(uploadOptions.EvidenceBulkUploadMaxFiles, batchFiles.Count);
        }

        if (result.ErrorCode == ProblemErrorCodes.ValidationFailed)
        {
            return this.BadRequestProblem(result.FailureDetail ?? "Validation failed.", ProblemTypes.ValidationFailed);
        }

        return this.BadRequestProblem(
            result.FailureDetail ?? "Upload failed.",
            extensions: fileOutcomes.Length == 0 ? null : new Dictionary<string, object?>
            {
                ["fileOutcomes"] = fileOutcomes,
                ["evidenceItemIds"] = result.UploadedEvidenceItemIds,
            });
    }
}
