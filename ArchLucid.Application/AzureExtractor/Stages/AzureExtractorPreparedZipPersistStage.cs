using System.Diagnostics;
using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.Findings.HeldCheck;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Contracts.Agents;
using ArchLucid.Core.Audit;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.Serialization;

using Microsoft.Extensions.Logging;

using Serilog.Context;

namespace ArchLucid.Application.AzureExtractor.Stages;

public sealed class AzureExtractorPreparedZipPersistStage(
    IScopeContextProvider scopeContextProvider,
    IAuditService auditService,
    IAzureExtractorPackageRepository packageRepository,
    IAzureInventorySnapshotHeaderService inventorySnapshotHeaderService,
    IAzureInventorySnapshotMaterializer inventorySnapshotMaterializer,
    IAgentTaskRepository agentTaskRepository,
    IEvidenceBundleRepository evidenceBundleRepository,
    IArtifactBlobStore artifactBlobStore,
    ILogger<AzureExtractorPreparedZipPersistStage> logger,
    IHeldCheckSecondPassService? heldCheckSecondPassService = null) : IAzureExtractorPreparedZipPersistStage
{
    private readonly IHeldCheckSecondPassService? _heldCheckSecondPassService = heldCheckSecondPassService;
    private readonly IAgentTaskRepository _agentTaskRepository = agentTaskRepository ?? throw new ArgumentNullException(nameof(agentTaskRepository));
    private readonly IAuditService _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
    private readonly IEvidenceBundleRepository _evidenceBundleRepository = evidenceBundleRepository ?? throw new ArgumentNullException(nameof(evidenceBundleRepository));
    private readonly IArtifactBlobStore _artifactBlobStore = artifactBlobStore ?? throw new ArgumentNullException(nameof(artifactBlobStore));
    private readonly IAzureInventorySnapshotHeaderService _inventorySnapshotHeaderService = inventorySnapshotHeaderService ?? throw new ArgumentNullException(nameof(inventorySnapshotHeaderService));
    private readonly IAzureInventorySnapshotMaterializer _inventorySnapshotMaterializer = inventorySnapshotMaterializer ?? throw new ArgumentNullException(nameof(inventorySnapshotMaterializer));
    private readonly ILogger<AzureExtractorPreparedZipPersistStage> _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    private readonly IAzureExtractorPackageRepository _packageRepository = packageRepository ?? throw new ArgumentNullException(nameof(packageRepository));
    private readonly IScopeContextProvider _scopeContextProvider = scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    public async Task<AzureExtractorIngestResult> PersistAsync(AzureExtractorPreparedZipValidatedContext context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);
        AzureExtractorNormalizedManifest manifest = context.Manifest;
        ScopeContext scope = context.Scope;
        byte[] zipBytes = await AzureExtractorForensicArmDocumentBlobOffloader.TryOffloadPackageSpillEntriesAsync(
            context.ZipBytes,
            _artifactBlobStore,
            ct).ConfigureAwait(false);
        Guid? runId = context.RunId;
            Guid packageId = Guid.NewGuid();
            Guid? snapshotId = null;
        ActivityScopeTags.ApplyEvidencePackageId(Activity.Current, packageId);
        using (LogContext.PushProperty("EvidencePackageId", packageId.ToString("D")))
        {
            AzureExtractorPackageRecord record = new()
            {
                PackageId = packageId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
                RunId = runId, CreatedUtc = TimeProvider.System.UtcNowDateTime(),
                SchemaVersion = manifest.SchemaVersion, ScriptVersion = manifest.ScriptVersion,
                CollectionTimestampUtc = manifest.CollectionTimestamp.UtcDateTime, SubscriptionId = manifest.SubscriptionId,
                OriginalFileName = context.SafeName, ManifestJson = manifest.RawJson, PackageBytes = zipBytes,
            };
            await _packageRepository.InsertAsync(record, ct);

            try
            {
                AzureInventorySnapshotHeaderCreateResult headerResult =
                    await _inventorySnapshotHeaderService.TryCreatePendingFromPackageAsync(
                        scope,
                        packageId,
                        manifest.SubscriptionId,
                        AzureExtractorSubscriptionDisplayName.Normalize(manifest.SubscriptionName),
                        manifest.CollectionTimestamp.UtcDateTime,
                        manifest.SchemaVersion.ToString(),
                        manifest.ScriptVersion,
                        context.Actor,
                        allowRecapture: false,
                        ct);

                if (headerResult.Succeeded && headerResult.SnapshotId is Guid createdSnapshotId)
                {
                    using JsonDocument manifestDocument = JsonDocument.Parse(manifest.RawJson);
                    bool usesHostedReader = manifestDocument.RootElement.EnumerateObject().Any(property =>
                        string.Equals(property.Name, "captureMethod", StringComparison.OrdinalIgnoreCase)
                        && property.Value.ValueKind == JsonValueKind.String
                        && string.Equals(property.Value.GetString(), "HostedReader", StringComparison.OrdinalIgnoreCase));
                    AzureInventoryCaptureMethod captureMethod = usesHostedReader
                        ? AzureInventoryCaptureMethod.HostedReader
                        : AzureInventoryCaptureMethod.CustomerScript;

                    AzureInventorySnapshotMaterializeResult materialized = await _inventorySnapshotMaterializer.TryMaterializePackageAsync(
                        scope,
                        createdSnapshotId,
                        packageId,
                        zipBytes,
                        captureMethod,
                        manifest.ScriptVersion,
                        ct);
                    if (materialized.Succeeded)
                        snapshotId = createdSnapshotId;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(
                    ex,
                    "Azure extractor ingest succeeded but inventory snapshot header creation failed for PackageId={PackageId}.",
                    packageId);
            }

            if (runId is { } mergedRunGuid)
            {
                try { await TryAttachEvidenceBundleAsync(mergedRunGuid, record, ct); }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(ex, "Azure extractor ingest succeeded but evidence bundle attachment failed for RunId={RunId:N}.", mergedRunGuid);
                }
            }
            await _auditService.LogAsync(new AuditEvent
            {
                EventType = AuditEventTypes.AzureExtractorPackageIngestSucceeded,
                ActorUserId = context.Actor, ActorUserName = context.Actor,
                TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId, RunId = runId,
                DataJson = JsonSerializer.Serialize(new { packageId, citation = AzureExtractorCitationFormatter.FormatCostProofPoint(manifest), manifest.SchemaVersion, manifest.SubscriptionId }, AuditJsonSerializationOptions.Instance),
                CorrelationId = context.CorrelationId,
            }, ct);
            await HeldCheckSecondPassIngestCoordinator.TryRunAfterIngestAsync(
                _heldCheckSecondPassService,
                _logger,
                scope,
                runId,
                HeldCheckInputCode.AzureInventoryZip,
                packageId,
                ct);
            return new AzureExtractorIngestResult
            {
                Succeeded = true,
                PackageId = packageId,
                SnapshotId = snapshotId,
                IsSchemaRejection = false,
            };
        }
    }

    private async Task TryAttachEvidenceBundleAsync(Guid runGuid, AzureExtractorPackageRecord record, CancellationToken ct)
    {
        ScopeContext attachScope = _scopeContextProvider.GetCurrentScope();
        string lookupRunId = AnalysisRunIdCanonicalization.CanonicalRunIdForLookup(runGuid.ToString());
        IReadOnlyList<AgentTask> tasks = await AnalysisRunIdCanonicalization.LoadAgentTasksByRunIdAsync(
            _agentTaskRepository,
            attachScope,
            lookupRunId,
            ct);
        string? bundleRef = tasks.Select(t => t.EvidenceBundleRef?.Trim()).FirstOrDefault(r => !string.IsNullOrWhiteSpace(r));
        if (string.IsNullOrWhiteSpace(bundleRef)) return;
        EvidenceBundle? bundle = await _evidenceBundleRepository.GetForRunAsync(attachScope, runGuid, bundleRef, ct);
        if (bundle is null) return;
        AzureExtractorEvidenceBundleMerger.Merge(bundle, AzureExtractorPackageProvenance.FromRecord(record));
        await _evidenceBundleRepository.UpdateAsync(bundle, ct);
    }
}
