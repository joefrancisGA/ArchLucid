using ArchLucid.Core.AzureExtractor;

using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace ArchLucid.Integrations.AzureExtractor;

/// <summary>
///     Builds schema v1 Azure extractor ZIP bytes matching the PowerShell collector layout.
/// </summary>
public static class HostedAzureExtractorZipBuilder
{
    private const int SchemaVersion = AzureExtractorZipSchema.Version2;

    private const string HostedScriptVersion = "hosted-1.0.0";

    private static readonly JsonSerializerOptions SerializerOptions =
        new()
        {
            WriteIndented = true
        };

    public static byte[] BuildZip(
        string? subscriptionId,
        IReadOnlyList<HostedAzureArmResourceRecord> resources,
        bool includeCostRequested,
        DateTimeOffset collectionTimestampUtc,
        string? subscriptionName = null,
        IReadOnlyList<AzureInventoryEntraGroupMembershipRow>? entraGroupMemberships = null,
        IReadOnlyList<HostedAzureArmRoleAssignmentRecord>? roleAssignments = null,
        IReadOnlyList<HostedAzureArmNetworkAssociationRecord>? networkAssociations = null,
        IReadOnlyList<HostedAzureArmFederatedCredentialRecord>? federatedCredentials = null,
        string? managementGroupId = null,
        IReadOnlyList<HostedAzureArmPolicyAssignmentRecord>? policyAssignments = null,
        IReadOnlyList<HostedAzureArmDiagnosticSettingRecord>? diagnosticSettings = null,
        IReadOnlyList<HostedAzureArmDefenderSummaryRecord>? defenderSummaries = null,
        IReadOnlyList<HostedAzureArmEffectiveNetworkControlRecord>? effectiveNetworkControls = null,
        IReadOnlyList<AzureInventoryAdfLinkedServiceRow>? adfLinkedServices = null,
        IReadOnlyList<AzureInventoryAdfDatasetRow>? adfDatasets = null,
        IReadOnlyList<AzureInventoryAdfPipelineFlowRow>? adfPipelineFlows = null,
        IReadOnlyList<AzureInventoryAdfTriggerRow>? adfTriggers = null,
        IReadOnlyList<AzureInventoryAdfIntegrationRuntimeRow>? adfIntegrationRuntimes = null,
        IReadOnlyList<AzureInventoryAdfDataflowRow>? adfDataflows = null,
        IReadOnlyList<AzureInventoryEventGridSubscriptionRow>? eventGridSubscriptions = null,
        IReadOnlyList<AzureInventoryLogicAppConnectionRow>? logicAppConnections = null,
        IReadOnlyList<AzureInventoryMessagingAssociationRow>? messagingAssociations = null,
        IReadOnlyList<AzureInventoryPaasChildAssociationRow>? paasChildAssociations = null,
        IReadOnlyList<AzureInventoryServiceConnectorLinkRow>? serviceConnectorLinks = null,
        IReadOnlyList<AzureInventoryAppSettingHostRow>? appSettingHosts = null,
        IReadOnlyList<AzureInventoryRecoveryServicesProtectedItemRow>? recoveryServicesProtectedItems = null,
        IReadOnlyList<AzureInventoryApplicationOwnerRow>? applicationOwners = null,
        IReadOnlyList<AzureInventoryDirectoryRoleAssignmentRow>? directoryRoleAssignments = null,
        IReadOnlyList<AzureInventoryEntraApplicationRegistrationRow>? entraApplicationRegistrations = null,
        IReadOnlyList<AzureInventoryGraphAppRoleAssignmentRow>? graphAppRoleAssignments = null,
        IReadOnlyList<string>? collectionWarnings = null,
        HostedAzureActualCostSummary? actualCostSummary = null,
        HostedAzurePolicyComplianceDocument? policyComplianceDocument = null,
        IReadOnlyList<JsonElement>? policyDefinitionDocuments = null,
        IReadOnlyList<JsonElement>? policyAssignmentDocuments = null,
        IReadOnlyList<HostedAzureArmDefenderPricingRecord>? defenderPricings = null,
        IReadOnlyList<HostedAzureArmDefenderScoreControlRecord>? defenderScoreControls = null,
        IReadOnlyList<HostedAzureArmDefenderAssessmentRecord>? defenderAssessments = null,
        IReadOnlyList<HostedAzureArmDefenderAssessmentCountRecord>? defenderAssessmentCounts = null,
        IReadOnlyList<HostedAzureArmDefenderSecurityContactRecord>? defenderSecurityContacts = null,
        IReadOnlyList<HostedAzureArmDefenderGovernanceRecord>? defenderGovernanceAssignments = null,
        IReadOnlyList<HostedAzureArmDefenderComplianceStandardRecord>? defenderComplianceStandards = null,
        IReadOnlyList<HostedAzureArmDefenderComplianceControlRecord>? defenderComplianceControls = null,
        IReadOnlyList<HostedAzureArmDefenderAlertRecord>? defenderAlerts = null,
        IReadOnlyList<HostedAzureArmDefenderAttackPathRecord>? defenderAttackPaths = null,
        IReadOnlyList<HostedAzureArmDefenderVulnerabilityCountRecord>? defenderVulnerabilityCounts = null,
        IReadOnlyList<HostedAzureArmDefenderVulnerabilityFindingRecord>? defenderVulnerabilityFindings = null,
        HostedAzurePolicyLinkCapture? policyLinks = null,
        IReadOnlyList<AzureInventoryForensicArmResourceDocumentRow>? forensicArmResourceDocuments = null)
    {
        bool hasSubscriptionId = !string.IsNullOrWhiteSpace(subscriptionId);
        bool hasManagementGroupId = !string.IsNullOrWhiteSpace(managementGroupId);

        if (hasSubscriptionId == hasManagementGroupId)
        {
            throw new ArgumentException("Specify exactly one of subscriptionId or managementGroupId.");
        }

        string scope = hasManagementGroupId
            ? $"/providers/Microsoft.Management/managementGroups/{managementGroupId!.Trim()}"
            : $"/subscriptions/{subscriptionId!.Trim()}";
        List<string> switchesUsed = [];

        if (includeCostRequested)
            switchesUsed.Add("IncludeCost");

        Dictionary<string, object?> manifest = new(StringComparer.Ordinal)
        {
            ["schemaVersion"] = SchemaVersion,
            ["scriptVersion"] = HostedScriptVersion,
            ["collectionTimestamp"] = collectionTimestampUtc.ToString("o"),
            ["subscriptionId"] = hasSubscriptionId ? subscriptionId!.Trim() : null,
            ["subscriptionName"] = AzureExtractorSubscriptionDisplayName.Normalize(subscriptionName),
            ["managementGroupId"] = hasManagementGroupId ? managementGroupId!.Trim() : null,
            ["scope"] = scope,
            ["switchesUsed"] = switchesUsed,
            ["azModuleVersion"] = "hosted-extractor",
            ["completenessScore"] = 1.0,
            ["warnings"] = (collectionWarnings ?? []).ToArray(),
            ["errors"] = Array.Empty<string>(),
            ["resourceCount"] = resources.Count(r => !AzureInventoryNeverShowArmTypes.ShouldOmitResource(r.ResourceType, r.ResourceId)),
            ["captureMethod"] = "HostedReader",
            ["collectorVersion"] = HostedScriptVersion,
        };

        if (includeCostRequested)
        {
            manifest["actualCostSummary"] = actualCostSummary is null
                ? null
                : new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["TotalActualCostUsd"] = actualCostSummary.TotalActualCostUsd,
                    ["CurrencyCode"] = actualCostSummary.CurrencyCode,
                    ["BillingPeriod"] = actualCostSummary.BillingPeriod,
                    ["BreakdownByServiceName"] = actualCostSummary.BreakdownByServiceName
                        .Select(static row => new Dictionary<string, object?>(StringComparer.Ordinal)
                        {
                            ["ServiceName"] = row.ServiceName,
                            ["PreTaxCost"] = row.PreTaxCost,
                        })
                        .ToArray(),
                };
        }

        // Omit never-show ARM types from packaged resources while associations may still reference them.
        object[] resourceRows = resources
            .Where(static r => !AzureInventoryNeverShowArmTypes.ShouldOmitResource(r.ResourceType, r.ResourceId))
            .Select(static r => new
            {
                resourceType = r.ResourceType,
                resourceId = r.ResourceId,
                name = r.Name,
                location = r.Location,
                sku = r.Sku,
                tags = r.Tags,
                properties = AzureExtractorPackageSecretPathCatalog.RedactProperties(r.Properties)
            })
            .ToArray<object>();

        manifest["resourceCount"] = resourceRows.Length;

        Dictionary<string, object?> policyCompliance = BuildPolicyCompliancePayload(
            scope,
            collectionTimestampUtc,
            policyComplianceDocument);

        const string readme = """
                              ArchLucid hosted Azure extractor package (Tier 2 — Workload Identity Federation).
                              Generated by ArchLucid's cloud-hosted read-only collector. No customer client secrets cross the boundary.
                              Upload via POST /v1/azure-extractor/upload or the hosted run endpoint.
                              """;

        object[] entraMembershipRows = (entraGroupMemberships ?? [])
            .Select(static row => new
            {
                memberId = row.MemberId,
                groupId = row.GroupId,
                provenanceKind = row.ProvenanceKind.ToString(),
                evidenceHashSha256 = row.EvidenceHashSha256 is null
                    ? null
                    : Convert.ToHexStringLower(row.EvidenceHashSha256),
            })
            .ToArray<object>();

        object[] applicationOwnerRows = (applicationOwners ?? [])
            .Select(static row => new
            {
                appObjectId = row.AppObjectId,
                appId = row.AppId,
                ownerId = row.OwnerId,
                provenanceKind = row.ProvenanceKind.ToString(),
                evidenceHashSha256 = row.EvidenceHashSha256 is null
                    ? null
                    : Convert.ToHexStringLower(row.EvidenceHashSha256),
            })
            .ToArray<object>();

        object[] directoryRoleAssignmentRows = (directoryRoleAssignments ?? [])
            .Select(static row => new
            {
                principalId = row.PrincipalId,
                principalType = row.PrincipalType,
                roleDefinitionId = row.RoleDefinitionId,
                roleDefinitionTemplateId = row.RoleDefinitionTemplateId,
                directoryScopeId = row.DirectoryScopeId,
                roleName = row.RoleName,
                pimEligibilityKind = row.PimEligibilityKind,
                provenanceKind = row.ProvenanceKind.ToString(),
                evidenceHashSha256 = row.EvidenceHashSha256 is null
                    ? null
                    : Convert.ToHexStringLower(row.EvidenceHashSha256),
            })
            .ToArray<object>();

        List<object> graphCompanionRows = [];

        foreach (AzureInventoryEntraApplicationRegistrationRow registration in entraApplicationRegistrations ?? [])
        {
            graphCompanionRows.Add(new
            {
                appObjectId = registration.AppObjectId,
                appId = registration.AppId,
                servicePrincipalObjectId = registration.ServicePrincipalObjectId,
            });
        }

        foreach (AzureInventoryGraphAppRoleAssignmentRow assignment in graphAppRoleAssignments ?? [])
        {
            graphCompanionRows.Add(new
            {
                principalId = assignment.PrincipalId,
                resourceId = assignment.ResourceId,
                appRoleId = assignment.AppRoleId,
                provenanceKind = assignment.ProvenanceKind.ToString(),
                evidenceHashSha256 = assignment.EvidenceHashSha256 is null
                    ? null
                    : Convert.ToHexStringLower(assignment.EvidenceHashSha256),
            });
        }

        object[] roleAssignmentRows = (roleAssignments ?? [])
            .Select(static row => new
            {
                scope = row.Scope,
                principalId = row.PrincipalId,
                principalType = row.PrincipalType,
                roleDefinitionId = row.RoleDefinitionId,
                roleName = row.RoleName,
                pimEligibilityKind = row.PimEligibilityKind,
            })
            .ToArray<object>();

        object[] networkAssociationRows = (networkAssociations ?? [])
            .Select(static row => new
            {
                fromResourceId = row.FromResourceId,
                toResourceId = row.ToResourceId,
                associationType = row.AssociationType,
                ruleName = row.RuleName,
            })
            .ToArray<object>();

        object[] federatedCredentialRows = (federatedCredentials ?? [])
            .Select(static row => new
            {
                issuer = row.Issuer,
                subject = row.Subject,
                principalId = row.PrincipalId,
                appId = row.AppId,
                parentResourceId = row.ParentResourceId,
                credentialName = row.CredentialName,
                provenanceKind = "ObservedFact",
            })
            .ToArray<object>();

        object[] policyAssignmentRows = (policyAssignments ?? [])
            .Select(static row => new
            {
                scope = row.Scope,
                policyDefinitionId = row.PolicyDefinitionId,
                name = row.Name,
                assignmentId = row.AssignmentId,
            })
            .ToArray<object>();

        object[] diagnosticSettingRows = (diagnosticSettings ?? [])
            .Select(static row => new
            {
                targetResourceId = row.TargetResourceId,
                name = row.Name,
                workspaceId = row.WorkspaceId,
                storageAccountId = row.StorageAccountId,
                eventHubAuthorizationRuleId = row.EventHubAuthorizationRuleId,
                logs = row.Logs?.Select(log => new { category = log.Category, categoryGroup = log.CategoryGroup, enabled = log.Enabled }),
            })
            .ToArray<object>();

        object[] defenderSummaryRows = (defenderSummaries ?? [])
            .Select(static row => new
            {
                resourceId = row.ResourceId,
                secureScore = row.SecureScore,
            })
            .ToArray<object>();

        object[] defenderPricingRows = (defenderPricings ?? [])
            .Select(static row => new
            {
                subscriptionId = row.SubscriptionId,
                pricingName = row.PricingName,
                tier = row.Tier,
                extensions = row.Extensions,
            })
            .ToArray<object>();

        object[] defenderScoreControlRows = (defenderScoreControls ?? [])
            .Select(static row => new
            {
                subscriptionId = row.SubscriptionId,
                scoreName = row.ScoreName,
                controlName = row.ControlName,
                displayName = row.DisplayName,
                current = row.CurrentScore,
                max = row.MaxScore,
                percentage = row.Percentage,
                weight = row.Weight,
                unhealthyResourceCount = row.UnhealthyResourceCount,
                healthyResourceCount = row.HealthyResourceCount,
            })
            .ToArray<object>();

        object[] defenderAssessmentRows = (defenderAssessments ?? [])
            .Select(static row => new
            {
                subscriptionId = row.SubscriptionId,
                assessmentKey = row.AssessmentKey,
                displayName = row.DisplayName,
                severity = row.Severity,
                status = row.Status,
                statusCause = row.StatusCause,
                category = row.Category,
                resourceId = row.ResourceId,
            })
            .ToArray<object>();

        object[] defenderAssessmentCountRows = (defenderAssessmentCounts ?? [])
            .Select(static row => new
            {
                subscriptionId = row.SubscriptionId,
                assessmentKey = row.AssessmentKey,
                displayName = row.DisplayName,
                severity = row.Severity,
                healthyCount = row.HealthyCount,
                unhealthyCount = row.UnhealthyCount,
                notApplicableCount = row.NotApplicableCount,
            })
            .ToArray<object>();

        object[] defenderSecurityContactRows = (defenderSecurityContacts ?? [])
            .Select(static row => new
            {
                subscriptionId = row.SubscriptionId,
                collectionStatus = row.CollectionStatus,
                emailCount = row.EmailCount,
                emails = row.Emails,
                alertsToAdmins = row.AlertsToAdmins,
                minimalSeverity = row.MinimalSeverity,
                notificationRoles = row.NotificationRoles,
            })
            .ToArray<object>();

        object[] defenderGovernanceRows = (defenderGovernanceAssignments ?? [])
            .Select(static row => new
            {
                subscriptionId = row.SubscriptionId,
                assessmentKey = row.AssessmentKey,
                resourceId = row.ResourceId,
                owner = row.Owner,
                remediationDueUtc = row.RemediationDueUtc,
                isGracePeriod = row.IsGracePeriod,
                assignmentStatus = row.AssignmentStatus,
            })
            .ToArray<object>();

        object[] defenderComplianceStandardRows = (defenderComplianceStandards ?? [])
            .Select(static row => new
            {
                subscriptionId = row.SubscriptionId,
                standardName = row.StandardName,
                state = row.State,
                passedControlCount = row.PassedControlCount,
                failedControlCount = row.FailedControlCount,
                skippedControlCount = row.SkippedControlCount,
            })
            .ToArray<object>();

        object[] defenderComplianceControlRows = (defenderComplianceControls ?? [])
            .Select(static row => new
            {
                subscriptionId = row.SubscriptionId,
                standardName = row.StandardName,
                controlName = row.ControlName,
                state = row.State,
                failedAssessmentCount = row.FailedAssessmentCount,
            })
            .ToArray<object>();

        object[] defenderAlertRows = (defenderAlerts ?? [])
            .Select(static row => new
            {
                subscriptionId = row.SubscriptionId,
                alertId = row.AlertId,
                displayName = row.DisplayName,
                severity = row.Severity,
                status = row.Status,
                intent = row.Intent,
                alertType = row.AlertType,
                startTimeUtc = row.StartTimeUtc,
                resourceId = row.ResourceId,
            })
            .ToArray<object>();

        object[] defenderAttackPathRows = (defenderAttackPaths ?? [])
            .Select(static row => new
            {
                subscriptionId = row.SubscriptionId,
                attackPathId = row.AttackPathId,
                displayName = row.DisplayName,
                riskLevel = row.RiskLevel,
                entryResourceIds = row.EntryResourceIds,
                targetResourceIds = row.TargetResourceIds,
            })
            .ToArray<object>();

        object[] defenderVulnerabilityCountRows = (defenderVulnerabilityCounts ?? [])
            .Select(static row => new
            {
                subscriptionId = row.SubscriptionId,
                resourceId = row.ResourceId,
                criticalCount = row.CriticalCount,
                highCount = row.HighCount,
                mediumCount = row.MediumCount,
                lowCount = row.LowCount,
            })
            .ToArray<object>();

        object[] defenderVulnerabilityFindingRows = (defenderVulnerabilityFindings ?? [])
            .Select(static row => new
            {
                subscriptionId = row.SubscriptionId,
                resourceId = row.ResourceId,
                severity = row.Severity,
                findingId = row.FindingId,
                displayName = row.DisplayName,
            })
            .ToArray<object>();

        object[] effectiveNetworkControlRows = (effectiveNetworkControls ?? [])
            .Select(static row => new
            {
                nicResourceId = row.NicResourceId,
                kind = row.Kind,
                collectionStatus = row.CollectionStatus,
                effectiveResourceId = row.EffectiveResourceId,
                payloadHashSha256 = row.PayloadHashSha256,
            })
            .ToArray<object>();

        object[] adfLinkedServiceRows = (adfLinkedServices ?? [])
            .Select(static row => new
            {
                factoryResourceId = row.FactoryResourceId,
                linkedServiceResourceId = row.LinkedServiceResourceId,
                linkedServiceName = row.LinkedServiceName,
                linkedServiceType = row.LinkedServiceType,
                targetResourceId = row.TargetResourceId,
                targetHost = row.TargetHost,
                keyVaultResourceId = row.KeyVaultResourceId,
                hostInKeyVault = row.HostInKeyVault,
                integrationRuntimeName = row.IntegrationRuntimeName,
                collectionStatus = row.CollectionStatus,
                warningCode = row.WarningCode,
            })
            .ToArray<object>();

        object[] adfDatasetRows = (adfDatasets ?? [])
            .Select(static row => new
            {
                factoryResourceId = row.FactoryResourceId,
                datasetResourceId = row.DatasetResourceId,
                datasetName = row.DatasetName,
                linkedServiceName = row.LinkedServiceName,
                locationKind = row.LocationKind,
                containerOrFilesystem = row.ContainerOrFilesystem,
                folderPath = row.FolderPath,
                tableName = row.TableName,
                schemaName = row.SchemaName,
                collectionStatus = row.CollectionStatus,
                warningCode = row.WarningCode,
            })
            .ToArray<object>();

        object[] adfPipelineFlowRows = (adfPipelineFlows ?? [])
            .Select(static row => new
            {
                factoryResourceId = row.FactoryResourceId,
                pipelineResourceId = row.PipelineResourceId,
                pipelineName = row.PipelineName,
                activityName = row.ActivityName,
                activityType = row.ActivityType,
                flowDirection = row.FlowDirection,
                datasetName = row.DatasetName,
                collectionStatus = row.CollectionStatus,
                warningCode = row.WarningCode,
            })
            .ToArray<object>();

        object[] adfTriggerRows = (adfTriggers ?? [])
            .Select(static row => new
            {
                factoryResourceId = row.FactoryResourceId,
                triggerResourceId = row.TriggerResourceId,
                triggerName = row.TriggerName,
                triggerType = row.TriggerType,
                pipelineNames = row.PipelineNames,
                sourceResourceId = row.SourceResourceId,
                sourceHost = row.SourceHost,
                scheduleRecurrence = row.ScheduleRecurrence,
                collectionStatus = row.CollectionStatus,
                warningCode = row.WarningCode,
            })
            .ToArray<object>();

        object[] adfIntegrationRuntimeRows = (adfIntegrationRuntimes ?? [])
            .Select(static row => new
            {
                factoryResourceId = row.FactoryResourceId,
                integrationRuntimeResourceId = row.IntegrationRuntimeResourceId,
                name = row.Name,
                kind = row.Kind,
                subnetId = row.SubnetId,
                state = row.State,
                collectionStatus = row.CollectionStatus,
                warningCode = row.WarningCode,
            })
            .ToArray<object>();

        object[] adfDataflowRows = (adfDataflows ?? [])
            .Select(static row => new
            {
                factoryResourceId = row.FactoryResourceId,
                dataflowResourceId = row.DataflowResourceId,
                dataflowName = row.DataflowName,
                sourceLinkedServiceNames = row.SourceLinkedServiceNames,
                sinkLinkedServiceNames = row.SinkLinkedServiceNames,
                collectionStatus = row.CollectionStatus,
                warningCode = row.WarningCode,
            })
            .ToArray<object>();

        object[] eventGridSubscriptionRows = (eventGridSubscriptions ?? [])
            .Select(static row => new
            {
                sourceResourceId = row.SourceResourceId,
                subscriptionName = row.SubscriptionName,
                subscriptionResourceId = row.SubscriptionResourceId,
                destinationResourceId = row.DestinationResourceId,
                destinationHost = row.DestinationHost,
                destinationKind = row.DestinationKind,
                deliveryAuthentication = row.DeliveryAuthentication,
                deliveryUserAssignedIdentityResourceId = row.DeliveryUserAssignedIdentityResourceId,
                deadLetterStatus = row.DeadLetterStatus,
                deadLetterResourceId = row.DeadLetterResourceId,
                deadLetterAuthentication = row.DeadLetterAuthentication,
                deadLetterIdentityResourceId = row.DeadLetterIdentityResourceId,
                collectionStatus = row.CollectionStatus,
                warningCode = row.WarningCode,
            })
            .ToArray<object>();

        object[] logicAppConnectionRows = (logicAppConnections ?? [])
            .Select(static row => new
            {
                workflowResourceId = row.WorkflowResourceId,
                workflowName = row.WorkflowName,
                connectionName = row.ConnectionName,
                connectionResourceId = row.ConnectionResourceId,
                targetResourceId = row.TargetResourceId,
                targetHost = row.TargetHost,
                collectionStatus = row.CollectionStatus,
                warningCode = row.WarningCode,
            })
            .ToArray<object>();

        object[] messagingAssociationRows = (messagingAssociations ?? [])
            .Select(static row => new
            {
                parentResourceId = row.ParentResourceId,
                childResourceId = row.ChildResourceId,
                childName = row.ChildName,
                childType = row.ChildType,
                associationType = row.AssociationType,
                captureStorageAccountId = row.CaptureStorageAccountId,
                forwardToName = row.ForwardToName,
                forwardDeadLetteredMessagesToName = row.ForwardDeadLetteredMessagesToName,
                collectionStatus = row.CollectionStatus,
                warningCode = row.WarningCode,
            })
            .ToArray<object>();

        object[] paasChildAssociationRows = (paasChildAssociations ?? [])
            .Select(static row => new
            {
                parentResourceId = row.ParentResourceId,
                childResourceId = row.ChildResourceId,
                childName = row.ChildName,
                childType = row.ChildType,
                associationType = row.AssociationType,
                collectionStatus = row.CollectionStatus,
                warningCode = row.WarningCode,
            })
            .ToArray<object>();

        object[] serviceConnectorLinkRows = (serviceConnectorLinks ?? [])
            .Select(static row => new
            {
                sourceResourceId = row.SourceResourceId,
                linkerName = row.LinkerName,
                linkerResourceId = row.LinkerResourceId,
                targetResourceId = row.TargetResourceId,
                collectionStatus = row.CollectionStatus,
                warningCode = row.WarningCode,
            })
            .ToArray<object>();

        object[] appSettingHostRows = (appSettingHosts ?? [])
            .Select(static row => new
            {
                siteResourceId = row.SiteResourceId,
                settingName = row.SettingName,
                host = row.Host,
                keyVaultHost = row.KeyVaultHost,
                secretName = row.SecretName,
                collectionStatus = row.CollectionStatus,
                warningCode = row.WarningCode,
            })
            .ToArray<object>();

        object[] recoveryServicesProtectedItemRows = (recoveryServicesProtectedItems ?? [])
            .Select(static row => new
            {
                vaultResourceId = row.VaultResourceId,
                itemKind = row.ItemKind,
                sourceResourceId = row.SourceResourceId,
                targetRegion = row.TargetRegion,
                targetResourceId = row.TargetResourceId,
                collectionStatus = row.CollectionStatus,
                warningCode = row.WarningCode,
            })
            .ToArray<object>();

        IReadOnlyList<AzureInventoryForensicArmResourceDocumentRow> forensicRows =
            forensicArmResourceDocuments ?? [];

        object[] forensicArmResourceDocumentRows = forensicRows
            .Select(static row => new
            {
                resourceId = row.ResourceId,
                resourceType = row.ResourceType,
                captureSource = row.CaptureSource,
                status = row.Status,
                apiVersion = row.ApiVersion,
                document = row.Status == AzureInventoryForensicArmResourceDocumentStatuses.SpilledInPackage
                    ? null
                    : row.DocumentJson,
                packageSpillEntry = row.PackageSpillEntry,
                artifactBlobUri = row.ArtifactBlobUri,
                warningCode = row.WarningCode,
            })
            .ToArray<object>();

        using MemoryStream zipStream = new();

        using (ZipArchive archive = new(zipStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            AddUtf8Entry(archive, AzureExtractorPackageZipEntryNames.Manifest, JsonSerializer.Serialize(manifest, SerializerOptions));
            AddUtf8Entry(archive, AzureExtractorPackageZipEntryNames.Resources, JsonSerializer.Serialize(resourceRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.RoleAssignments,
                JsonSerializer.Serialize(roleAssignmentRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.NetworkAssociations,
                JsonSerializer.Serialize(networkAssociationRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.DiagnosticSettings,
                JsonSerializer.Serialize(diagnosticSettingRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.PolicyAssignments,
                JsonSerializer.Serialize(policyAssignmentRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.FederatedCredentials,
                JsonSerializer.Serialize(federatedCredentialRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.DefenderSummary,
                JsonSerializer.Serialize(defenderSummaryRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.DefenderPricings,
                JsonSerializer.Serialize(defenderPricingRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.DefenderScoreControls,
                JsonSerializer.Serialize(defenderScoreControlRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.DefenderAssessments,
                JsonSerializer.Serialize(defenderAssessmentRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.DefenderAssessmentCounts,
                JsonSerializer.Serialize(defenderAssessmentCountRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.DefenderSecurityContacts,
                JsonSerializer.Serialize(defenderSecurityContactRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.DefenderGovernance,
                JsonSerializer.Serialize(defenderGovernanceRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.DefenderComplianceStandards,
                JsonSerializer.Serialize(defenderComplianceStandardRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.DefenderComplianceControls,
                JsonSerializer.Serialize(defenderComplianceControlRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.DefenderAlerts,
                JsonSerializer.Serialize(defenderAlertRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.DefenderAttackPaths,
                JsonSerializer.Serialize(defenderAttackPathRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.DefenderVulnerabilityCounts,
                JsonSerializer.Serialize(defenderVulnerabilityCountRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.DefenderVulnerabilityFindings,
                JsonSerializer.Serialize(defenderVulnerabilityFindingRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.EntraGroupMemberships,
                JsonSerializer.Serialize(entraMembershipRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.ApplicationOwners,
                JsonSerializer.Serialize(applicationOwnerRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.DirectoryRoleAssignments,
                JsonSerializer.Serialize(directoryRoleAssignmentRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.GraphAppRoleAssignments,
                JsonSerializer.Serialize(graphCompanionRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.EffectiveNetworkControls,
                JsonSerializer.Serialize(effectiveNetworkControlRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.AdfLinkedServices,
                JsonSerializer.Serialize(adfLinkedServiceRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.AdfDatasets,
                JsonSerializer.Serialize(adfDatasetRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.AdfPipelineFlows,
                JsonSerializer.Serialize(adfPipelineFlowRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.AdfTriggers,
                JsonSerializer.Serialize(adfTriggerRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.AdfIntegrationRuntimes,
                JsonSerializer.Serialize(adfIntegrationRuntimeRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.AdfDataflows,
                JsonSerializer.Serialize(adfDataflowRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.EventGridSubscriptions,
                JsonSerializer.Serialize(eventGridSubscriptionRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.LogicAppConnections,
                JsonSerializer.Serialize(logicAppConnectionRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.MessagingAssociations,
                JsonSerializer.Serialize(messagingAssociationRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.PaasChildAssociations,
                JsonSerializer.Serialize(paasChildAssociationRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.ServiceConnectorLinks,
                JsonSerializer.Serialize(serviceConnectorLinkRows, SerializerOptions));
            AddUtf8Entry(
                archive,
                AzureExtractorPackageZipEntryNames.RecoveryServicesProtectedItems,
                JsonSerializer.Serialize(recoveryServicesProtectedItemRows, SerializerOptions));

            if (forensicArmResourceDocuments is not null)
            {
                foreach (AzureInventoryForensicArmResourceDocumentRow spillRow in forensicRows)
                {
                    if (spillRow.Status != AzureInventoryForensicArmResourceDocumentStatuses.SpilledInPackage)
                    {
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(spillRow.PackageSpillEntry)
                        || string.IsNullOrWhiteSpace(spillRow.DocumentJson))
                    {
                        continue;
                    }

                    AddUtf8Entry(archive, spillRow.PackageSpillEntry.Trim(), spillRow.DocumentJson);
                }

                AddUtf8Entry(
                    archive,
                    AzureExtractorPackageZipEntryNames.ForensicArmResourceDocuments,
                    JsonSerializer.Serialize(forensicArmResourceDocumentRows, SerializerOptions));
            }

            if (appSettingHosts is not null)
            {
                AddUtf8Entry(
                    archive,
                    AzureExtractorPackageZipEntryNames.AppSettingsHosts,
                    JsonSerializer.Serialize(appSettingHostRows, SerializerOptions));
            }

            AddUtf8Entry(archive, "policy-compliance.json", JsonSerializer.Serialize(policyCompliance, SerializerOptions));

            if (policyDefinitionDocuments is not null || policyAssignmentDocuments is not null || policyLinks is not null)
            {
                object[] definitionRows = policyDefinitionDocuments?.Select(static element => (object)element).ToArray()
                    ?? Array.Empty<object>();

                object[] assignmentRows = policyAssignmentDocuments?.Select(static element => (object)element).ToArray()
                    ?? Array.Empty<object>();

                Dictionary<string, object> policyDocument = new(StringComparer.Ordinal)
                {
                    ["policyDefinitions"] = definitionRows,
                    ["policyAssignments"] = assignmentRows,
                };

                if (policyLinks is not null)
                {
                    policyDocument["policyExemptions"] = policyLinks.Exemptions.Rows;
                    policyDocument["policyEnrollments"] = policyLinks.Enrollments.Rows;
                    policyDocument["policyLinkEvidence"] = new
                    {
                        schemaVersion = 1,
                        scope = policyLinks.Scope,
                        exemptions = DescribePolicyLinks(policyLinks.Exemptions),
                        enrollments = DescribePolicyLinks(policyLinks.Enrollments),
                    };
                }

                AddUtf8Entry(archive, "policy.json", JsonSerializer.Serialize(policyDocument, SerializerOptions));
            }

            AddUtf8Entry(archive, "README.txt", readme);
        }

        return zipStream.ToArray();
    }

    public static byte[] AppendManifestWarnings(byte[] zipBytes, IReadOnlyList<string> additionalWarnings)
    {
        ArgumentNullException.ThrowIfNull(zipBytes);
        ArgumentNullException.ThrowIfNull(additionalWarnings);

        if (additionalWarnings.Count == 0)
        {
            return zipBytes;
        }

        using MemoryStream input = new(zipBytes, writable: false);
        using MemoryStream output = new();
        string? rewrittenManifest = null;

        using (ZipArchive readArchive = new(input, ZipArchiveMode.Read, leaveOpen: true))
        using (ZipArchive writeArchive = new(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            ZipArchiveEntry? manifestEntry = readArchive.GetEntry(AzureExtractorPackageZipEntryNames.Manifest);

            if (manifestEntry is not null)
            {
                using Stream manifestStream = manifestEntry.Open();
                using JsonDocument manifestDocument = JsonDocument.Parse(manifestStream);
                Dictionary<string, object?> manifestObject = new(StringComparer.Ordinal);
                List<string> mergedWarnings = [];

                foreach (JsonProperty property in manifestDocument.RootElement.EnumerateObject())
                {
                    if (property.Name.Equals("warnings", StringComparison.OrdinalIgnoreCase)
                        && property.Value.ValueKind == JsonValueKind.Array)
                    {
                        foreach (JsonElement warning in property.Value.EnumerateArray())
                        {
                            if (warning.ValueKind == JsonValueKind.String
                                && warning.GetString() is string existing)
                            {
                                mergedWarnings.Add(existing);
                            }
                        }

                        continue;
                    }

                    manifestObject[property.Name] = JsonSerializer.Deserialize<object>(property.Value.GetRawText());
                }

                foreach (string warning in additionalWarnings)
                {
                    if (!string.IsNullOrWhiteSpace(warning))
                    {
                        mergedWarnings.Add(warning);
                    }
                }

                manifestObject["warnings"] = mergedWarnings.Distinct(StringComparer.Ordinal).ToArray();
                rewrittenManifest = JsonSerializer.Serialize(manifestObject, SerializerOptions);
            }

            foreach (ZipArchiveEntry entry in readArchive.Entries)
            {
                string entryPath = string.IsNullOrEmpty(entry.FullName) ? entry.Name : entry.FullName;
                bool isManifest = string.Equals(entryPath, AzureExtractorPackageZipEntryNames.Manifest, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(entry.Name, AzureExtractorPackageZipEntryNames.Manifest, StringComparison.OrdinalIgnoreCase);

                if (isManifest && rewrittenManifest is not null)
                {
                    AddUtf8Entry(writeArchive, AzureExtractorPackageZipEntryNames.Manifest, rewrittenManifest);

                    continue;
                }

                ZipArchiveEntry copied = writeArchive.CreateEntry(entryPath, CompressionLevel.Optimal);
                using Stream source = entry.Open();
                using Stream destination = copied.Open();
                source.CopyTo(destination);
            }
        }

        return output.ToArray();
    }

    private static object DescribePolicyLinks(HostedAzurePolicyLinkList capture) => new
    {
        status = capture.Status,
        observedAtUtc = capture.ObservedAtUtc,
        recordCount = capture.Rows.Count,
    };

    private static Dictionary<string, object?> BuildPolicyCompliancePayload(
        string scope,
        DateTimeOffset collectionTimestampUtc,
        HostedAzurePolicyComplianceDocument? policyComplianceDocument)
    {
        if (policyComplianceDocument is not null)
        {
            return new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["policyComplianceSchemaVersion"] = policyComplianceDocument.PolicyComplianceSchemaVersion,
                ["collectionTimestampUtc"] = policyComplianceDocument.CollectionTimestampUtc,
                ["scope"] = policyComplianceDocument.Scope,
                ["managementPlane"] = policyComplianceDocument.ManagementPlane,
                ["apiShape"] = policyComplianceDocument.ApiShape,
                ["readerNote"] = policyComplianceDocument.ReaderNote,
                ["recordCount"] = policyComplianceDocument.RecordCount,
                ["records"] = policyComplianceDocument.Records,
            };
        }

        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["policyComplianceSchemaVersion"] = 1,
            ["collectionTimestampUtc"] = collectionTimestampUtc.ToString("o"),
            ["scope"] = scope,
            ["managementPlane"] = "AzurePolicyInsights",
            ["apiShape"] = "policyStates/latest/queryResults",
            ["readerNote"] =
                "Policy compliance was not collected for this hosted run (subscription scope required).",
            ["recordCount"] = 0,
            ["records"] = Array.Empty<object>(),
        };
    }

    private static void AddUtf8Entry(ZipArchive archive, string entryName, string content)
    {
        ZipArchiveEntry entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);

        using Stream entryStream = entry.Open();

        byte[] bytes = Encoding.UTF8.GetBytes(content);

        entryStream.Write(bytes, 0, bytes.Length);
    }
}
