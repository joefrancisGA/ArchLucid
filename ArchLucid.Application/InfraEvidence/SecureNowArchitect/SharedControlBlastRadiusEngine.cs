using ArchLucid.Contracts.Common;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

public sealed class SharedControlBlastRadiusEngine(
    IAzureInventorySnapshotRepository snapshotRepository,
    ISecurityEvidencePathRepository pathRepository,
    IOperationalSecurityFindingIngestService findingIngestService,
    ILogger<SharedControlBlastRadiusEngine> logger) : ISharedControlBlastRadiusEngine
{
    public async Task<PrivilegePathEngineResult> RunAsync(
        ScopeContext scope,
        Guid snapshotId,
        string actorId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (snapshotId == Guid.Empty)
        {
            return Failed("SnapshotId is required.");
        }

        if (string.IsNullOrWhiteSpace(actorId))
        {
            return Failed("ActorId is required.");
        }

        SecureNowAnalysisSnapshot? analysisSnapshot =
            await SecureNowAnalysisRun.LoadAsync(snapshotRepository, scope, snapshotId, cancellationToken);
        AzureInventorySnapshotDetailReadModel? snapshot = analysisSnapshot?.Snapshot;

        if (snapshot is null)
        {
            return Failed("Snapshot was not found in the current tenant scope.");
        }

        IReadOnlyList<SharedControlBlastRadiusCandidate> candidates =
            SharedControlBlastRadiusEnumerator.Enumerate(snapshot, new SharedControlBlastRadiusEngineOptions(), analysisSnapshot);

        if (candidates.Count == 0)
        {
            return new PrivilegePathEngineResult
            {
                Succeeded = true,
                PathsDiscovered = 0,
            };
        }

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();
        List<OperationalSecurityFindingIngestItem> ingestItems = [];
        int pathsPersisted = 0;

        foreach (SharedControlBlastRadiusCandidate candidate in candidates)
        {
            Guid pathId = Guid.NewGuid();
            IReadOnlyList<SecurityEvidencePathHopRecord> hopRecords =
                SharedControlBlastRadiusMaterializer.BuildHopRecords(
                    scope.TenantId,
                    pathId,
                    snapshotId,
                    candidate.Hops);

            SecurityEvidencePathRecord header = new()
            {
                PathId = pathId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                SnapshotId = snapshotId,
                PathKind = PathKind.SharedControlBlastRadius,
                PathConfidenceBand = SecurityEvidencePathConfidenceBandResolver.ResolveWeakestHopBand(hopRecords),
                CreatedUtc = utcNow,
                UpdatedUtc = utcNow,
            };

            SecurityEvidencePathInsertResult insertResult;

            try
            {
                insertResult = await pathRepository.InsertIfNotExistsAsync(header, hopRecords, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(
                    ex,
                    "Shared-control blast-radius path persist failed for SnapshotId={SnapshotId}.",
                    snapshotId);

                continue;
            }

            if (insertResult.Created)
            {
                pathsPersisted++;
            }

            SecurityEvidencePathRecord? persisted = await pathRepository.TryGetByIdAsync(
                scope.TenantId,
                insertResult.PathId,
                cancellationToken);

            byte[] canonicalHash = persisted?.CanonicalHopHashSha256
                                   ?? SecurityEvidencePathCanonicalHash.ComputeSha256(hopRecords);

            PrivilegePathSeverityResult severity = SharedControlBlastRadiusSeverityTable.Resolve(candidate);

            ingestItems.Add(new OperationalSecurityFindingIngestItem
            {
                Provider = CloudProvider.Azure,
                SourceSystem = SecureNowArchitectConstants.SourceSystem,
                SourceFindingId = Convert.ToHexStringLower(canonicalHash),
                PathId = insertResult.PathId,
                CloudResourceId = candidate.ControlCloudResourceId,
                ExternalResourceId = candidate.ControlNodeId,
                ResourceType = candidate.ControlResourceType,
                SubscriptionOrAccountId = snapshot.Header.SubscriptionId,
                ControlId = SecureNowArchitectConstants.SharedControlBlastRadiusControlId,
                ControlFramework = SecureNowArchitectConstants.SourceSystem,
                Title = SharedControlBlastRadiusNarrative.BuildTitle(candidate),
                Description = SharedControlBlastRadiusNarrative.BuildDescription(candidate),
                Severity = severity.Severity,
                BusinessCriticality = severity.BusinessCriticality,
                BlastRadius = severity.BlastRadius,
                Status = OperationalSecurityFindingStatus.Open,
                RawEvidenceReference = $"snapshot:{snapshotId:D}",
                Metadata = new Dictionary<string, string?>
                {
                    ["pathKind"] = PathKind.SharedControlBlastRadius.ToString(),
                    ["sharedControlKind"] = candidate.ControlKind.ToString(),
                    ["dependentCount"] = candidate.DependentCount.ToString(),
                    ["hopCount"] = candidate.Hops.Count.ToString(),
                },
            });
        }

        OperationalSecurityFindingBatchIngestResult ingestResult = await findingIngestService.IngestBatchAsync(
            scope,
            ingestItems,
            actorId,
            cancellationToken);

        return new PrivilegePathEngineResult
        {
            Succeeded = SecureNowFindingIngestOutcome.IsBatchSucceeded(ingestResult),
            ErrorMessage = SecureNowFindingIngestOutcome.PartialFailureMessage(ingestResult),
            PathsDiscovered = candidates.Count,
            PathsPersisted = pathsPersisted,
            FindingsIngested = ingestResult.IngestedCount,
            FindingsDeduplicated = ingestResult.DeduplicatedCount,
        };
    }

    private static PrivilegePathEngineResult Failed(string message) =>
        new()
        {
            Succeeded = false,
            ErrorMessage = message,
        };
}
