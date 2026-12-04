using System.Text.Json;

using ArchLucid.Application.Common;
using ArchLucid.Contracts.Agents;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Evidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Serialization;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Serilog.Context;

namespace ArchLucid.Application.Evidence;

public sealed partial class BulkEvidenceUploadService(
    IScopeContextProvider scopeContextProvider,
    IActorContext actorContext,
    IAuditService auditService,
    IRunRepository runRepository,
    IAgentTaskRepository agentTaskRepository,
    IEvidenceBundleRepository evidenceBundleRepository,
    IRunStoredEvidenceFileRepository storedEvidenceFileRepository,
    IArtifactBlobStore blobStore,
    IZipEvidenceExpanderService zipEvidenceExpanderService,
    IEvidenceAddedIncrementalReReviewCoordinator evidenceAddedIncrementalReReviewCoordinator,
    IOptions<EvidenceBulkUploadOptions> options,
    ILogger<BulkEvidenceUploadService> logger) : IBulkEvidenceUploadService
{
    // Mirrors ArchLucid.Host.Core.ProblemDetails.ProblemErrorCodes (Application must not reference Host.Core).
    private const string RunNotFoundCode = "RUN_NOT_FOUND";

    private const string InternalErrorCode = "INTERNAL_ERROR";

    private readonly BulkEvidenceUploadValidator _validator = new();

    public async Task<BulkEvidenceUploadResult> UploadBulkEvidenceAsync(
        Guid runId,
        IFormFileCollection files,
        CancellationToken cancellationToken,
        string? correlationId = null)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ScopeContext scope = scopeContextProvider.GetCurrentScope();
        string actor = actorContext.GetActor();

        // 1 & 2. Validate count BEFORE processing
        BulkEvidenceUploadValidationResult validationResult = _validator.ValidateBulkUpload(files.Count, options.Value.EvidenceBulkUploadMaxFiles);
        if (!validationResult.IsValid)
        {
            return new BulkEvidenceUploadResult
            {
                Succeeded = false,
                ErrorCode = validationResult.ErrorCode,
                FailureDetail = validationResult.ErrorMessage
            };
        }

        // Validate Run exists
        RunRecord? existingRun = await runRepository.GetByIdAsync(scope, runId, cancellationToken);
        if (existingRun is null)
        {
            return new BulkEvidenceUploadResult
            {
                Succeeded = false,
                ErrorCode = RunNotFoundCode,
                FailureDetail = $"Run '{runId:N}' was not found in the current scope."
            };
        }

        List<string> uploadedIds = [];
        List<string> fileNames = [];
        List<BulkEvidenceUploadInputOutcome> fileOutcomes = new(files.Count);
        Guid bulkEvidencePackageId = Guid.NewGuid();

        ActivityScopeTags.ApplyEvidencePackageId(System.Diagnostics.Activity.Current, bulkEvidencePackageId);

        using (LogContext.PushProperty("EvidencePackageId", bulkEvidencePackageId.ToString("D")))
        {
            // 3 & 4. Process files with partial failure documentation
            // Note: Blob storage operations cannot be easily rolled back in a SQL transaction.
            // We attempt to upload all valid files; if an exception occurs mid-batch, 
            // the successfully uploaded blobs remain and partial failure is reported.
            for (int fileIndex = 0; fileIndex < files.Count; fileIndex++)
            {
                IFormFile file = files[fileIndex];
                int storedBeforeInput = uploadedIds.Count;
                try
                {
                    if (file.Length == 0)
                    {
                        logger.LogWarning("Skipped empty file '{FileName}' during bulk upload for run {RunId}", LogSanitizer.Sanitize(file.FileName), runId);
                        fileOutcomes.Add(new(fileIndex, BulkEvidenceUploadInputOutcome.Skipped, []));
                        continue;
                    }

                    // Form parsers may omit Content-Disposition filenames.
                    string safeBaseName = Path.GetFileName(file.FileName ?? string.Empty);

                    if (string.IsNullOrEmpty(safeBaseName))
                        safeBaseName = "upload";

                    if (IsZipArchive(file))
                    {
                        await UploadExpandedZipEntriesAsync(
                            scope, actor, runId, file, safeBaseName, bulkEvidencePackageId,
                            uploadedIds, fileNames, cancellationToken);
                    }
                    else
                    {
                        // Dispose the multipart section stream before the next input.
                        using Stream contentStream = file.OpenReadStream();
                        await UploadSingleEvidenceFileAsync(
                            scope, actor, runId, safeBaseName, ResolveUploadContentType(file.ContentType),
                            contentStream, uploadedIds, fileNames, cancellationToken);
                    }

                    BulkEvidenceUploadStoredItem[] stored = StoredItemsForInput(storedBeforeInput, uploadedIds, fileNames);
                    fileOutcomes.Add(new(fileIndex, stored.Length == 0
                        ? BulkEvidenceUploadInputOutcome.Skipped
                        : BulkEvidenceUploadInputOutcome.Uploaded, stored));
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    BulkEvidenceUploadStoredItem[] stored = StoredItemsForInput(storedBeforeInput, uploadedIds, fileNames);
                    fileOutcomes.Add(new(fileIndex, stored.Length == 0
                        ? BulkEvidenceUploadInputOutcome.Failed
                        : BulkEvidenceUploadInputOutcome.Partial, stored));
                    for (int remaining = fileIndex + 1; remaining < files.Count; remaining++)
                        fileOutcomes.Add(new(remaining, BulkEvidenceUploadInputOutcome.NotAttempted, []));

                    int completeInputs = fileOutcomes.Count(o => o.Status == BulkEvidenceUploadInputOutcome.Uploaded);
                    logger.LogError(ex, "Partial failure during bulk evidence upload for RunId={RunId}. {Count} evidence items were stored before failure.", runId, uploadedIds.Count);

                    return new BulkEvidenceUploadResult
                    {
                        Succeeded = false,
                        ErrorCode = InternalErrorCode,
                        FailureDetail = $"An error occurred during upload. {completeInputs} of {files.Count} files were uploaded. Error: {ex.Message}",
                        UploadedEvidenceItemIds = uploadedIds,
                        FileOutcomes = fileOutcomes,
                    };
                }
            }

            // 5. Emit audit event (bounded retry — transient SQL failures must not silently drop the row)
            AuditEvent auditEvent = new()
            {
                EventType = AuditEventTypes.EvidenceBulkAttached,
                ActorUserId = actor,
                ActorUserName = actor,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                RunId = runId,
                CorrelationId = correlationId,
                DataJson = JsonSerializer.Serialize(
                    new
                    {
                        evidencePackageId = bulkEvidencePackageId,
                        fileCount = uploadedIds.Count,
                        fileNames = fileNames
                    },
                    AuditJsonSerializationOptions.Instance)
            };

            await DurableAuditLogRetry.TryLogAsync(
                    ct => auditService.LogAsync(auditEvent, ct),
                    logger,
                    $"BulkEvidenceUpload:{runId:N}",
                    cancellationToken,
                    auditEventTypeForMetrics: auditEvent.EventType)
                .ConfigureAwait(false);

            try
            {
                await TryUpdateEvidenceBundleMetadataAsync(scope, runId, uploadedIds.Count, cancellationToken)
                    .ConfigureAwait(false);

                await evidenceAddedIncrementalReReviewCoordinator
                    .TryScheduleAfterBulkUploadAsync(runId, uploadedIds.Count, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(
                    ex,
                    "Post-upload evidence bundle metadata update / incremental re-review scheduling failed for RunId={RunId}.",
                    runId);
            }

            return new BulkEvidenceUploadResult
            {
                Succeeded = true,
                UploadedEvidenceItemIds = uploadedIds,
                FileOutcomes = fileOutcomes,
            };
        }
    }

    private static BulkEvidenceUploadStoredItem[] StoredItemsForInput(
        int startIndex, IReadOnlyList<string> uploadedIds, IReadOnlyList<string> fileNames) =>
        uploadedIds.Skip(startIndex)
            .Select((id, index) => new BulkEvidenceUploadStoredItem(id, fileNames[startIndex + index]))
            .ToArray();
}
