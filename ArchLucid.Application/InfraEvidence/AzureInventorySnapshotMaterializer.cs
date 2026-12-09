using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.AzureExtractor;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Application.InfraEvidence.Temporal;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.Temporal;
using ArchLucid.Core.Scoping;

using static ArchLucid.Core.InfraEvidence.Temporal.MaintenanceWindowInstantClassification;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Application.InfraEvidence;

public sealed class AzureInventorySnapshotMaterializer(
    IAzureInventorySnapshotRepository snapshotRepository,
    ICloudResourceIdentityDirectory cloudResourceIdentityDirectory,
    IAzureInventorySnapshotPostMaterializeCoordinator postMaterializeCoordinator,
    ILogger<AzureInventorySnapshotMaterializer> logger,
    IArtifactBlobStore? artifactBlobStore = null,
    SecureNowAnalysisDurableRecovery? durableRecovery = null,
    IOptions<SecureNowArchitectNeighborhoodOptions>? neighborhoodOptions = null,
    IOptions<InventoryChangeDeliveryCheckpointOptions>? deliveryCheckpointOptions = null,
    OperationalSafetyPolicySettings? operationalSafetyPolicySettings = null) : IAzureInventorySnapshotMaterializer
{
    private readonly IArtifactBlobStore? _artifactBlobStore = artifactBlobStore;

    public async Task<AzureInventorySnapshotMaterializeResult> TryMaterializePackageAsync(
        ScopeContext scope,
        Guid snapshotId,
        Guid packageId,
        byte[] packageBytes,
        AzureInventoryCaptureMethod captureMethod,
        string? collectorVersion,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(packageBytes);

        try
        {
            AzureInventorySnapshotRecord? header =
                await snapshotRepository.TryGetBySnapshotIdAsync(scope, snapshotId, cancellationToken);

            if (header is null)
            {
                return new AzureInventorySnapshotMaterializeResult
                {
                    Succeeded = false,
                    ErrorMessage = "Snapshot header was not found in the current scope.",
                };
            }

            using MemoryStream zipStream = new(packageBytes, writable: false);
            zipStream.Position = 0;
            (AzureExtractorNormalizedManifest? manifest, _) =
                AzureExtractorManifestReader.TryReadNormalizedFromZip(zipStream);

            zipStream.Position = 0;
            AzureExtractorPackageInventoryReadResult inventory =
                AzureExtractorPackageInventoryReader.TryReadFromZip(zipStream);

            if (!inventory.Succeeded)
            {
                return new AzureInventorySnapshotMaterializeResult
                {
                    Succeeded = false,
                    CaptureStatus = AzureInventoryCaptureStatus.Failed,
                    ErrorMessage = inventory.Error ?? "Inventory read failed.",
                };
            }

            int forensicArmResourceDocumentCount = inventory.ForensicArmResourceDocumentsFilePresent
                ? inventory.ForensicArmResourceDocuments.Count
                : 0;
            IReadOnlyList<AzureInventoryForensicArmResourceDocumentRow> forensicArmResourceDocuments =
                inventory.ForensicArmResourceDocuments;

            int forensicArmResourceDocumentHydratedCount = forensicArmResourceDocuments.Count(static row =>
                !string.IsNullOrWhiteSpace(row.DocumentJson));

            if (inventory.ForensicArmResourceDocumentsFilePresent
                && _artifactBlobStore is not null)
            {
                forensicArmResourceDocuments =
                    await AzureExtractorForensicArmDocumentBlobHydrator.HydrateAsync(
                        inventory.ForensicArmResourceDocuments,
                        _artifactBlobStore,
                        cancellationToken).ConfigureAwait(false);

                forensicArmResourceDocumentHydratedCount = forensicArmResourceDocuments.Count(static row =>
                    !string.IsNullOrWhiteSpace(row.DocumentJson));

                int missingBlobPayloadCount = forensicArmResourceDocuments.Count(static row =>
                    row.Status == AzureInventoryForensicArmResourceDocumentStatuses.SpilledToArtifactBlob
                    && string.IsNullOrWhiteSpace(row.DocumentJson));

                if (missingBlobPayloadCount > 0)
                {
                    logger.LogWarning(
                        "Forensic ARM documents missing blob payload for {MissingCount} resources on PackageId={PackageId}.",
                        missingBlobPayloadCount,
                        packageId);
                }
            }

            Dictionary<string, AzureInventoryForensicArmResourceDocumentRow> forensicDocumentsByArmId =
                BuildForensicDocumentIndex(forensicArmResourceDocuments);

            List<AzureInventoryResourceRecord> resources = [];
            List<AzureInventoryResourcePropertyWrite> properties = [];
            List<AzureInventoryTagWrite> tags = [];
            List<AzureInventoryUnknownResourceWrite> unknowns = [];
            List<AzureInventoryRoleAssignmentWrite> roleAssignments = [];
            List<AzureInventoryDiagnosticConfigurationWrite> diagnostics = [];
            IReadOnlyDictionary<string, CloudResourceIdentityRecord> identities =
                await cloudResourceIdentityDirectory.UpsertSnapshotBatchAsync(
                    scope, CloudProvider.Azure, snapshotId,
                    inventory.Resources.Select(row => new CloudResourceIdentitySnapshotWrite(
                        ArmResourceIdNormalizer.Normalize(row.AzureResourceId), row.ResourceType,
                        header.SubscriptionId, row.ResourceGroup, row.Location, row.Name,
                        CloudResourceIdentityAiWorkloadKindResolver.ClassifyWireName(row.ResourceType))).ToList(),
                    cancellationToken);

            // Canonical evidence must retain imported resources independently of diagram visibility.
            // Diagram consumers apply AzureInventoryVisibleSnapshotProjection when rendering.

            foreach (AzureExtractorExtendedResourceRow row in inventory.Resources)
            {
                string normalizedArmId = ArmResourceIdNormalizer.Normalize(row.AzureResourceId);
                CloudResourceIdentityRecord identity = identities[normalizedArmId];

                Guid resourceRowId = Guid.NewGuid();

                resources.Add(new AzureInventoryResourceRecord
                {
                    ResourceRowId = resourceRowId,
                    SnapshotId = snapshotId,
                    TenantId = scope.TenantId,
                    CloudResourceId = identity.CloudResourceId,
                    AzureResourceId = normalizedArmId,
                    ResourceType = row.ResourceType,
                    Region = row.Location,
                    ResourceGroup = row.ResourceGroup,
                    SubscriptionId = header.SubscriptionId,
                    ParentResourceId = TryGetParentArmId(normalizedArmId),
                    SourceEvidenceReference = AzureExtractorPackageZipEntryNames.Resources,
                });

                foreach (KeyValuePair<string, string> tag in row.Tags)
                {
                    tags.Add(new AzureInventoryTagWrite
                    {
                        ResourceRowId = resourceRowId,
                        TagKey = tag.Key,
                        TagValue = tag.Value,
                    });
                }

                Dictionary<string, string> mergedProperties =
                    new(row.Properties, StringComparer.OrdinalIgnoreCase);

                if (forensicDocumentsByArmId.TryGetValue(normalizedArmId, out AzureInventoryForensicArmResourceDocumentRow? forensicRow))
                {
                    AzureInventoryForensicArmPropertyAutoFlattener.MergeFromForensicDocument(
                        mergedProperties,
                        row.ResourceType,
                        forensicRow.DocumentJson);
                }

                foreach (KeyValuePair<string, string> property in mergedProperties)
                {
                    if (!AzureInventoryImportedSnapshotPropertyGate.IsAllowedPropertyKey(row.ResourceType, property.Key))
                    {
                        continue;
                    }

                    bool redacted = AzureExtractorSensitivePropertyRedactor.IsSensitiveKey(property.Key)
                        || string.Equals(
                            property.Value,
                            AzureExtractorPackageSecretPathCatalog.Placeholder,
                            StringComparison.Ordinal);

                    properties.Add(new AzureInventoryResourcePropertyWrite
                    {
                        ResourceRowId = resourceRowId,
                        PropertyKey = property.Key,
                        PropertyValue = redacted
                            ? AzureExtractorSensitivePropertyRedactor.RedactValue(property.Value)
                            : property.Value,
                        IsRedacted = redacted,
                    });
                }

                AddBastionSkuNameProperty(row, resourceRowId, properties);

                if (row.IsUnknownType)
                {
                    unknowns.Add(new AzureInventoryUnknownResourceWrite
                    {
                        AzureResourceId = normalizedArmId,
                        ResourceType = row.ResourceType,
                        ResourceGroup = row.ResourceGroup,
                        CappedPropertiesJson = JsonSerializer.Serialize(mergedProperties
                            .Where(property => AzureInventoryImportedSnapshotPropertyGate.IsAllowedPropertyKey(
                                row.ResourceType,
                                property.Key))
                            .ToDictionary(property => property.Key, property => property.Value)),
                        SourceEvidenceReference = AzureExtractorPackageZipEntryNames.Resources,
                    });
                }
            }

            foreach (JsonElement assignment in inventory.RoleAssignments)
            {
                string? scopeValue = TryReadJsonString(assignment, "scope");
                string? principalId = TryReadJsonString(assignment, "principalId");
                string? roleDefinitionId = TryReadJsonString(assignment, "roleDefinitionId");

                if (string.IsNullOrWhiteSpace(scopeValue)
                    || string.IsNullOrWhiteSpace(principalId)
                    || string.IsNullOrWhiteSpace(roleDefinitionId))
                {
                    continue;
                }

                roleAssignments.Add(new AzureInventoryRoleAssignmentWrite
                {
                    Scope = scopeValue,
                    PrincipalId = principalId,
                    RoleDefinitionId = roleDefinitionId,
                    RoleDefinitionName = AzureInventoryBuiltInRoleDefinitionNames.TryResolveFromAssignment(
                        assignment,
                        roleDefinitionId),
                    PimEligibilityKind = TryReadJsonString(assignment, "pimEligibilityKind"),
                    SourceEvidenceReference = AzureExtractorPackageZipEntryNames.RoleAssignments,
                });
            }

            foreach (JsonElement diagnostic in inventory.DiagnosticSettings)
            {
                string? targetId = TryReadJsonString(diagnostic, "targetResourceId")
                                   ?? TryReadJsonString(diagnostic, "resourceId");
                string? name = TryReadJsonString(diagnostic, "name");
                string? workspaceId = TryReadJsonString(diagnostic, "workspaceId")
                                      ?? TryReadJsonString(diagnostic, "workspaceResourceId");

                if (string.IsNullOrWhiteSpace(targetId) || string.IsNullOrWhiteSpace(name))
                    continue;

                diagnostics.Add(new AzureInventoryDiagnosticConfigurationWrite
                {
                    TargetAzureResourceId = ArmResourceIdNormalizer.Normalize(targetId),
                    DiagnosticName = name,
                    WorkspaceResourceId = string.IsNullOrWhiteSpace(workspaceId)
                        ? null
                        : ArmResourceIdNormalizer.Normalize(workspaceId),
                    SourceEvidenceReference = AzureExtractorPackageZipEntryNames.DiagnosticSettings,
                });
            }

            IReadOnlyList<AzureInventoryDefenderSummaryWrite> defenderSummaries =
                DefenderSummaryCompanionMaterializer.Materialize(inventory.DefenderSummary);
            IReadOnlyList<AzureInventoryDefenderPricingWrite> defenderPricings =
                DefenderCompanionMaterializer.MaterializePricings(inventory.DefenderPricings);
            IReadOnlyList<AzureInventoryDefenderScoreControlWrite> defenderScoreControls =
                DefenderCompanionMaterializer.MaterializeScoreControls(inventory.DefenderScoreControls);
            IReadOnlyList<AzureInventoryDefenderAssessmentWrite> defenderAssessments =
                DefenderCompanionMaterializer.MaterializeAssessments(inventory.DefenderAssessments);
            IReadOnlyList<AzureInventoryDefenderAssessmentCountWrite> defenderAssessmentCounts =
                DefenderCompanionMaterializer.MaterializeAssessmentCounts(inventory.DefenderAssessmentCounts);
            IReadOnlyList<AzureInventoryDefenderSecurityContactWrite> defenderSecurityContacts =
                DefenderCompanionMaterializer.MaterializeSecurityContacts(inventory.DefenderSecurityContacts);
            IReadOnlyList<AzureInventoryDefenderGovernanceAssignmentWrite> defenderGovernanceAssignments =
                DefenderFollowOnMaterializer.MaterializeGovernance(inventory.DefenderGovernanceAssignments);
            IReadOnlyList<AzureInventoryDefenderComplianceStandardWrite> defenderComplianceStandards =
                DefenderFollowOnMaterializer.MaterializeComplianceStandards(inventory.DefenderComplianceStandards);
            IReadOnlyList<AzureInventoryDefenderComplianceControlWrite> defenderComplianceControls =
                DefenderFollowOnMaterializer.MaterializeComplianceControls(inventory.DefenderComplianceControls);
            IReadOnlyList<AzureInventoryDefenderAlertWrite> defenderAlerts =
                DefenderFollowOnMaterializer.MaterializeAlerts(inventory.DefenderAlerts);
            IReadOnlyList<AzureInventoryDefenderAttackPathWrite> defenderAttackPaths =
                DefenderFollowOnMaterializer.MaterializeAttackPaths(inventory.DefenderAttackPaths);
            IReadOnlyList<AzureInventoryDefenderVulnerabilityCountWrite> defenderVulnerabilityCounts =
                DefenderFollowOnMaterializer.MaterializeVulnerabilityCounts(inventory.DefenderVulnerabilityCounts);
            IReadOnlyList<AzureInventoryDefenderVulnerabilityFindingWrite> defenderVulnerabilityFindings =
                DefenderFollowOnMaterializer.MaterializeVulnerabilityFindings(inventory.DefenderVulnerabilityFindings);

            AzureInventorySecurityEdgeMaterializeResult securityEdges =
                AzureInventorySecurityEdgeMaterializer.Materialize(
                    inventory.Resources,
                    inventory.RoleAssignments,
                    inventory.NetworkAssociations,
                    inventory.PolicyAssignments,
                    inventory.DiagnosticSettings,
                    inventory.FederatedCredentials,
                    inventory.FederatedCredentialsFilePresent,
                    inventory.EntraGroupMemberships,
                    inventory.EntraGroupMembershipsFilePresent,
                    inventory.EffectiveNetworkControls,
                    inventory.EffectiveNetworkControlsFilePresent,
                    inventory.AdfLinkedServices,
                    inventory.AdfLinkedServicesFilePresent,
                    inventory.AdfDatasets,
                    inventory.AdfDatasetsFilePresent,
                    inventory.AdfPipelineFlows,
                    inventory.AdfPipelineFlowsFilePresent,
                    inventory.AdfTriggers,
                    inventory.AdfTriggersFilePresent,
                    inventory.AdfIntegrationRuntimes,
                    inventory.AdfIntegrationRuntimesFilePresent,
                    inventory.AdfDataflows,
                    inventory.AdfDataflowsFilePresent,
                    inventory.EventGridSubscriptions,
                    inventory.EventGridSubscriptionsFilePresent,
                    inventory.LogicAppConnections,
                    inventory.LogicAppConnectionsFilePresent,
                    inventory.MessagingAssociations,
                    inventory.MessagingAssociationsFilePresent,
                    inventory.PaasChildAssociations,
                    inventory.PaasChildAssociationsFilePresent,
                    inventory.ServiceConnectorLinks,
                    inventory.ServiceConnectorLinksFilePresent,
                    inventory.AppSettingHosts,
                    inventory.AppSettingHostsFilePresent,
                    inventory.DependencyObservations,
                    inventory.DependencyObservationsFilePresent,
                    inventory.SqlDatabasePrincipals,
                    inventory.SqlDatabasePrincipalsFilePresent,
                    inventory.RecoveryServicesProtectedItems,
                    inventory.RecoveryServicesProtectedItemsFilePresent,
                    inventory.ApplicationOwners,
                    inventory.ApplicationOwnersFilePresent,
                    inventory.DirectoryRoleAssignments,
                    inventory.DirectoryRoleAssignmentsFilePresent,
                    inventory.EntraApplicationRegistrations,
                    inventory.GraphAppRoleAssignments,
                    inventory.GraphAppRoleAssignmentsFilePresent);

            AppendRecoveryServicesVaultProtectedItemProperties(
                resources,
                properties,
                inventory.RecoveryServicesProtectedItems);

            IReadOnlyList<AzureInventoryResourceRelationshipWrite> persistableRelationships =
                AzureInventoryIngestRelationshipPolicy.ExcludeHumanDeclaredOnlyEdges(securityEdges.Relationships);

            byte[] contentHash = ComputeContentHash(
                resources,
                persistableRelationships,
                securityEdges.AdfExternalSources);
            IReadOnlyList<string> collectionWarnings = manifest?.CollectionWarnings ?? [];
            string[] completenessWarnings = securityEdges.CompletenessWarnings
                .Concat(collectionWarnings.Where(warning => !string.Equals(warning, SecurityEvidenceAddCredentialAdapterWarnings.EntraOnlyCapturePartial, StringComparison.OrdinalIgnoreCase)))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            bool partialChildEnumeration = collectionWarnings.Contains(
                AzureInventoryPaasChildCompletenessWarningCodes.PartialChildEnumeration,
                StringComparer.OrdinalIgnoreCase);
            bool partialEntraCollection = collectionWarnings.Any(warning =>
                warning.Equals(SecurityEvidenceAddCredentialAdapterWarnings.GraphIncomplete, StringComparison.OrdinalIgnoreCase)
                || warning.Equals(SecurityEvidenceAddCredentialAdapterWarnings.GraphForbidden, StringComparison.OrdinalIgnoreCase)
                || warning.Equals(SecurityEvidenceEntraGroupAdapterWarnings.GraphIncomplete, StringComparison.OrdinalIgnoreCase)
                || warning.Equals(SecurityEvidenceEntraGroupAdapterWarnings.GraphForbidden, StringComparison.OrdinalIgnoreCase));
            // Only the materializer may establish this reason for a partial capture.
            // Unknown or non-identity warnings prevent a scoped override.

            if (resources.Count > 0 && partialEntraCollection && !partialChildEnumeration
                && completenessWarnings.All(SecurityEvidenceAddCredentialAdapterWarnings.IsEntraEvidenceWarning))
            {
                completenessWarnings = [.. completenessWarnings, SecurityEvidenceAddCredentialAdapterWarnings.EntraOnlyCapturePartial];
            }

            bool incompleteCapture = partialChildEnumeration || partialEntraCollection;
            AzureInventoryCaptureStatus status = resources.Count == 0 || incompleteCapture
                ? AzureInventoryCaptureStatus.Partial
                : AzureInventoryCaptureStatus.Succeeded;

            string? subscriptionId = null;
            string? subscriptionName = null;

            if (manifest is not null)
            {
                (subscriptionId, subscriptionName) = AzureInventorySnapshotSubscriptionIdentity.Resolve(
                    header.SubscriptionId,
                    header.SubscriptionName,
                    manifest.SubscriptionId,
                    manifest.SubscriptionName,
                    siblingSubscriptionName: null);
            }

            SecureNowAnalysisRecoveryAdmission? recovery = durableRecovery?.PrepareAdmission(
                neighborhoodOptions?.Value.FullRecompute == true);
            InventoryChangeDeliveryCheckpointWrite? deliveryCheckpoint = null;
            bool deliveryCheckpointEnabled = deliveryCheckpointOptions?.Value.Enabled == true;

            if (deliveryCheckpointEnabled && contentHash.Length > 0)
            {
                deliveryCheckpoint = InventoryChangeDeliveryObservationFactory.ForMaterializedCapture(
                    snapshotId, contentHash, status, subscriptionId, resources.Count);
            }

            IReadOnlyList<AzureAiWorkloadIdentityBindingWrite> aiWorkloadIdentityBindings =
                AzureAiWorkloadIdentityBindingMaterializer.Materialize(resources, persistableRelationships);

            await snapshotRepository.MaterializeSnapshotAsync(
                scope,
                snapshotId,
                new AzureInventorySnapshotMaterializeWriteRequest
                {
                    AnalysisRecovery = recovery,
                    DeliveryCheckpoint = deliveryCheckpoint,
                    CaptureStatus = status,
                    ResourceCount = resources.Count,
                    RelationshipCount = persistableRelationships.Count,
                    CompletenessScore = resources.Count == 0 || incompleteCapture ? 0m : 1.0m,
                    WarningCount = completenessWarnings.Length,
                    CompletenessWarningsJson = AzureInventorySnapshotCompletenessWarningsJson.Serialize(
                        completenessWarnings),
                    ErrorCount = 0,
                    ContentHashSha256 = contentHash,
                    CaptureMethod = captureMethod,
                    CollectorVersion = collectorVersion,
                    SubscriptionId = subscriptionId,
                    SubscriptionName = subscriptionName,
                    Resources = resources,
                    Properties = properties,
                    Relationships = persistableRelationships,
                    AdfExternalSources = securityEdges.AdfExternalSources,
                    RoleAssignments = roleAssignments,
                    Tags = tags,
                    Diagnostics = diagnostics,
                    UnknownResources = unknowns,
                    DefenderSummaries = defenderSummaries,
                    DefenderPricings = defenderPricings,
                    DefenderScoreControls = defenderScoreControls,
                    DefenderAssessments = defenderAssessments,
                    DefenderAssessmentCounts = defenderAssessmentCounts,
                    DefenderSecurityContacts = defenderSecurityContacts,
                    DefenderGovernanceAssignments = defenderGovernanceAssignments,
                    DefenderComplianceStandards = defenderComplianceStandards,
                    DefenderComplianceControls = defenderComplianceControls,
                    DefenderAlerts = defenderAlerts,
                    DefenderAttackPaths = defenderAttackPaths,
                    DefenderVulnerabilityCounts = defenderVulnerabilityCounts,
                    DefenderVulnerabilityFindings = defenderVulnerabilityFindings,
                    AiWorkloadIdentityBindings = aiWorkloadIdentityBindings,
                },
                cancellationToken);

            string analysisOutcome = recovery is null ? AnalysisStageOutcome.NotStarted : "pending";


            if (recovery is null)
            {
                try
                {
                    AzureInventorySnapshotRecord? materializedHeader =
                        await snapshotRepository.TryGetBySnapshotIdAsync(scope, snapshotId, cancellationToken);

                    if (materializedHeader is not null)
                    {
                        await postMaterializeCoordinator.OnSnapshotMaterializedAsync(
                            scope,
                            snapshotId,
                            materializedHeader.SubscriptionId,
                            cancellationToken);
                        analysisOutcome = AnalysisStageOutcome.Succeeded;
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
                {
                    analysisOutcome = ex is AnalysisStageExecutionException stageFailure
                        ? stageFailure.Outcome
                        : AnalysisStageOutcome.Failed;
                    logger.LogWarning(
                        ex,
                        "Azure inventory snapshot was committed but post-materialization analysis ended with {Outcome} for SnapshotId={SnapshotId}.",
                        analysisOutcome,
                        snapshotId);
                }
            }

            InventorySnapshotTemporalReconciliation.Result? temporalReconciliation = null;
            Placement maintenancePlacement = Placement.OutsideAllWindows;
            AzureInventorySnapshotRecord? temporalHeader =
                await snapshotRepository.TryGetBySnapshotIdAsync(scope, snapshotId, cancellationToken);

            if (temporalHeader is not null)
            {
                if (operationalSafetyPolicySettings is not null
                    && MaintenanceCapturePlacementResolver.TryResolveCaptureInstant(temporalHeader, out DateTimeOffset captureInstant))
                {
                    maintenancePlacement = await MaintenanceCapturePlacementResolver.ResolveProjectDefaultAsync(
                        operationalSafetyPolicySettings,
                        captureInstant,
                        cancellationToken);
                }

                temporalReconciliation = await InventorySnapshotTemporalReconciliation.ReconcileAsync(
                    temporalHeader,
                    resources,
                    DecliningTemporalObservationRefreshReader.Instance,
                    TimeProvider.System,
                    maintenancePlacement,
                    cancellationToken);

                logger.LogDebug(
                    "Scoped snapshot temporal coherence {Band} ({Reason}) recollection {Disposition} attempts={Attempts} for SnapshotId={SnapshotId}.",
                    temporalReconciliation.Coherence.Band,
                    temporalReconciliation.Coherence.Reason,
                    temporalReconciliation.Receipt.RecollectionDisposition,
                    temporalReconciliation.Receipt.RecollectionAttempts,
                    snapshotId);
            }

            return new AzureInventorySnapshotMaterializeResult
            {
                Succeeded = true,
                CaptureStatus = status,
                PostMaterializationAnalysisOutcome = analysisOutcome,
                ResourceCount = resources.Count,
                RelationshipCount = persistableRelationships.Count,
                ContentHashSha256 = contentHash,
                ScopedSnapshotTemporalCoherenceBand = temporalReconciliation?.Coherence.Band.ToString(),
                ScopedSnapshotTemporalCoherenceReason = temporalReconciliation?.Coherence.Reason,
                TemporalRecollectionDisposition = temporalReconciliation?.Receipt.RecollectionDisposition,
                TemporalRecollectionAttempts = temporalReconciliation?.Receipt.RecollectionAttempts,
                MaintenanceCapturePlacement = temporalHeader is null ? null : maintenancePlacement.ToString(),
                ForensicArmResourceDocumentCount = forensicArmResourceDocumentCount,
                ForensicArmResourceDocumentHydratedCount = forensicArmResourceDocumentHydratedCount,
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Azure inventory snapshot materialize failed for SnapshotId={SnapshotId}.", snapshotId);

            return new AzureInventorySnapshotMaterializeResult
            {
                Succeeded = false,
                CaptureStatus = AzureInventoryCaptureStatus.Failed,
                ErrorMessage = ex.Message,
            };
        }
    }

    private static Dictionary<string, AzureInventoryForensicArmResourceDocumentRow> BuildForensicDocumentIndex(
        IReadOnlyList<AzureInventoryForensicArmResourceDocumentRow> rows)
    {
        Dictionary<string, AzureInventoryForensicArmResourceDocumentRow> index =
            new(StringComparer.OrdinalIgnoreCase);

        foreach (AzureInventoryForensicArmResourceDocumentRow row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.ResourceId))
            {
                continue;
            }

            string normalized = ArmResourceIdNormalizer.Normalize(row.ResourceId);
            index[normalized] = row;
        }

        return index;
    }

    private static byte[] ComputeContentHash(
        IReadOnlyList<AzureInventoryResourceRecord> resources,
        IReadOnlyList<AzureInventoryResourceRelationshipWrite> relationships,
        IReadOnlyList<AzureInventoryAdfExternalSourceWrite> adfExternalSources)
    {
        StringBuilder builder = new();

        foreach (AzureInventoryResourceRecord resource in resources.OrderBy(r => r.AzureResourceId, StringComparer.Ordinal))
        {
            builder.Append(resource.AzureResourceId)
                .Append('|')
                .Append(resource.ResourceType)
                .Append(';');
        }

        foreach (AzureInventoryResourceRelationshipWrite relationship in relationships
                     .OrderBy(r => r.FromAzureResourceId, StringComparer.Ordinal)
                     .ThenBy(r => r.ToAzureResourceId, StringComparer.Ordinal)
                     .ThenBy(r => r.RelationshipType, StringComparer.Ordinal)
                     .ThenBy(r => r.ProvenanceKind))
        {
            builder.Append(relationship.FromAzureResourceId)
                .Append('>')
                .Append(relationship.ToAzureResourceId)
                .Append('|')
                .Append(relationship.RelationshipType)
                .Append('|')
                .Append((int)relationship.ProvenanceKind)
                .Append(';');
        }

        foreach (AzureInventoryAdfExternalSourceWrite source in adfExternalSources
                     .OrderBy(source => source.ExternalNodeKey, StringComparer.Ordinal))
        {
            builder.Append(source.ExternalNodeKey)
                .Append('|')
                .Append(source.LinkedServiceType)
                .Append('|')
                .Append(source.TargetHost)
                .Append('|')
                .Append(source.FactoryResourceId)
                .Append('|')
                .Append(source.IntegrationRuntimeName)
                .Append('|')
                .Append(source.HostInKeyVault)
                .Append('|')
                .Append(source.KeyVaultResourceId)
                .Append(';');
        }

        return SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));
    }

    private static void AddBastionSkuNameProperty(
        AzureExtractorExtendedResourceRow row,
        Guid resourceRowId,
        List<AzureInventoryResourcePropertyWrite> properties)
    {
        if (string.IsNullOrWhiteSpace(row.SkuName)
            || !row.ResourceType.Contains("bastionHosts", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (properties.Any(property =>
                property.ResourceRowId == resourceRowId
                && property.PropertyKey.Equals(
                    InventoryDiagramOrphanedStatePropertyKeys.SkuName,
                    StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        properties.Add(new AzureInventoryResourcePropertyWrite
        {
            ResourceRowId = resourceRowId,
            PropertyKey = InventoryDiagramOrphanedStatePropertyKeys.SkuName,
            PropertyValue = row.SkuName.Trim(),
            IsRedacted = false,
        });
    }

    private static void AppendRecoveryServicesVaultProtectedItemProperties(
        IReadOnlyList<AzureInventoryResourceRecord> resources,
        List<AzureInventoryResourcePropertyWrite> properties,
        IReadOnlyList<AzureInventoryRecoveryServicesProtectedItemRow> protectedItems)
    {
        if (protectedItems.Count == 0)
        {
            return;
        }

        Dictionary<string, Guid> vaultRowIdsByArmId = resources
            .Where(resource => string.Equals(
                resource.ResourceType,
                AzureInventoryRecoveryServices.VaultResourceType,
                StringComparison.OrdinalIgnoreCase))
            .GroupBy(resource => ArmResourceIdNormalizer.Normalize(resource.AzureResourceId), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().ResourceRowId, StringComparer.OrdinalIgnoreCase);

        foreach (IGrouping<string, AzureInventoryRecoveryServicesProtectedItemRow> vaultGroup in protectedItems
                     .GroupBy(item => ArmResourceIdNormalizer.Normalize(item.VaultResourceId), StringComparer.OrdinalIgnoreCase))
        {
            if (!vaultRowIdsByArmId.TryGetValue(vaultGroup.Key, out Guid vaultRowId))
            {
                continue;
            }

            List<AzureInventoryRecoveryServicesProtectedItemRow> succeededItems = vaultGroup
                .Where(item => item.CollectionStatus.Equals(
                    AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (succeededItems.Count == 0)
            {
                continue;
            }

            properties.Add(new AzureInventoryResourcePropertyWrite
            {
                ResourceRowId = vaultRowId,
                PropertyKey = AzureInventoryRecoveryServices.ProtectedItemsPropertyKey,
                PropertyValue = JsonSerializer.Serialize(succeededItems),
                IsRedacted = false,
            });
        }
    }

    private static string? TryGetParentArmId(string normalizedArmId)
    {
        if (!ArmResourceIdNormalizer.TryGetParentResourceId(normalizedArmId, out string parentResourceId))
        {
            return null;
        }

        return parentResourceId;
    }

    private static string? TryReadJsonString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement value) || value.ValueKind is JsonValueKind.Null)
            return null;

        return value.ValueKind is JsonValueKind.String ? value.GetString() : value.GetRawText().Trim('"');
    }
}
