using ArchLucid.Contracts.Common;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

public sealed class PrivilegePathEngine(
    IAzureInventorySnapshotRepository snapshotRepository,
    ISecurityEvidencePathRepository pathRepository,
    IOperationalSecurityFindingIngestService findingIngestService,
    ISecurityAssetAssertionRepository assertionRepository,
    ILogger<PrivilegePathEngine> logger,
    ISecurityEvidencePathSearchCoverageRepository searchCoverageRepository) : IPrivilegePathEngine
{
    public async Task<PrivilegePathEngineResult> RunAsync(
        ScopeContext scope,
        Guid snapshotId,
        string actorId,
        CancellationToken cancellationToken = default,
        SecureNowArchitectEngineRunScope? runScope = null,
        PrivilegePathEngineOptions? options = null)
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

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();
        ProjectScopeKey projectScope = ProjectScopeKey.From(scope);
        IReadOnlyList<SecurityAssetAssertionRecord> assertions =
            await assertionRepository.ListByScopeAsync(projectScope, cancellationToken);

        InventoryPrivilegePathGraphSnapshot graph = InventoryPrivilegePathGraph.Build(
            snapshot,
            analysisSnapshot,
            assertions,
            utcNow);
        bool continuationEnabled = options is null;
        PrivilegePathEngineOptions resolvedOptions = options ?? new PrivilegePathEngineOptions();
        PrivilegePathEnumerationResult enumeration = PrivilegePathEnumerator.EnumerateWithLimits(
            graph,
            resolvedOptions,
            runScope);
        enumeration = SecurityEvidencePathSearchContinuation.ApplyIfNeeded(
            graph,
            enumeration,
            continuationEnabled,
            runScope,
            scope.TenantId,
            snapshotId);
        bool identityCoverageIncomplete = HasIncompleteIdentityEvidence(snapshot.Header);
        IReadOnlyList<SecurityEvidencePathSearchLimitHit> coverageHits = identityCoverageIncomplete
            ? [.. enumeration.LimitHits, new SecurityEvidencePathSearchLimitHit
            {
                Kind = SecurityEvidencePathSearchLimitKind.IncompleteIdentityEvidence,
                LimitValue = 0,
                PathsEmitted = enumeration.Candidates.Count,
            }]
            : enumeration.LimitHits;

        await SecurityEvidencePathSearchCoverageRecorder.ReplaceAsync(
            searchCoverageRepository,
            scope,
            snapshotId,
            SecurityEvidencePathSearchEngineNames.Privilege,
            coverageHits,
            cancellationToken);
        IReadOnlyList<PrivilegePathCandidate> candidates = enumeration.Candidates;

        if (candidates.Count == 0)
        {
            return new PrivilegePathEngineResult
            {
                Succeeded = true,
                PathsDiscovered = 0,
                IdentityEvidenceIncomplete = identityCoverageIncomplete,
            };
        }

        List<OperationalSecurityFindingIngestItem> ingestItems = [];
        IReadOnlyList<AiDeclaredInfluenceBinding> declaredInfluenceBindings = graph.DeclaredInfluenceBindings;
        List<SecurityEvidencePathWithHops> pathWrites = [];

        foreach (PrivilegePathCandidate candidate in candidates)
        {
            Guid pathId = Guid.NewGuid();
            IReadOnlyList<PrivilegePathEdge> hopsForPersist = PrivilegePathDeclaredInfluenceHopAugmenter.BuildPersistedHops(
                candidate,
                snapshot,
                declaredInfluenceBindings);
            IReadOnlyList<SecurityEvidencePathHopRecord> hopRecords =
                PrivilegePathMaterializer.BuildHopRecords(
                    scope.TenantId, pathId, snapshotId, hopsForPersist, graph.ResourcesByArmId);

            SecurityEvidencePathRecord header = new()
            {
                PathId = pathId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                SnapshotId = snapshotId,
                PathKind = PathKind.Privilege,
                PathConfidenceBand = SecurityEvidencePathConfidenceBandResolver.ResolveWeakestHopBand(hopRecords),
                CreatedUtc = utcNow,
                UpdatedUtc = utcNow,
            };

            pathWrites.Add(new(header, hopRecords));
        }

        IReadOnlyList<SecurityEvidencePathInsertResult> insertResults;
        try
        {
            insertResults = await pathRepository.InsertBatchIfNotExistsAsync(pathWrites, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Privilege path batch persist failed for SnapshotId={SnapshotId}.", snapshotId);
            return Failed("Privilege path batch persist failed.");
        }
        int pathsPersisted = insertResults.Count(result => result.Created);
        for (int index = 0; index < candidates.Count; index++)
        {
            PrivilegePathCandidate candidate = candidates[index];
            SecurityEvidencePathInsertResult insertResult = insertResults[index];
            byte[] canonicalHash = SecurityEvidencePathCanonicalHash.ComputeSha256(pathWrites[index].Hops);

            Dictionary<string, string?> metadata = new()
            {
                ["pathKind"] = PathKind.Privilege.ToString(),
                ["hopCount"] = pathWrites[index].Hops.Count.ToString(),
                ["identityEvidenceIncomplete"] = identityCoverageIncomplete ? "true" : "false",
            };

            string? publisherReview = EventGridPublisherPrivilegeReview.Evaluate(candidate);
            metadata["eventGridPublisherReview"] = publisherReview;

            AiAgentExposureFindingProjector.ApplyToPrivilegePath(metadata, candidate, snapshot);
            AiDeclaredInfluenceFindingProjector.ApplyToPrivilegePath(
                metadata,
                candidate,
                snapshot,
                declaredInfluenceBindings);

            bool retrievalIndexAclInsufficient = metadata.ContainsKey(
                SecureNowArchitectConstants.AiRetrievalStoreIndexAclInsufficientMetadataKey);

            PrivilegePathSeverityResult severity = PrivilegePathSeverityTable.Resolve(
                candidate.EffectiveRoleName,
                candidate.HasInsufficientEvidenceHop || retrievalIndexAclInsufficient,
                candidate.ScopeTaggedProduction);

            string description = PrivilegePathNarrative.BuildDescription(candidate);

            if (publisherReview is not null)
                description += " " + EventGridPublisherPrivilegeReview.Describe(publisherReview);

            description = AiRetrievalStoreWriteExposureNarrative.AugmentDescription(
                description,
                metadata,
                candidate,
                snapshot);

            description = AiDeclaredInfluenceExposureNarrative.AugmentDescription(description, metadata);

            string title = PrivilegePathNarrative.BuildTitle(candidate);
            title = AiAgentExposureFindingProjector.AugmentTitleWhenAiExposure(title, metadata);
            title = AiRetrievalStoreWriteExposureNarrative.AugmentTitle(title, metadata);
            title = AiDeclaredInfluenceExposureNarrative.AugmentTitle(title, metadata);

            ingestItems.Add(new OperationalSecurityFindingIngestItem
            {
                Provider = CloudProvider.Azure,
                SourceSystem = SecureNowArchitectConstants.SourceSystem,
                SourceFindingId = Convert.ToHexStringLower(canonicalHash),
                PathId = insertResult.PathId,
                CloudResourceId = candidate.TerminalCloudResourceId,
                ExternalResourceId = candidate.TerminalScopeNodeId,
                ResourceType = candidate.TerminalResourceType,
                SubscriptionOrAccountId = snapshot.Header.SubscriptionId,
                ControlId = SecureNowArchitectConstants.PrivilegePathControlId,
                ControlFramework = SecureNowArchitectConstants.SourceSystem,
                Title = title,
                Description = description,
                Severity = severity.Severity,
                BusinessCriticality = severity.BusinessCriticality,
                BlastRadius = severity.BlastRadius,
                Status = OperationalSecurityFindingStatus.Open,
                RawEvidenceReference = $"snapshot:{snapshotId:D}",
                Metadata = metadata,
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
            IdentityEvidenceIncomplete = identityCoverageIncomplete,
            PathsPersisted = pathsPersisted,
            FindingsIngested = ingestResult.IngestedCount,
            FindingsDeduplicated = ingestResult.DeduplicatedCount,
        };
    }

    private static bool HasIncompleteIdentityEvidence(AzureInventorySnapshotRecord header)
    {
        IReadOnlyList<string> warnings = AzureInventorySnapshotCompletenessWarningsJson.Deserialize(header.CompletenessWarningsJson);
        return header.CaptureStatus != AzureInventoryCaptureStatus.Succeeded
            || header.ErrorCount != 0
            || header.WarningCount != warnings.Count
            || (!string.IsNullOrWhiteSpace(header.CompletenessWarningsJson) && warnings.Count == 0)
            || warnings.Any(SecurityEvidenceAddCredentialAdapterWarnings.IsEntraEvidenceWarning);
    }

    private static PrivilegePathEngineResult Failed(string message) =>
        new()
        {
            Succeeded = false,
            ErrorMessage = message,
        };
}
