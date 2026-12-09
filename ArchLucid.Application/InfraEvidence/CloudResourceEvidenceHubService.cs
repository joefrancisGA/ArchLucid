using ArchLucid.Application.Architecture;
using ArchLucid.Application.InfraEvidence.Mermaid;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Pagination;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.InfraEvidence;

public sealed class CloudResourceEvidenceHubService(
    ICloudResourceIdentityDirectory identityDirectory,
    IAzureInventorySnapshotRepository snapshotRepository,
    IAzureInventoryDiffRepository diffRepository,
    IAdvisoryTerraformRepresentationRepository terraformRepository,
    IDiagramInfrastructureReconciliationService diagramReconciliationService,
    IProjectScopedOperationalSecurityFindingRepository operationalFindingRepository,
    IProjectScopedRemediationInstanceRepository remediationInstanceRepository,
    IArchitectureDiagramReconciliationRepository reconciliationRepository,
    IAuthorityQueryService authorityQueryService,
    ICloudResourceAuditLineageResolver auditLineageResolver,
    IManifestHashService manifestHashService,
    IInfraEvidenceRunReadAccess? runReadAccess = null,
    TimeProvider? timeProvider = null) : ICloudResourceEvidenceHubService
{
    private const int RecentChangeTake = 25;
    private readonly TimeProvider _clock = timeProvider ?? TimeProvider.System;

    public async Task<CloudResourceEvidenceHubQueryResult> TryGetHubAsync(
        ScopeContext scope,
        Guid cloudResourceId,
        CloudResourceEvidenceHubQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(query);

        if (cloudResourceId == Guid.Empty)
        {
            return new CloudResourceEvidenceHubQueryResult
            {
                Succeeded = false,
                ErrorMessage = "CloudResourceId is required.",
            };
        }

        // The hub is also consumed outside its HTTP controller. Recheck the current
        // run share here before loading the identity, sealed manifest, or run evidence.
        Guid? requestedRunId = query.RunId is Guid candidateRunId && candidateRunId != Guid.Empty
            ? candidateRunId
            : null;

        if (requestedRunId is Guid requestedRun &&
            (runReadAccess is null || !await runReadAccess.CanReadRunAsync(scope, requestedRun, cancellationToken)))
        {
            return new CloudResourceEvidenceHubQueryResult
            {
                Succeeded = false,
                ErrorMessage = "Run was not found in the current project scope.",
            };
        }

        CloudResourceIdentityRecord? identity =
            await identityDirectory.TryGetByCloudResourceIdInScopeAsync(scope, cloudResourceId, cancellationToken);

        if (identity is null || identity.CloudResourceId != cloudResourceId || identity.TenantId != scope.TenantId ||
            identity.WorkspaceId != scope.WorkspaceId || identity.ProjectId != scope.ProjectId)
        {
            return new CloudResourceEvidenceHubQueryResult
            {
                Succeeded = false,
                ErrorMessage = "Cloud resource was not found in the current project scope.",
            };
        }

        if (requestedRunId is Guid runId)
        {
            await CloudResourceEvidenceHubSealedManifestHashGuard.EnsureRunSealedOrThrowAsync(
                runId,
                scope,
                authorityQueryService,
                manifestHashService,
                cancellationToken);
        }

        bool explicitSnapshot = query.SnapshotId.GetValueOrDefault() != Guid.Empty;
        // A review without a snapshot pin must not silently use today's inventory.
        Guid snapshotId = explicitSnapshot
            ? query.SnapshotId.GetValueOrDefault()
            : requestedRunId is null ? identity.LastSeenSnapshotId.GetValueOrDefault() : Guid.Empty;
        AzureInventorySnapshotRecord? snapshot = null;

        if (snapshotId != Guid.Empty)
        {
            snapshot = await snapshotRepository.TryGetBySnapshotIdAsync(scope, snapshotId, cancellationToken);

            if (snapshot is null || snapshot.SnapshotId != snapshotId || snapshot.TenantId != scope.TenantId ||
                snapshot.WorkspaceId != scope.WorkspaceId || snapshot.ProjectId != scope.ProjectId)
            {
                if (explicitSnapshot)
                {
                    return new CloudResourceEvidenceHubQueryResult
                    {
                        Succeeded = false,
                        ErrorMessage = "Snapshot was not found in the current project scope.",
                    };
                }

                snapshotId = Guid.Empty;
            }
        }

        if (snapshotId != Guid.Empty)
        {
            await InfraEvidenceSnapshotSealedManifestHashGuard.EnsureRunCitedSnapshotSealedOrThrowAsync(
                scope,
                snapshotId,
                reconciliationRepository,
                authorityQueryService,
                manifestHashService,
                (runId, ct) => runReadAccess?.CanReadRunAsync(scope, runId, ct) ?? Task.FromResult(false),
                cancellationToken);

            if (!explicitSnapshot)
            {
                InventorySnapshotFreshness.EnsureCurrent(
                    snapshot?.CapturedUtc, _clock.GetUtcNow(), ArchitectureInventorySnapshotFreshness.StaleAfter);
            }
        }

        (int page, int pageSize) = PaginationDefaults.Normalize(query.Page, query.PageSize);
        ResourceHubSlice? resourceSlice = snapshotId != Guid.Empty
            ? await LoadResourceHubSliceAsync(
                scope,
                snapshotId,
                cloudResourceId,
                identity.ExternalResourceIdNormalized,
                cancellationToken)
            : null;

        CloudResourceCurrentConfigurationSection? currentConfiguration = resourceSlice?.CurrentConfiguration;
        AzureInventoryResourceRecord? selectedResource = resourceSlice?.ResourceRow;

        (string? terraformAddress, string? terraformGenerationMethod) =
            await ResolveTerraformMappingAsync(scope, snapshotId, cloudResourceId, cancellationToken);

        DiagramInfrastructureCorrespondenceRow? diagramCorrespondence =
            await ResolveDiagramCorrespondenceAsync(
                scope,
                requestedRunId,
                snapshotId,
                cloudResourceId,
                cancellationToken);

        IReadOnlyList<OperationalSecurityFindingRecord> operationalPage;
        int operationalTotal;
        (operationalPage, operationalTotal) =
            await operationalFindingRepository.ListByCloudResourceIdPagedInScopeAsync(
                scope.ToProjectScopeKey(),
                cloudResourceId,
                page,
                pageSize,
                cancellationToken);

        List<CloudResourceEvidenceFindingHubItem> architectureItems =
            await ResolveArchitectureFindingsAsync(
                scope,
                requestedRunId,
                identity.ExternalResourceIdNormalized,
                diagramCorrespondence,
                cancellationToken);

        IReadOnlyList<RemediationInstanceRecord> remediationPage;
        int remediationTotal;
        (remediationPage, remediationTotal) =
            await remediationInstanceRepository.ListByCloudResourceIdPagedInScopeAsync(
                scope.ToProjectScopeKey(),
                cloudResourceId,
                page,
                pageSize,
                cancellationToken);

        List<CloudResourceInventoryChangeSummary> recentChanges =
            await ResolveRecentChangesAsync(
                scope,
                selectedResource?.SubscriptionId ?? identity.SubscriptionOrAccountId,
                snapshotId,
                cloudResourceId,
                cancellationToken);

        CloudResourceAuditLineageLink auditLineageLink = await auditLineageResolver.ResolveAsync(
            scope,
            cloudResourceId,
            query,
            cancellationToken);
        List<CloudResourceEvidencePointer> evidencePointers = BuildEvidencePointers(
            query,
            recentChanges,
            diagramCorrespondence is not null);

        CloudResourceEvidenceHubResponse hub = new()
        {
            CloudResourceId = cloudResourceId,
            ExternalResourceId = identity.ExternalResourceIdNormalized,
            ResourceType = string.IsNullOrWhiteSpace(selectedResource?.ResourceType)
                ? identity.ResourceType
                : selectedResource.ResourceType,
            CurrentConfiguration = currentConfiguration,
            AiWorkloadExposure = resourceSlice?.AiWorkloadExposure,
            TerraformAddress = terraformAddress,
            TerraformGenerationMethod = terraformGenerationMethod,
            DiagramCorrespondence = diagramCorrespondence,
            OperationalSecurityFindings = BuildFindingStreamPage(
                CloudResourceEvidenceFindingStreamKinds.OperationalSecurity,
                CloudResourceEvidenceFindingStreamLabels.OperationalSecurity,
                operationalPage.Select(MapOperationalFinding).ToList(),
                page,
                pageSize,
                operationalTotal),
            ArchitectureReviewFindings = BuildFindingStreamPage(
                CloudResourceEvidenceFindingStreamKinds.ArchitectureReview,
                CloudResourceEvidenceFindingStreamLabels.ArchitectureReview,
                architectureItems.Skip(PaginationDefaults.ToSkip(page, pageSize)).Take(pageSize).ToList(),
                page,
                pageSize,
                architectureItems.Count),
            RemediationInstances = BuildRemediationPage(remediationPage, page, pageSize, remediationTotal),
            RbacAssignments = resourceSlice?.RbacAssignments ?? [],
            NetworkRelationships = resourceSlice?.NetworkRelationships ?? [],
            RecentChanges = recentChanges,
            AuditLineageLink = auditLineageLink,
            EvidencePointers = evidencePointers,
        };

        return new CloudResourceEvidenceHubQueryResult
        {
            Succeeded = true,
            Hub = hub,
        };
    }

    private async Task<ResourceHubSlice?> LoadResourceHubSliceAsync(
        ScopeContext scope,
        Guid snapshotId,
        Guid cloudResourceId,
        string externalResourceId,
        CancellationToken cancellationToken)
    {
        (IReadOnlyList<AzureInventoryResourceRecord> Items, int TotalCount)? pagedResources =
            await snapshotRepository.ListResourcesBySnapshotIdPagedAsync(
                scope,
                snapshotId,
                1,
                1,
                cloudResourceId,
                cancellationToken);

        if (pagedResources is null)
            return null;

        AzureInventoryResourceRecord? resourceRow = pagedResources.Value.Items.FirstOrDefault();

        if (resourceRow is null)
        {
            return new ResourceHubSlice
            {
                ResourceRow = null,
                CurrentConfiguration = null,
                RbacAssignments = [],
                NetworkRelationships = [],
            };
        }

        IReadOnlyList<AzureInventoryResourcePropertyReadModel> properties =
            await snapshotRepository.ListResourcePropertiesByResourceRowIdAsync(
                scope,
                snapshotId,
                resourceRow.ResourceRowId,
                cancellationToken);

        IReadOnlyList<AzureInventoryTagReadModel> tags =
            await snapshotRepository.ListResourceTagsByResourceRowIdAsync(
                scope,
                snapshotId,
                resourceRow.ResourceRowId,
                cancellationToken);

        CloudResourceCurrentConfigurationSection currentConfiguration =
            MapCurrentConfiguration(snapshotId, resourceRow, properties, tags);

        IReadOnlyList<AzureInventoryResourceRecord>? visibilityRows =
            await snapshotRepository.ListResourceVisibilityRowsBySnapshotIdAsync(scope, snapshotId, cancellationToken);

        HashSet<string> visibleArmIds = visibilityRows is null
            ? AzureInventoryVisibleSnapshotProjection.BuildVisibleArmIdSet(
                AzureInventoryVisibleSnapshotProjection.FilterVisibleResources([]))
            : AzureInventoryVisibleSnapshotProjection.BuildVisibleArmIdSet(
                AzureInventoryVisibleSnapshotProjection.FilterVisibleResources(visibilityRows));

        IReadOnlyList<AzureInventoryResourceRelationshipReadModel> touchingRelationships =
            await snapshotRepository.ListRelationshipsTouchingAzureResourceIdAsync(
                scope,
                snapshotId,
                externalResourceId,
                cancellationToken);

        List<AzureInventoryResourceRelationshipReadModel> visibleRelationships =
            AzureInventoryVisibleSnapshotProjection.FilterVisibleRelationships(touchingRelationships, visibleArmIds);

        IReadOnlyList<AzureInventoryRoleAssignmentReadModel> roleAssignments =
            await snapshotRepository.ListRoleAssignmentsForAzureResourceScopeAsync(
                scope,
                snapshotId,
                externalResourceId,
                cancellationToken);

        CloudResourceAiWorkloadExposureSection? aiWorkloadExposure =
            CloudResourceAiWorkloadExposureMapper.TryMap(resourceRow, visibleRelationships);

        return new ResourceHubSlice
        {
            ResourceRow = resourceRow,
            CurrentConfiguration = currentConfiguration,
            AiWorkloadExposure = aiWorkloadExposure,
            RbacAssignments = MapRbacAssignments(roleAssignments, externalResourceId),
            NetworkRelationships = MapNetworkRelationships(visibleRelationships, externalResourceId),
        };
    }

    private static CloudResourceCurrentConfigurationSection MapCurrentConfiguration(
        Guid snapshotId,
        AzureInventoryResourceRecord resourceRow,
        IReadOnlyList<AzureInventoryResourcePropertyReadModel> properties,
        IReadOnlyList<AzureInventoryTagReadModel> tags)
    {
        Dictionary<string, string> propertyMap = properties
            .Where(row => !row.IsRedacted)
            .GroupBy(row => row.PropertyKey, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().PropertyValue ?? string.Empty, StringComparer.OrdinalIgnoreCase);

        Dictionary<string, string> tagMap = tags
            .GroupBy(row => row.TagKey, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().TagValue ?? string.Empty, StringComparer.OrdinalIgnoreCase);

        return new CloudResourceCurrentConfigurationSection
        {
            SnapshotId = snapshotId,
            AzureResourceId = resourceRow.AzureResourceId,
            ResourceType = resourceRow.ResourceType,
            ResourceGroup = resourceRow.ResourceGroup,
            Region = resourceRow.Region,
            Properties = propertyMap,
            Tags = tagMap,
        };
    }

    private sealed class ResourceHubSlice
    {
        public AzureInventoryResourceRecord? ResourceRow
        {
            get;
            init;
        }

        public CloudResourceCurrentConfigurationSection? CurrentConfiguration
        {
            get;
            init;
        }

        public CloudResourceAiWorkloadExposureSection? AiWorkloadExposure
        {
            get;
            init;
        }

        public List<CloudResourceRbacAssignmentSummary> RbacAssignments
        {
            get;
            init;
        } = [];

        public List<CloudResourceNetworkRelationshipSummary> NetworkRelationships
        {
            get;
            init;
        } = [];
    }

    private async Task<(string? Address, string? GenerationMethod)> ResolveTerraformMappingAsync(
        ScopeContext scope,
        Guid snapshotId,
        Guid cloudResourceId,
        CancellationToken cancellationToken)
    {
        if (snapshotId == Guid.Empty)
            return (null, null);

        AdvisoryTerraformResourceMappingRecord? match =
            await terraformRepository.TryGetMappingByCloudResourceIdAsync(
                scope,
                snapshotId,
                cloudResourceId,
                cancellationToken);

        if (match is null)
            return (null, null);

        return (match.TerraformAddress, match.GenerationMethod.ToString());
    }

    private async Task<DiagramInfrastructureCorrespondenceRow?> ResolveDiagramCorrespondenceAsync(
        ScopeContext scope,
        Guid? runId,
        Guid snapshotId,
        Guid cloudResourceId,
        CancellationToken cancellationToken)
    {
        if (!runId.HasValue || runId.Value == Guid.Empty || snapshotId == Guid.Empty)
            return null;

        DiagramInfrastructureReconciliationResult? reconciliation =
            await diagramReconciliationService.TryGetReconciliationAsync(
                scope,
                runId.Value,
                snapshotId,
                cancellationToken);

        return reconciliation?.Rows.FirstOrDefault(row => row.CloudResourceId == cloudResourceId);
    }

    private async Task<List<CloudResourceEvidenceFindingHubItem>> ResolveArchitectureFindingsAsync(
        ScopeContext scope,
        Guid? runId,
        string externalResourceId,
        DiagramInfrastructureCorrespondenceRow? diagramCorrespondence,
        CancellationToken cancellationToken)
    {
        if (!runId.HasValue || runId.Value == Guid.Empty)
            return [];

        RunDetailDto? detail = await authorityQueryService.GetRunDetailForBuyerSummaryAsync(
            scope,
            runId.Value,
            cancellationToken);

        if (detail?.FindingsSnapshot?.Findings is not { Count: > 0 } findings)
            return [];

        HashSet<string> relatedNodeIds = BuildRelatedNodeIds(detail.GraphSnapshot, externalResourceId, diagramCorrespondence);

        return findings
            .Where(finding => ArchitectureFindingMatchesResource(finding, relatedNodeIds, externalResourceId))
            .Select(MapArchitectureFinding)
            .OrderByDescending(item => item.Severity ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Id, StringComparer.Ordinal)
            .ToList();
    }

    private static HashSet<string> BuildRelatedNodeIds(
        GraphSnapshot? graphSnapshot,
        string externalResourceId,
        DiagramInfrastructureCorrespondenceRow? diagramCorrespondence)
    {
        HashSet<string> nodeIds = new(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(diagramCorrespondence?.DiagramNodeId))
            nodeIds.Add(diagramCorrespondence.DiagramNodeId);

        if (graphSnapshot is null)
            return nodeIds;

        foreach (GraphNode node in graphSnapshot.Nodes)
        {
            if (NodeReferencesResource(node, externalResourceId))
                nodeIds.Add(node.NodeId);
        }

        return nodeIds;
    }

    private static bool NodeReferencesResource(GraphNode node, string externalResourceId)
    {
        if (string.Equals(node.SourceId, externalResourceId, StringComparison.OrdinalIgnoreCase))
            return true;

        foreach (KeyValuePair<string, string> property in node.Properties)
        {
            if (ContainsResourceId(property.Value, externalResourceId))
                return true;
        }

        return ContainsResourceId(node.Label, externalResourceId);
    }

    private static bool ArchitectureFindingMatchesResource(
        Finding finding,
        HashSet<string> relatedNodeIds,
        string externalResourceId)
    {
        if (relatedNodeIds.Count > 0
            && finding.RelatedNodeIds.Any(nodeId => relatedNodeIds.Contains(nodeId)))
        {
            return true;
        }

        if (ContainsResourceId(finding.Title, externalResourceId))
            return true;

        if (ContainsResourceId(finding.Rationale, externalResourceId))
            return true;

        return finding.Properties.Values.Any(value => ContainsResourceId(value, externalResourceId));
    }

    private static bool ContainsResourceId(string? text, string resourceId)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrWhiteSpace(resourceId))
            return false;

        for (int start = 0; start <= text.Length - resourceId.Length;)
        {
            int match = text.IndexOf(resourceId, start, StringComparison.OrdinalIgnoreCase);

            if (match < 0)
                return false;

            int end = match + resourceId.Length;

            if ((match == 0 || !IsResourceIdCharacter(text[match - 1])) && IsResourceIdEnd(text, end))
                return true;

            start = match + 1;
        }

        return false;
    }

    private static bool IsResourceIdEnd(string text, int end)
    {
        if (end == text.Length)
            return true;

        // A dot or colon may be sentence punctuation or part of a longer resource ID.
        char next = text[end];
        return !IsResourceIdCharacter(next)
            && (!(next is '.' or ':') || end + 1 == text.Length || !IsResourceIdCharacter(text[end + 1]));
    }

    private static bool IsResourceIdCharacter(char value) =>
        char.IsLetterOrDigit(value) || value is '/' or '_' or '-' or '%' or '+' or '@' or '~';

    private async Task<List<CloudResourceInventoryChangeSummary>> ResolveRecentChangesAsync(
        ScopeContext scope,
        string? subscriptionId,
        Guid snapshotId,
        Guid cloudResourceId,
        CancellationToken cancellationToken)
    {
        if (snapshotId == Guid.Empty || string.IsNullOrWhiteSpace(subscriptionId))
            return [];

        Guid? priorSnapshotId = await snapshotRepository.TryGetPriorMaterializedSnapshotIdAsync(
            scope,
            subscriptionId,
            snapshotId,
            cancellationToken);

        if (!priorSnapshotId.HasValue || priorSnapshotId.Value == Guid.Empty)
            return [];

        AzureInventoryDiffSummaryRecord? diffSummary = await diffRepository.TryGetBySnapshotPairAsync(
            scope,
            priorSnapshotId.Value,
            snapshotId,
            cancellationToken);

        if (diffSummary is null)
            return [];

        IReadOnlyList<AzureInventoryChangeRecord> changes =
            await diffRepository.ListChangesByDiffAndCloudResourceAsync(
                scope,
                diffSummary.DiffId,
                cloudResourceId,
                RecentChangeTake,
                cancellationToken);

        return changes
            .Select(change => new CloudResourceInventoryChangeSummary
            {
                ChangeId = change.ChangeId,
                DiffId = change.DiffId,
                SnapshotAId = change.SnapshotAId,
                SnapshotBId = change.SnapshotBId,
                ChangeType = change.ChangeType.ToString(),
                Property = change.Property,
                OldValue = change.OldValue,
                NewValue = change.NewValue,
                RiskClassification = change.RiskClassification,
            })
            .ToList();
    }

    private static List<CloudResourceEvidencePointer> BuildEvidencePointers(
        CloudResourceEvidenceHubQuery query,
        IReadOnlyList<CloudResourceInventoryChangeSummary> recentChanges,
        bool hasDiagramCorrespondence)
    {
        List<CloudResourceEvidencePointer> pointers = [];

        if (recentChanges.Count > 0)
        {
            Guid diffId = recentChanges[0].DiffId;

            pointers.Add(new CloudResourceEvidencePointer
            {
                Kind = "InventoryDiffDriftReport",
                RelativePath = $"/v1/infra-evidence/azure-inventory/diffs/{diffId:D}/drift-report",
            });
        }

        if (hasDiagramCorrespondence
            && query.RunId.HasValue
            && query.SnapshotId.HasValue
            && query.RunId.Value != Guid.Empty
            && query.SnapshotId.Value != Guid.Empty)
        {
            pointers.Add(new CloudResourceEvidencePointer
            {
                Kind = "DiagramReconciliation",
                RelativePath =
                    $"/v1/architecture/runs/{query.RunId.Value:D}/diagrams/reconciliation?snapshotId={query.SnapshotId.Value:D}",
            });
        }

        return pointers;
    }

    private static List<CloudResourceRbacAssignmentSummary> MapRbacAssignments(
        IReadOnlyList<AzureInventoryRoleAssignmentReadModel> roleAssignments,
        string externalResourceId)
    {
        return roleAssignments
            .Where(row => ScopeMatchesResource(row.Scope, externalResourceId))
            .Select(row => new CloudResourceRbacAssignmentSummary
            {
                Scope = row.Scope,
                PrincipalId = row.PrincipalId,
                RoleDefinitionId = row.RoleDefinitionId,
            })
            .ToList();
    }

    private static List<CloudResourceNetworkRelationshipSummary> MapNetworkRelationships(
        IReadOnlyList<AzureInventoryResourceRelationshipReadModel> relationships,
        string externalResourceId)
    {
        return relationships
            .Where(row => string.Equals(row.FromAzureResourceId, externalResourceId, StringComparison.OrdinalIgnoreCase)
                || string.Equals(row.ToAzureResourceId, externalResourceId, StringComparison.OrdinalIgnoreCase))
            .Select(row => new CloudResourceNetworkRelationshipSummary
            {
                RelationshipType = row.RelationshipType,
                FromAzureResourceId = row.FromAzureResourceId,
                ToAzureResourceId = row.ToAzureResourceId,
            })
            .ToList();
    }

    private static bool ScopeMatchesResource(string scope, string externalResourceId)
    {
        return string.Equals(scope, externalResourceId, StringComparison.OrdinalIgnoreCase)
            || scope.StartsWith(externalResourceId + "/", StringComparison.OrdinalIgnoreCase);
    }

    private static CloudResourceEvidenceFindingStreamPage BuildFindingStreamPage(
        string streamKind,
        string streamLabel,
        IReadOnlyList<CloudResourceEvidenceFindingHubItem> pageItems,
        int page,
        int pageSize,
        int totalCount)
    {
        int skip = PaginationDefaults.ToSkip(page, pageSize);

        return new CloudResourceEvidenceFindingStreamPage
        {
            StreamKind = streamKind,
            StreamLabel = streamLabel,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            HasMore = skip + pageItems.Count < totalCount,
            Items = pageItems.ToList(),
        };
    }

    private static CloudResourceRemediationStreamPage BuildRemediationPage(
        IReadOnlyList<RemediationInstanceRecord> pageRows,
        int page,
        int pageSize,
        int totalCount)
    {
        int skip = PaginationDefaults.ToSkip(page, pageSize);
        List<CloudResourceRemediationHubItem> pageItems = pageRows
            .Select(row => new CloudResourceRemediationHubItem
            {
                InstanceId = row.InstanceId,
                PatternKey = row.PatternKey,
                Status = row.Status.ToString(),
            })
            .ToList();

        return new CloudResourceRemediationStreamPage
        {
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            HasMore = skip + pageItems.Count < totalCount,
            Items = pageItems,
        };
    }


    private static CloudResourceEvidenceFindingHubItem MapOperationalFinding(OperationalSecurityFindingRecord row)
        => new()
        {
            StreamKind = CloudResourceEvidenceFindingStreamKinds.OperationalSecurity,
            StreamLabel = CloudResourceEvidenceFindingStreamLabels.OperationalSecurity,
            Id = row.FindingId.ToString("D"),
            Title = row.Title,
            Severity = row.Severity,
            Status = row.Status.ToString(),
        };

    private static CloudResourceEvidenceFindingHubItem MapArchitectureFinding(Finding finding)
        => new()
        {
            StreamKind = CloudResourceEvidenceFindingStreamKinds.ArchitectureReview,
            StreamLabel = CloudResourceEvidenceFindingStreamLabels.ArchitectureReview,
            Id = finding.FindingId,
            Title = finding.Title,
            Severity = finding.Severity.ToString(),
            Status = finding.Classification?.ToString(),
        };
}
